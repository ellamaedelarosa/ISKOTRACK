using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers
{

    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Dashboard
        public async Task<IActionResult> Index()
        {
            var isAdmin = User.IsInRole("Admin");
            var user = await _userManager.GetUserAsync(User);
            var displayName = user.DisplayName(isAdmin);
            var today = DateTime.Today;

            // Only Active scholarships count; Draft and Inactive ones are hidden from the numbers and from students.
            var scholarships = await _context.Scholarships
                .AsNoTracking()
                .Where(item => item.PublicationStatus == PublicationStatuses.Active)
                .OrderBy(item => item.Deadline)
                .ToListAsync();

            var open = scholarships
                .Where(item => item.IsAcceptingApplications(today))
                .ToList();

            var closingSoonList = open
                .Where(item => (item.Deadline.Date - today).Days <= 7)
                .ToList();

            if (isAdmin)
            {
                var students = await _userManager.GetUsersInRoleAsync("Student");

                var allApplications = await _context.Applications
                    .AsNoTracking()
                    .Include(item => item.Scholarship)
                    .Include(item => item.StudentProfile)
                        .ThenInclude(item => item!.User)
                    .ToListAsync();

                // Waiting for a decision: Pending (Submitted) and Under Review.
                var awaiting = allApplications
                    .Where(item => IsPending(item.Status))
                    .OrderBy(item => item.SubmittedAtUtc)
                    .ToList();

                var adminModel = new AdminDashboardViewModel
                {
                    DisplayName = displayName,
                    TotalScholarships = scholarships.Count,
                    OpenCount = open.Count,
                    ClosingSoonCount = closingSoonList.Count,
                    ClosedCount = scholarships.Count - open.Count,
                    StudentCount = students.Count,
                    ProfileCount = await _context.StudentProfiles.CountAsync(),
                    // "Pending Applications" on the dashboard counts the Pending status only.
                    PendingApplications = allApplications
                        .Count(item => item.Status == ApplicationStatuses.Submitted),
                    TotalApplications = allApplications.Count,
                    ApprovedApplications = allApplications
                        .Count(item => item.Status == ApplicationStatuses.Approved),
                    // "Approved Scholars" counts students, not applications.
                    ApprovedScholars = allApplications
                        .Where(item => item.Status == ApplicationStatuses.Approved)
                        .Select(item => item.StudentProfileId)
                        .Distinct()
                        .Count(),
                    ReviewQueue = awaiting.Take(5).ToList(),
                    LatestAnnouncements = await _context.Announcements
                        .AsNoTracking()
                        .OrderByDescending(item => item.PostedAtUtc)
                        .Take(3)
                        .ToListAsync(),
                    AnnouncementCount = await _context.Announcements.CountAsync(),
                    NeedsAttention = closingSoonList.Take(5).ToList(),
                    Upcoming = open.Take(5).ToList()
                };

                return View("Admin", adminModel);
            }

            var userId = _userManager.GetUserId(User);

            var profile = await _context.StudentProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == userId);

            var myApplications = await _context.Applications
                .AsNoTracking()
                .Include(item => item.Scholarship)
                .Where(item => item.StudentProfile!.UserId == userId)
                .OrderByDescending(item => item.SubmittedAtUtc)
                .ToListAsync();

            var matches = await EligibilityMatcher.LoadAsync(
                _context,
                userId,
                open.Select(item => item.ScholarshipId));

            var savedCount = await _context.SavedScholarships
                .CountAsync(item =>
                    item.UserId == userId &&
                    item.Scholarship!.PublicationStatus ==
                        PublicationStatuses.Active);

            var latestAnnouncements = await _context.Announcements
                .AsNoTracking()
                .OrderByDescending(item => item.PostedAtUtc)
                .Take(3)
                .ToListAsync();

            var studentModel = new StudentDashboardViewModel
            {
                DisplayName = displayName,
                FirstName = string.IsNullOrWhiteSpace(user?.FirstName) ? displayName : user.FirstName.Trim(),
                Profile = profile,
                OpenCount = open.Count,
                ClosingSoonCount = closingSoonList.Count,
                ClosedCount = scholarships.Count - open.Count,
                Deadlines = open.Take(4).ToList(),
                Available = open.OrderByDescending(item => item.ScholarshipId).Take(4).ToList(),
                ActiveApplications = myApplications.Count(item => IsPending(item.Status)),
                ApprovedApplications = myApplications
                    .Count(item => item.Status == ApplicationStatuses.Approved),
                RecentApplications = myApplications.Take(5).ToList(),
                SavedCount = savedCount,
                Matches = matches,
                EligibleCount = matches.ByScholarship.Values
                    .Count(item => item.Level == MatchLevel.Eligible),
                PartialCount = matches.ByScholarship.Values
                    .Count(item => item.Level == MatchLevel.Partial),
                Announcements = latestAnnouncements
            };

            return View("Student", studentModel);
        }

        // "Pending" = still waiting for a decision.
        private static bool IsPending(string status)
        {
            return status == ApplicationStatuses.Submitted
                || status == ApplicationStatuses.UnderReview;
        }
    }
}
