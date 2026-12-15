using ISKOTrack.Data;
using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize]
public class ApplicationDocumentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly NotificationService _notifications;

    public ApplicationDocumentsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment,
        NotificationService notifications)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _notifications = notifications;
    }

    public async Task<IActionResult> Index(int applicationId)
    {
        var application = await _context.Applications
            .AsNoTracking()
            .Include(item => item.Scholarship)
            .Include(item => item.StudentProfile)
            .ThenInclude(profile => profile!.User)
            .FirstOrDefaultAsync(item =>
                item.ApplicationId == applicationId);

        if (application == null)
        {
            return NotFound();
        }

        if (!CanViewApplication(application))
        {
            return Forbid();
        }

        var requirements = await _context.ScholarshipRequirements
            .AsNoTracking()
            .Where(requirement =>
                requirement.ScholarshipId ==
                application.ScholarshipId)
            .OrderBy(requirement => requirement.Name)
            .ToListAsync();

        var documents = await _context.ApplicationDocuments
            .AsNoTracking()
            .Include(document => document.Requirement)
            .Where(document =>
                document.ApplicationId == applicationId)
            .OrderBy(document => document.Requirement!.Name)
            .ToListAsync();

        var model = new ApplicationDocumentsViewModel
        {
            Application = application,
            Requirements = requirements,
            Documents = documents
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Student")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        int applicationId,
        int requirementId,
        IFormFile? file)
    {
        var application = await _context.Applications
            .Include(item => item.StudentProfile)
            .FirstOrDefaultAsync(item =>
                item.ApplicationId == applicationId);

        if (application == null)
        {
            return NotFound();
        }

        if (!CanViewApplication(application))
        {
            return Forbid();
        }

        var requirement =
            await _context.ScholarshipRequirements
                .FirstOrDefaultAsync(item =>
                    item.RequirementId == requirementId &&
                    item.ScholarshipId ==
                        application.ScholarshipId);

        if (requirement == null)
        {
            return NotFound();
        }

        if (!application.IsPending)
        {
            TempData["Error"] =
                "Documents can only be changed while the application is Pending.";

            return RedirectToAction(
                nameof(Index),
                new { applicationId });
        }

        var validationError =
            await UploadRules.ValidateAsync(file, requirement);

        if (validationError != null)
        {
            TempData["Error"] = validationError;

            return RedirectToAction(
                nameof(Index),
                new { applicationId });
        }

        var existingDocument =
            await _context.ApplicationDocuments
                .FirstOrDefaultAsync(document =>
                    document.ApplicationId == applicationId &&
                    document.RequirementId == requirementId);

        if (existingDocument != null &&
            existingDocument.Status !=
                ApplicationDocumentStatuses.Pending)
        {
            TempData["Error"] =
                "This document can no longer be replaced.";

            return RedirectToAction(
                nameof(Index),
                new { applicationId });
        }

        var savedPath = await SaveFileAsync(
            file!,
            applicationId);

        var oldPath =
            existingDocument?.StoredFilePath;

        if (existingDocument == null)
        {
            _context.ApplicationDocuments.Add(
                new ApplicationDocument
                {
                    ApplicationId = applicationId,
                    RequirementId = requirementId,
                    OriginalFileName =
                        Path.GetFileName(file!.FileName),
                    StoredFilePath = savedPath,
                    ContentType =
                        UploadRules.ContentTypeFor(file.FileName),
                    FileSizeBytes = file.Length,
                    UploadedAtUtc = DateTime.UtcNow,
                    Status =
                        ApplicationDocumentStatuses.Pending
                });
        }
        else
        {
            existingDocument.OriginalFileName =
                Path.GetFileName(file!.FileName);

            existingDocument.StoredFilePath =
                savedPath;

            existingDocument.ContentType =
                UploadRules.ContentTypeFor(file.FileName);

            existingDocument.FileSizeBytes =
                file.Length;

            existingDocument.UploadedAtUtc =
                DateTime.UtcNow;

            existingDocument.Status =
                ApplicationDocumentStatuses.Pending;

            existingDocument.AdminRemarks = null;
        }

        try
        {
            await _context.SaveChangesAsync();

            DeleteStoredFile(oldPath);

            TempData["Success"] =
                "Document uploaded successfully.";
        }
        catch
        {
            DeleteStoredFile(savedPath);
            throw;
        }

        return RedirectToAction(
            nameof(Index),
            new { applicationId });
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id, bool preview = false)
    {
        var document = await _context.ApplicationDocuments
            .AsNoTracking()
            .Include(item => item.Application)
            .ThenInclude(application =>
                application!.StudentProfile)
            .FirstOrDefaultAsync(item =>
                item.ApplicationDocumentId == id);

        if (document == null ||
            document.Application == null)
        {
            return NotFound();
        }

        if (!CanViewApplication(document.Application))
        {
            return Forbid();
        }

        var physicalPath =
            GetPhysicalFilePath(
                document.StoredFilePath);

        if (physicalPath == null ||
            !System.IO.File.Exists(physicalPath))
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return preview
            ? PhysicalFile(physicalPath, document.ContentType)
            : PhysicalFile(
                physicalPath,
                document.ContentType,
                document.OriginalFileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Delete(int id)
    {
        var document = await _context.ApplicationDocuments
            .Include(item => item.Application)
            .ThenInclude(application =>
                application!.StudentProfile)
            .FirstOrDefaultAsync(item =>
                item.ApplicationDocumentId == id);

        if (document == null ||
            document.Application == null)
        {
            return NotFound();
        }

        if (!CanViewApplication(document.Application))
        {
            return Forbid();
        }

        if (document.Status !=
                ApplicationDocumentStatuses.Pending ||
            !document.Application.IsPending)
        {
            TempData["Error"] =
                "Only pending documents of a pending application can be deleted.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    applicationId =
                        document.ApplicationId
                });
        }

        var applicationId = document.ApplicationId;
        var storedPath = document.StoredFilePath;

        _context.ApplicationDocuments.Remove(document);
        await _context.SaveChangesAsync();

        DeleteStoredFile(storedPath);

        return RedirectToAction(
            nameof(Index),
            new { applicationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Review(
        int id,
        string status,
        string? adminRemarks)
    {
        if (!ApplicationDocumentStatuses.IsValid(status))
        {
            return BadRequest("Invalid document status.");
        }

        var document = await _context.ApplicationDocuments
            .Include(item => item.Application)
            .FirstOrDefaultAsync(item =>
                item.ApplicationDocumentId == id);

        if (document == null ||
            document.Application == null)
        {
            return NotFound();
        }

        adminRemarks = string.IsNullOrWhiteSpace(adminRemarks)
            ? null
            : adminRemarks.Trim();

        if (adminRemarks != null && adminRemarks.Length > 1000)
        {
            TempData["Error"] =
                "Remarks must be 1000 characters or fewer.";

            return RedirectToAction(
                nameof(Index),
                new { applicationId = document.ApplicationId });
        }

        var normalizedStatus =
            ApplicationDocumentStatuses.Normalize(status);

        if (normalizedStatus ==
                ApplicationDocumentStatuses.Rejected &&
            string.IsNullOrWhiteSpace(adminRemarks))
        {
            TempData["Error"] =
                "Remarks are required when rejecting a document.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    applicationId =
                        document.ApplicationId
                });
        }

        var previousStatus = document.Status;

        document.Status = normalizedStatus;
        document.AdminRemarks = adminRemarks;

        if (normalizedStatus != previousStatus &&
            normalizedStatus != ApplicationDocumentStatuses.Pending)
        {
            var owner = await _context.Applications
                .AsNoTracking()
                .Where(item =>
                    item.ApplicationId == document.ApplicationId)
                .Select(item => new
                {
                    item.StudentProfile!.UserId,
                    ScholarshipTitle = item.Scholarship!.Title
                })
                .FirstOrDefaultAsync();

            var requirementName = await _context.ScholarshipRequirements
                .AsNoTracking()
                .Where(item =>
                    item.RequirementId == document.RequirementId)
                .Select(item => item.Name)
                .FirstOrDefaultAsync();

            if (owner != null)
            {
                _notifications.DocumentReviewed(
                    owner.UserId,
                    requirementName ?? "A document",
                    owner.ScholarshipTitle,
                    normalizedStatus,
                    adminRemarks,
                    Url.Action(
                        nameof(Index),
                        new { applicationId = document.ApplicationId }));
            }
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Document marked " + normalizedStatus + ".";

        return RedirectToAction(
            nameof(Index),
            new
            {
                applicationId =
                    document.ApplicationId
            });
    }

    private string CurrentUserId()
    {
        return _userManager.GetUserId(User)
            ?? throw new InvalidOperationException(
                "Current user was not found.");
    }

    private bool CanViewApplication(
        ScholarshipApplication application)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        if (!User.IsInRole("Student"))
        {
            return false;
        }

        var userId = CurrentUserId();

        return application.StudentProfile != null &&
               application.StudentProfile.UserId == userId;
    }

    private async Task<string> SaveFileAsync(
        IFormFile file,
        int applicationId)
    {
        var webRoot =
            _environment.WebRootPath;

        var folder = Path.Combine(
            webRoot,
            "uploads",
            "application-documents",
            applicationId.ToString());

        Directory.CreateDirectory(folder);

        var extension = Path.GetExtension(
            file.FileName).ToLowerInvariant();

        var fileName =
            $"{Guid.NewGuid():N}{extension}";

        var physicalPath =
            Path.Combine(folder, fileName);

        await using var stream =
            new FileStream(
                physicalPath,
                FileMode.Create);

        await file.CopyToAsync(stream);

        return $"/uploads/application-documents/" +
               $"{applicationId}/{fileName}";
    }

    private string? GetPhysicalFilePath(
        string storedFilePath)
    {
        var webRoot =
            Path.GetFullPath(
                _environment.WebRootPath +
                Path.DirectorySeparatorChar);

        var relativePath =
            storedFilePath
                .TrimStart('/')
                .Replace(
                    '/',
                    Path.DirectorySeparatorChar);

        var physicalPath =
            Path.GetFullPath(
                Path.Combine(
                    _environment.WebRootPath,
                    relativePath));

        if (!physicalPath.StartsWith(
                webRoot,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return physicalPath;
    }

    private void DeleteStoredFile(
        string? storedFilePath)
    {
        if (string.IsNullOrWhiteSpace(
                storedFilePath))
        {
            return;
        }

        var physicalPath =
            GetPhysicalFilePath(storedFilePath);

        if (physicalPath != null &&
            System.IO.File.Exists(physicalPath))
        {
            System.IO.File.Delete(physicalPath);
        }
    }
}