using ISKOTrack.Data;
using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize]
public class ApplicationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notifications;

    public ApplicationsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        NotificationService notifications)
    {
        _context = context;
        _userManager = userManager;
        _notifications = notifications;
    }

    public async Task<IActionResult> Index()
    {
        var query = _context.Applications
            .AsNoTracking()
            .Include(application => application.StudentProfile)
                .ThenInclude(profile => profile!.User)
            .Include(application => application.Scholarship)
            .AsQueryable();

        if (User.IsInRole("Student"))
        {
            var userId = CurrentUserId();

            query = query.Where(application =>
                application.StudentProfile!.UserId == userId);
        }
        else if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var applications = await query
            .OrderByDescending(application => application.SubmittedAtUtc)
            .ToListAsync();

        return View(applications);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var query = _context.Applications
            .AsNoTracking()
            .Include(application => application.StudentProfile)
                .ThenInclude(profile => profile!.User)
            .Include(application => application.Scholarship)
            .Include(application => application.StatusHistory)
                .ThenInclude(history => history.ChangedByUser)
            .AsSplitQuery()
            .AsQueryable();

        if (User.IsInRole("Student"))
        {
            var userId = CurrentUserId();

            query = query.Where(application =>
                application.StudentProfile!.UserId == userId);
        }
        else if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var application = await query
            .FirstOrDefaultAsync(item => item.ApplicationId == id);

        if (application == null)
        {
            return NotFound();
        }

        ViewBag.Documents = await _context.ApplicationDocuments
            .AsNoTracking()
            .Where(document => document.ApplicationId == application.ApplicationId)
            .ToListAsync();

        ViewBag.Requirements = await _context.ScholarshipRequirements
            .AsNoTracking()
            .Where(requirement => requirement.ScholarshipId == application.ScholarshipId)
            .ToListAsync();

        return View(application);
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Create(int? scholarshipId)
    {
        if (scholarshipId == null)
        {
            return BadRequest("Scholarship ID is required.");
        }

        var scholarship = await LoadScholarshipAsync(scholarshipId.Value);

        if (scholarship == null)
        {
            return NotFound();
        }

        var profile = await GetStudentProfileAsync();

        if (profile == null)
        {
            TempData["Error"] =
                "Create your student profile first.";

            return RedirectToAction("Index", "StudentProfiles");
        }

        var blocked = await CannotApplyReasonAsync(scholarship, profile);

        if (blocked != null)
        {
            TempData["Error"] = blocked;

            return RedirectToAction(
                "Details",
                "Scholarships",
                new { id = scholarship.ScholarshipId });
        }

        return View(scholarship);
    }

    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int scholarshipId)
    {
        var scholarship = await LoadScholarshipAsync(scholarshipId);

        if (scholarship == null)
        {
            return NotFound();
        }

        var profile = await GetStudentProfileAsync();

        if (profile == null)
        {
            TempData["Error"] =
                "Create your student profile first.";

            return RedirectToAction("Index", "StudentProfiles");
        }

        var blocked = await CannotApplyReasonAsync(scholarship, profile);

        if (blocked != null)
        {
            TempData["Error"] = blocked;

            return RedirectToAction(
                "Details",
                "Scholarships",
                new { id = scholarship.ScholarshipId });
        }

        var application = await _context.Applications
            .FirstOrDefaultAsync(item =>
                item.StudentProfileId == profile.StudentProfileId &&
                item.ScholarshipId == scholarship.ScholarshipId);

        var again = application != null;

        if (application == null)
        {
            application = new ScholarshipApplication
            {
                StudentProfileId = profile.StudentProfileId,
                ScholarshipId = scholarship.ScholarshipId
            };

            _context.Applications.Add(application);
        }

        application.SubmittedAtUtc = DateTime.UtcNow;
        application.Status = ApplicationStatuses.Submitted;
        application.AdminRemarks = null;

        application.StatusHistory.Add(new ApplicationStatusHistory
        {
            ChangedByUserId = CurrentUserId(),
            Status = ApplicationStatuses.Submitted,
            ChangedAtUtc = DateTime.UtcNow,
            Remarks = again
                ? "Application submitted again by student."
                : "Application submitted by student."
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] =
                "You already applied for this scholarship.";

            return RedirectToAction(nameof(Index));
        }

        var hasRequirements = scholarship.Requirements.Count > 0;

        TempData["Success"] = hasRequirements
            ? "Application " + application.ReferenceNo
                + " submitted. Now upload your documents."
            : "Application " + application.ReferenceNo + " submitted.";

        return hasRequirements
            ? RedirectToAction(
                "Index",
                "ApplicationDocuments",
                new { applicationId = application.ApplicationId })
            : RedirectToAction(
                nameof(Details),
                new { id = application.ApplicationId });
    }

    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = CurrentUserId();

        var application = await _context.Applications
            .Include(item => item.StudentProfile)
            .FirstOrDefaultAsync(item =>
                item.ApplicationId == id &&
                item.StudentProfile!.UserId == userId);

        if (application == null)
        {
            return NotFound();
        }

        if (!application.IsPending)
        {
            TempData["Error"] =
                "Only a Pending application can be cancelled.";

            return RedirectToAction(nameof(Details), new { id });
        }

        application.Status = ApplicationStatuses.Withdrawn;

        _context.ApplicationStatusHistory.Add(
            new ApplicationStatusHistory
            {
                ApplicationId = application.ApplicationId,
                ChangedByUserId = userId,
                Status = ApplicationStatuses.Withdrawn,
                ChangedAtUtc = DateTime.UtcNow,
                Remarks = "Application cancelled by student."
            });

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Application " + application.ReferenceNo + " was cancelled.";

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        string status,
        string? adminRemarks)
    {
        if (!ApplicationStatuses.IsValid(status))
        {
            return BadRequest("Invalid application status.");
        }

        var application = await _context.Applications
            .Include(item => item.StudentProfile)
            .Include(item => item.Scholarship)
            .FirstOrDefaultAsync(item =>
                item.ApplicationId == id);

        if (application == null)
        {
            return NotFound();
        }

        var previousStatus = application.Status;

        var newStatus = ApplicationStatuses.Normalize(status);

        var remarks = string.IsNullOrWhiteSpace(adminRemarks)
            ? null
            : adminRemarks.Trim();

        string? problem = null;

        if (application.Status == ApplicationStatuses.Withdrawn)
        {
            problem =
                "The student cancelled this application, so its status can no longer be changed.";
        }
        else if (newStatus == ApplicationStatuses.Withdrawn)
        {
            problem = "Only the student can cancel an application.";
        }
        else if (newStatus == ApplicationStatuses.Rejected
            && remarks == null)
        {
            problem =
                "Enter remarks before rejecting, so the student knows why.";
        }
        else if (remarks != null && remarks.Length > 1000)
        {
            problem = "Remarks must be 1000 characters or fewer.";
        }

        if (problem != null)
        {
            TempData["Error"] = problem;

            return RedirectToAction(nameof(Details), new { id });
        }

        application.Status = newStatus;
        application.AdminRemarks = remarks;

        _context.ApplicationStatusHistory.Add(
            new ApplicationStatusHistory
            {
                ApplicationId = id,
                ChangedByUserId = CurrentUserId(),
                Status = newStatus,
                ChangedAtUtc = DateTime.UtcNow,
                Remarks = remarks
            });

        if (application.StudentProfile != null
            && newStatus != previousStatus)
        {
            _notifications.ApplicationStatusChanged(
                application.StudentProfile.UserId,
                application,
                application.Scholarship?.Title ?? "your scholarship",
                newStatus,
                remarks,
                Url.Action(nameof(Details), new { id }));
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Application status updated.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private string CurrentUserId()
    {
        return _userManager.GetUserId(User)
            ?? throw new InvalidOperationException(
                "Current user was not found.");
    }

    private async Task<StudentProfile?> GetStudentProfileAsync()
    {
        var userId = CurrentUserId();

        return await _context.StudentProfiles
            .FirstOrDefaultAsync(profile =>
                profile.UserId == userId);
    }

    private async Task<Scholarship?> LoadScholarshipAsync(int scholarshipId)
    {
        return await _context.Scholarships
            .Include(item => item.Requirements)
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == scholarshipId);
    }

    private async Task<string?> CannotApplyReasonAsync(
        Scholarship scholarship,
        StudentProfile profile)
    {
        var today = DateTime.Today;
        
        if (profile.EnrollmentStatus == "Not Enrolled")
        {
            return "You cannot apply while your enrollment status is set to Not Enrolled. Update your Student Profile to Enrolled or Leave of Absence (LOA) first.";
        }

        if (!scholarship.IsPublished)
        {
            return "This scholarship is not open for applications.";
        }

        if (!scholarship.HasOpened(today))
        {
            return "Applications open on "
                + scholarship.OpensAtUtc!.Value.ToString("MMMM d, yyyy")
                + ".";
        }

        if (scholarship.IsClosed(today))
        {
            return "The deadline for this scholarship has passed.";
        }

        var existing = await _context.Applications
            .AsNoTracking()
            .Where(item =>
                item.StudentProfileId == profile.StudentProfileId &&
                item.ScholarshipId == scholarship.ScholarshipId)
            .Select(item => item.Status)
            .FirstOrDefaultAsync();

        if (existing != null && existing != ApplicationStatuses.Withdrawn)
        {
            return "You already applied for this scholarship.";
        }

        var matches = await EligibilityMatcher.LoadAsync(
            _context,
            profile.UserId,
            new[] { scholarship.ScholarshipId });

        var match = matches.For(scholarship.ScholarshipId);

        if (match != null && match.Level == MatchLevel.NotEligible)
        {
            return "You do not meet a required rule for this scholarship.";
        }

        return null;
    }
}
