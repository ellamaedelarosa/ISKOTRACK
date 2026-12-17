using System.Globalization;
using System.Text;
using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReportsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(
        DateTime? from,
        DateTime? to,
        int? scholarshipId)
    {
        var applications = await LoadAsync(from, to, scholarshipId);

        var model = new ReportViewModel
        {
            From = from,
            To = to,
            ScholarshipId = scholarshipId,
            ScholarshipOptions = await _context.Scholarships
                .AsNoTracking()
                .OrderBy(item => item.Title)
                .Select(item => new KeyValuePair<int, string>(
                    item.ScholarshipId,
                    item.Title))
                .ToListAsync()
        };

        model.Total = applications.Count;
        model.Pending = Count(applications, ApplicationStatuses.Submitted);
        model.UnderReview = Count(applications, ApplicationStatuses.UnderReview);
        model.Approved = Count(applications, ApplicationStatuses.Approved);
        model.Rejected = Count(applications, ApplicationStatuses.Rejected);
        model.Withdrawn = Count(applications, ApplicationStatuses.Withdrawn);

        var decided = model.Approved + model.Rejected;

        model.ApprovalRate = decided == 0
            ? null
            : model.Approved * 100.0 / decided;

        model.AverageDaysToDecision = AverageDaysToDecision(applications);

        model.UniqueApplicants = applications
            .Select(item => item.StudentProfileId)
            .Distinct()
            .Count();

        model.ApprovedScholars = applications
            .Where(item => item.Status == ApplicationStatuses.Approved)
            .Select(item => item.StudentProfileId)
            .Distinct()
            .Count();

        model.RegisteredStudents =
            (await _userManager.GetUsersInRoleAsync("Student")).Count;

        model.CompletedProfiles =
            await _context.StudentProfiles.CountAsync();

        model.ByStatus = new List<ReportCount>
        {
            new("Pending", model.Pending),
            new("Under review", model.UnderReview),
            new("Approved", model.Approved),
            new("Rejected", model.Rejected),
            new("Withdrawn", model.Withdrawn)
        };

        model.ByScholarship = applications
            .GroupBy(item => item.ScholarshipId)
            .Select(group => new ScholarshipReportRow
            {
                ScholarshipId = group.Key,
                Title = group.First().Scholarship?.Title ?? "Deleted scholarship",
                Provider = group.First().Scholarship?.Provider ?? "",
                Total = group.Count(),
                Pending = Count(group, ApplicationStatuses.Submitted),
                UnderReview = Count(group, ApplicationStatuses.UnderReview),
                Approved = Count(group, ApplicationStatuses.Approved),
                Rejected = Count(group, ApplicationStatuses.Rejected),
                Withdrawn = Count(group, ApplicationStatuses.Withdrawn)
            })
            .OrderByDescending(row => row.Total)
            .ThenBy(row => row.Title)
            .ToList();

        model.ByCollege = Tally(
            applications,
            item => item.StudentProfile?.College);

        model.ByCampus = Tally(
            applications,
            item => item.StudentProfile?.Campus);

        model.ByYearLevel = applications
            .Where(item => item.StudentProfile != null)
            .GroupBy(item => item.StudentProfile!.YearLevel)
            .OrderBy(group => group.Key)
            .Select(group => new ReportCount(
                "Year " + group.Key,
                group.Count()))
            .ToList();

        BuildMonthly(model, applications, from, to);

        return View(model);
    }

    public async Task<IActionResult> Export(
        DateTime? from,
        DateTime? to,
        int? scholarshipId)
    {
        var applications = await LoadAsync(from, to, scholarshipId);

        var csv = new StringBuilder();

        csv.AppendLine(string.Join(",", new[]
        {
            "Application no.", "Student", "Student number", "College",
            "Campus", "Year level", "Scholarship", "Provider",
            "Date submitted", "Status", "Admin remarks"
        }));

        foreach (var item in applications.OrderBy(item => item.ApplicationId))
        {
            var profile = item.StudentProfile;

            csv.AppendLine(string.Join(",", new[]
            {
                Csv(item.ReferenceNo),
                Csv(ApplicationUserExtensions.DisplayName(profile?.User)),
                Csv(profile?.StudentNumber),
                Csv(profile?.College),
                Csv(profile?.Campus),
                Csv(profile?.YearLevel.ToString(CultureInfo.InvariantCulture)),
                Csv(item.Scholarship?.Title),
                Csv(item.Scholarship?.Provider),
                Csv(item.SubmittedAtUtc.ToLocalTime()
                    .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
                Csv(FormRules.StatusLabel(item.Status)),
                Csv(item.AdminRemarks)
            }));
        }

        var bytes = new UTF8Encoding(true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();

        var fileName = "iskotrack-applications-"
            + DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture)
            + ".csv";

        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    private async Task<List<ScholarshipApplication>> LoadAsync(
        DateTime? from,
        DateTime? to,
        int? scholarshipId)
    {
        var query = _context.Applications
            .AsNoTracking()
            .Include(item => item.Scholarship)
            .Include(item => item.StudentProfile)
                .ThenInclude(profile => profile!.User)
            .Include(item => item.StatusHistory)
            .AsSplitQuery()
            .AsQueryable();

        if (from.HasValue)
        {
            var fromUtc = from.Value.Date.ToUniversalTime();

            query = query.Where(item => item.SubmittedAtUtc >= fromUtc);
        }

        if (to.HasValue)
        {
            var toUtc = to.Value.Date.AddDays(1).ToUniversalTime();

            query = query.Where(item => item.SubmittedAtUtc < toUtc);
        }

        if (scholarshipId.HasValue)
        {
            query = query.Where(item =>
                item.ScholarshipId == scholarshipId.Value);
        }

        return await query.ToListAsync();
    }

    private static int Count(
        IEnumerable<ScholarshipApplication> items,
        string status)
    {
        return items.Count(item => item.Status == status);
    }

    private static List<ReportCount> Tally(
        IEnumerable<ScholarshipApplication> items,
        Func<ScholarshipApplication, string?> pick)
    {
        return items
            .Select(item => pick(item))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .GroupBy(value => value!)
            .Select(group => new ReportCount(group.Key, group.Count()))
            .OrderByDescending(entry => entry.Count)
            .ThenBy(entry => entry.Label)
            .ToList();
    }

    private static double? AverageDaysToDecision(
        IEnumerable<ScholarshipApplication> items)
    {
        var days = new List<double>();

        foreach (var item in items)
        {
            if (item.Status != ApplicationStatuses.Approved
                && item.Status != ApplicationStatuses.Rejected)
            {
                continue;
            }

            var decision = item.StatusHistory
                .Where(entry =>
                    entry.Status == item.Status
                    && entry.ChangedAtUtc >= item.SubmittedAtUtc)
                .OrderByDescending(entry => entry.ChangedAtUtc)
                .FirstOrDefault();

            if (decision == null)
            {
                continue;
            }

            days.Add(Math.Max(
                0,
                (decision.ChangedAtUtc - item.SubmittedAtUtc).TotalDays));
        }

        return days.Count == 0 ? null : days.Average();
    }

    private static void BuildMonthly(
        ReportViewModel model,
        List<ScholarshipApplication> applications,
        DateTime? from,
        DateTime? to)
    {
        var end = to?.Date ?? DateTime.Today;
        var endMonth = new DateTime(end.Year, end.Month, 1);

        var start = from?.Date ?? endMonth.AddMonths(-11);
        var startMonth = new DateTime(start.Year, start.Month, 1);

        if (startMonth < endMonth.AddMonths(-23))
        {
            startMonth = endMonth.AddMonths(-23);
        }

        if (startMonth > endMonth)
        {
            startMonth = endMonth;
        }

        var counts = applications
            .GroupBy(item =>
            {
                var local = item.SubmittedAtUtc.ToLocalTime();

                return new DateTime(local.Year, local.Month, 1);
            })
            .ToDictionary(group => group.Key, group => group.Count());

        var months = new List<ReportCount>();

        for (var month = startMonth; month <= endMonth; month = month.AddMonths(1))
        {
            counts.TryGetValue(month, out var count);

            months.Add(new ReportCount(
                month.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                count));
        }

        model.ByMonth = months;

        model.MonthlyTitle = from.HasValue || to.HasValue
            ? "Applications per month"
            : "Applications per month (last 12 months)";
    }

    // Quotes a value for CSV. A leading = + - @ is neutralised so that
    // Excel does not run a typed-in value as a formula.
    private static string Csv(string? value)
    {
        value ??= string.Empty;

        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
        {
            value = "'" + value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
