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
    private readonly IWebHostEnvironment _environment;

    public ApplicationsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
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
            .Include(application => application.Documents)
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

        return View(application);
    }

    // ---------- Apply ----------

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
    [RequestSizeLimit(30 * 1024 * 1024)]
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

        var uploads = await CollectUploadsAsync(
            scholarship.Requirements,
            new HashSet<int>());

        if (!ModelState.IsValid)
        {
            return View(scholarship);
        }

        // A student who cancelled earlier applies again on the same row, so the history stays in one place.
        var application = await _context.Applications
            .Include(item => item.Documents)
            .FirstOrDefaultAsync(item =>
                item.StudentProfileId == profile.StudentProfileId &&
                item.ScholarshipId == scholarship.ScholarshipId);

        var oldDocuments = new List<ApplicationDocument>();

        if (application == null)
        {
            application = new ScholarshipApplication
            {
                StudentProfileId = profile.StudentProfileId,
                ScholarshipId = scholarship.ScholarshipId
            };

            _context.Applications.Add(application);
        }
        else
        {
            oldDocuments = application.Documents.ToList();
            _context.ApplicationDocuments.RemoveRange(oldDocuments);
        }

        application.SubmittedAtUtc = DateTime.UtcNow;
        application.Status = ApplicationStatuses.Submitted;
        application.AdminRemarks = null;

        application.StatusHistory.Add(new ApplicationStatusHistory
        {
            ChangedByUserId = CurrentUserId(),
            Status = ApplicationStatuses.Submitted,
            ChangedAtUtc = DateTime.UtcNow,
            Remarks = application.ApplicationId > 0
                ? "Application submitted again by student."
                : "Application submitted by student."
        });

        var savedDocuments = new List<ApplicationDocument>();

        try
        {
            foreach (var (requirement, file) in uploads)
            {
                var document = await DocumentStorage.SaveAsync(
                    _environment,
                    file,
                    requirement);

                savedDocuments.Add(document);
                application.Documents.Add(document);
            }

            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            foreach (var document in savedDocuments)
            {
                DocumentStorage.Delete(_environment, document);
            }

            // Most likely a double click: the first request already created the application.
            TempData["Error"] =
                "You already applied for this scholarship.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception)
        {
            foreach (var document in savedDocuments)
            {
                DocumentStorage.Delete(_environment, document);
            }

            throw;
        }

        foreach (var document in oldDocuments)
        {
            DocumentStorage.Delete(_environment, document);
        }

        TempData["Success"] =
            "Application " + application.ReferenceNo + " submitted.";

        return RedirectToAction(
            nameof(Details),
            new { id = application.ApplicationId });
    }

    // ---------- Edit documents / cancel (students, only while Pending) ----------

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var application = await LoadOwnApplicationAsync(id.Value);

        if (application == null)
        {
            return NotFound();
        }

        if (!application.IsPending)
        {
            TempData["Error"] =
                "Only a Pending application can be edited.";

            return RedirectToAction(nameof(Details), new { id });
        }

        return View(application);
    }

    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id)
    {
        var application = await LoadOwnApplicationAsync(id);

        if (application == null)
        {
            return NotFound();
        }

        if (!application.IsPending)
        {
            TempData["Error"] =
                "Only a Pending application can be edited.";

            return RedirectToAction(nameof(Details), new { id });
        }

        var alreadyHave = application.Documents
            .Where(document => document.RequirementId != null)
            .Select(document => document.RequirementId!.Value)
            .ToHashSet();

        var uploads = await CollectUploadsAsync(
            application.Scholarship!.Requirements,
            alreadyHave);

        if (!ModelState.IsValid)
        {
            return View(application);
        }

        if (uploads.Count == 0)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        var savedDocuments = new List<ApplicationDocument>();
        var replacedDocuments = new List<ApplicationDocument>();

        try
        {
            foreach (var (requirement, file) in uploads)
            {
                var replaced = application.Documents.FirstOrDefault(
                    item =>
                        item.RequirementId == requirement.RequirementId);

                var document = await DocumentStorage.SaveAsync(
                    _environment,
                    file,
                    requirement);

                savedDocuments.Add(document);
                application.Documents.Add(document);

                if (replaced != null)
                {
                    application.Documents.Remove(replaced);
                    _context.ApplicationDocuments.Remove(replaced);
                    replacedDocuments.Add(replaced);
                }
            }

            _context.ApplicationStatusHistory.Add(
                new ApplicationStatusHistory
                {
                    ApplicationId = application.ApplicationId,
                    ChangedByUserId = CurrentUserId(),
                    Status = application.Status,
                    ChangedAtUtc = DateTime.UtcNow,
                    Remarks = "Documents updated by student."
                });

            await _context.SaveChangesAsync();
        }
        catch (Exception)
        {
            foreach (var document in savedDocuments)
            {
                DocumentStorage.Delete(_environment, document);
            }

            throw;
        }

        foreach (var document in replacedDocuments)
        {
            DocumentStorage.Delete(_environment, document);
        }

        TempData["Success"] = "Your documents were updated.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var application = await LoadOwnApplicationAsync(id);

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
                ChangedByUserId = CurrentUserId(),
                Status = ApplicationStatuses.Withdrawn,
                ChangedAtUtc = DateTime.UtcNow,
                Remarks = "Application cancelled by student."
            });

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Application " + application.ReferenceNo + " was cancelled.";

        return RedirectToAction(nameof(Index));
    }

    // ---------- Admin: decide ----------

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
            .FirstOrDefaultAsync(item =>
                item.ApplicationId == id);

        if (application == null)
        {
            return NotFound();
        }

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

        await _context.SaveChangesAsync();

        TempData["Success"] = "Application status updated.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Documents ----------

    // Students can open their own files, admins any. Shown inline; add ?download=true to save.
    public async Task<IActionResult> Document(int id, bool download = false)
    {
        var document = await _context.ApplicationDocuments
            .AsNoTracking()
            .Include(item => item.Application)
                .ThenInclude(application => application!.StudentProfile)
            .FirstOrDefaultAsync(item => item.DocumentId == id);

        if (document == null)
        {
            return NotFound();
        }

        if (User.IsInRole("Student"))
        {
            if (document.Application?.StudentProfile?.UserId != CurrentUserId())
            {
                return NotFound();
            }
        }
        else if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var path = DocumentStorage.PathFor(_environment, document);

        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return download
            ? PhysicalFile(path, document.ContentType, document.FileName)
            : PhysicalFile(path, document.ContentType);
    }

    // ---------- helpers ----------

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

    private async Task<ScholarshipApplication?> LoadOwnApplicationAsync(
        int applicationId)
    {
        var userId = CurrentUserId();

        return await _context.Applications
            .Include(item => item.Scholarship)
                .ThenInclude(scholarship => scholarship!.Requirements)
            .Include(item => item.Documents)
            .Include(item => item.StudentProfile)
            .AsSplitQuery()
            .FirstOrDefaultAsync(item =>
                item.ApplicationId == applicationId &&
                item.StudentProfile!.UserId == userId);
    }

    // Why this student cannot apply right now, or null when they can.
    private async Task<string?> CannotApplyReasonAsync(
        Scholarship scholarship,
        StudentProfile profile)
    {
        var today = DateTime.Today;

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

    public static string UploadKey(ScholarshipRequirement requirement)
    {
        return "file_" + requirement.RequirementId;
    }

    // Reads and checks the files posted for each requirement. Problems go on ModelState under the file's key.
    private async Task<List<(ScholarshipRequirement Requirement, IFormFile File)>>
        CollectUploadsAsync(
            IEnumerable<ScholarshipRequirement> requirements,
            ISet<int> alreadyHave)
    {
        var uploads =
            new List<(ScholarshipRequirement Requirement, IFormFile File)>();

        foreach (var requirement in requirements.OrderBy(item => item.RequirementId))
        {
            var key = UploadKey(requirement);
            var file = Request.HasFormContentType
                ? Request.Form.Files.GetFile(key)
                : null;

            if (file == null || string.IsNullOrWhiteSpace(file.FileName))
            {
                if (requirement.IsRequired
                    && !alreadyHave.Contains(requirement.RequirementId))
                {
                    ModelState.AddModelError(
                        key,
                        "Attach your " + requirement.Name + ".");
                }

                continue;
            }

            var problem = await DocumentStorage.ValidateAsync(file, requirement);

            if (problem != null)
            {
                ModelState.AddModelError(key, problem);
                continue;
            }

            uploads.Add((requirement, file));
        }

        return uploads;
    }
}
