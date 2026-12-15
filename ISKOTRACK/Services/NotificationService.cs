using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ISKOTrack.Services;

public class NotificationService
{
    private const int ReminderDays = 3;
    private static readonly TimeSpan SyncEvery = TimeSpan.FromHours(1);

    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public NotificationService(
        ApplicationDbContext context,
        IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    
    public void Add(
        string userId,
        string kind,
        string title,
        string message,
        string? url = null,
        string? dedupeKey = null)
    {
        _context.Notifications.Add(new Notification
        {
            UserId = userId,
            Kind = kind,
            Title = Limit(title, 150),
            Message = Limit(message, 500),
            Url = url,
            DedupeKey = dedupeKey,
            CreatedAtUtc = DateTime.UtcNow
        });
    }

    public async Task AddForAllStudentsAsync(
        string kind,
        string title,
        string message,
        string? url)
    {
        var studentIds = await (
            from userRole in _context.UserRoles
            join role in _context.Roles on userRole.RoleId equals role.Id
            where role.Name == "Student"
            select userRole.UserId)
            .Distinct()
            .ToListAsync();

        foreach (var studentId in studentIds)
        {
            Add(studentId, kind, title, message, url);
        }
    }

    public void ApplicationStatusChanged(
        string userId,
        ScholarshipApplication application,
        string scholarshipTitle,
        string status,
        string? remarks,
        string? url)
    {
        var title = status switch
        {
            ApplicationStatuses.Approved => "Your application was approved",
            ApplicationStatuses.Rejected => "Your application was not approved",
            ApplicationStatuses.UnderReview => "Your application is under review",
            _ => "Your application is pending"
        };

        var message = application.ReferenceNo + " · " + scholarshipTitle;

        if (!string.IsNullOrWhiteSpace(remarks))
        {
            message += ". Remarks: " + remarks.Trim();
        }

        Add(userId, NotificationKinds.Application, title, message, url);
    }

    public void DocumentReviewed(
        string userId,
        string requirementName,
        string scholarshipTitle,
        string status,
        string? remarks,
        string? url)
    {
        var approved = status == ApplicationDocumentStatuses.Approved;

        var title = approved
            ? "A document was approved"
            : "A document was rejected";

        var message = requirementName + " for " + scholarshipTitle;

        if (!approved && !string.IsNullOrWhiteSpace(remarks))
        {
            message += ". Remarks: " + remarks.Trim();
        }
        else if (!approved)
        {
            message += ". Please upload a new file.";
        }

        Add(userId, NotificationKinds.Document, title, message, url);
    }

    public Task<int> CountUnreadAsync(string userId)
    {
        return _context.Notifications
            .AsNoTracking()
            .CountAsync(item => item.UserId == userId && !item.IsRead);
    }

    // Creates "closing soon" reminders for scholarships the student saved
    // and has not applied to. Runs at most once an hour per student, and
    // each scholarship and deadline reminds only once.
    public async Task SyncDeadlineRemindersAsync(string userId)
    {
        var cacheKey = "notifications:sync:" + userId;

        if (_cache.TryGetValue(cacheKey, out _))
        {
            return;
        }

        _cache.Set(cacheKey, true, SyncEvery);

        var today = DateTime.Today;
        var before = today.AddDays(ReminderDays + 1);

        var closing = await _context.SavedScholarships
            .AsNoTracking()
            .Where(saved => saved.UserId == userId)
            .Select(saved => saved.Scholarship!)
            .Where(item =>
                item.PublicationStatus == PublicationStatuses.Active
                && item.Deadline >= today
                && item.Deadline < before)
            .ToListAsync();

        closing = closing
            .Where(item => item.IsAcceptingApplications(today))
            .ToList();

        if (closing.Count > 0)
        {
            var appliedIds = await _context.Applications
                .AsNoTracking()
                .Where(item =>
                    item.StudentProfile!.UserId == userId
                    && item.Status != ApplicationStatuses.Withdrawn)
                .Select(item => item.ScholarshipId)
                .ToListAsync();

            var fresh = closing
                .Where(item => !appliedIds.Contains(item.ScholarshipId))
                .ToList();

            var keys = fresh
                .Select(item => DeadlineKey(item))
                .ToList();

            var existing = await _context.Notifications
                .AsNoTracking()
                .Where(item =>
                    item.UserId == userId
                    && item.DedupeKey != null
                    && keys.Contains(item.DedupeKey))
                .Select(item => item.DedupeKey!)
                .ToListAsync();

            foreach (var item in fresh)
            {
                var key = DeadlineKey(item);

                if (existing.Contains(key))
                {
                    continue;
                }

                var daysLeft = (item.Deadline.Date - today).Days;

                var when = daysLeft <= 0
                    ? "today"
                    : daysLeft == 1
                        ? "tomorrow"
                        : "in " + daysLeft + " days";

                Add(
                    userId,
                    NotificationKinds.Deadline,
                    "A saved scholarship is closing soon",
                    item.Title + " closes " + when + " ("
                        + item.Deadline.ToString("MMM d, yyyy") + ").",
                    "/Scholarships/Details/" + item.ScholarshipId,
                    key);
            }
        }

        // Tidy up: read notifications older than 90 days are removed.
        var cutoff = DateTime.UtcNow.AddDays(-90);

        await _context.Notifications
            .Where(item =>
                item.UserId == userId
                && item.IsRead
                && item.CreatedAtUtc < cutoff)
            .ExecuteDeleteAsync();

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two requests created the same reminder at once. The unique
            // index kept one of them, which is what we want.
        }
    }

    private static string DeadlineKey(Scholarship item)
    {
        return "deadline:" + item.ScholarshipId + ":"
            + item.Deadline.ToString("yyyyMMdd");
    }

    private static string Limit(string value, int max)
    {
        return value.Length <= max
            ? value
            : value.Substring(0, max - 1).TrimEnd() + "…";
    }
}
