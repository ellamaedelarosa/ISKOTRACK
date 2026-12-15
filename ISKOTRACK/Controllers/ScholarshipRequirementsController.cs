using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize]
public class ScholarshipRequirementsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public ScholarshipRequirementsController(
        ApplicationDbContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<IActionResult> Index(int scholarshipId)
    {
        var scholarship = await _context.Scholarships
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == scholarshipId);

        if (scholarship == null)
        {
            return NotFound();
        }

        ViewBag.Scholarship = scholarship;

        var requirements = await _context.ScholarshipRequirements
            .AsNoTracking()
            .Where(item => item.ScholarshipId == scholarshipId)
            .OrderBy(item => item.Name)
            .ToListAsync();

        return View(requirements);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(int scholarshipId)
    {
        var scholarship = await _context.Scholarships
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == scholarshipId);

        if (scholarship == null)
        {
            return NotFound();
        }

        ViewBag.Scholarship = scholarship;

        return View(new ScholarshipRequirement
        {
            ScholarshipId = scholarshipId
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("ScholarshipId,Name,IsRequired,AllowedFileTypes,MaxFileSizeBytes")]
        ScholarshipRequirement requirement,
        IFormFile? templateFile)
    {
        var scholarshipExists = await _context.Scholarships
            .AnyAsync(item =>
                item.ScholarshipId == requirement.ScholarshipId);

        if (!scholarshipExists)
        {
            return NotFound();
        }

        if (templateFile != null && templateFile.Length > 0)
        {
            var validationError = ValidateTemplateFile(templateFile);
            if (validationError != null)
            {
                ModelState.AddModelError("templateFile", validationError);
            }
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Scholarship = await _context.Scholarships
                .FindAsync(requirement.ScholarshipId);

            return View(requirement);
        }

        if (templateFile != null && templateFile.Length > 0)
        {
            var saved = await SaveTemplateFileAsync(templateFile);
            requirement.TemplateOriginalFileName = saved.OriginalFileName;
            requirement.TemplateStoredFilePath = saved.StoredFilePath;
        }

        _context.ScholarshipRequirements.Add(requirement);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new
        {
            scholarshipId = requirement.ScholarshipId
        });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var requirement = await _context.ScholarshipRequirements
            .Include(item => item.Scholarship)
            .FirstOrDefaultAsync(item =>
                item.RequirementId == id);

        if (requirement == null)
        {
            return NotFound();
        }

        return View(requirement);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("RequirementId,ScholarshipId,Name,IsRequired,AllowedFileTypes,MaxFileSizeBytes")]
        ScholarshipRequirement requirement,
        IFormFile? templateFile,
        bool removeTemplate = false)
    {
        if (id != requirement.RequirementId)
        {
            return NotFound();
        }

        var existingRequirement =
            await _context.ScholarshipRequirements
                .Include(item => item.Scholarship)
                .FirstOrDefaultAsync(item =>
                    item.RequirementId == id);

        if (existingRequirement == null)
        {
            return NotFound();
        }

        if (templateFile != null && templateFile.Length > 0)
        {
            var validationError = ValidateTemplateFile(templateFile);
            if (validationError != null)
            {
                ModelState.AddModelError("templateFile", validationError);
            }
        }

        if (!ModelState.IsValid)
        {
            requirement.Scholarship = existingRequirement.Scholarship;
            requirement.TemplateOriginalFileName = existingRequirement.TemplateOriginalFileName;
            requirement.TemplateStoredFilePath = existingRequirement.TemplateStoredFilePath;
            return View(requirement);
        }

        existingRequirement.Name = requirement.Name;
        existingRequirement.IsRequired = requirement.IsRequired;
        existingRequirement.AllowedFileTypes = requirement.AllowedFileTypes;
        existingRequirement.MaxFileSizeBytes = requirement.MaxFileSizeBytes;

        if (removeTemplate && !string.IsNullOrEmpty(existingRequirement.TemplateStoredFilePath))
        {
            DeleteTemplateFile(existingRequirement.TemplateStoredFilePath);
            existingRequirement.TemplateOriginalFileName = null;
            existingRequirement.TemplateStoredFilePath = null;
        }

        if (templateFile != null && templateFile.Length > 0)
        {
            if (!string.IsNullOrEmpty(existingRequirement.TemplateStoredFilePath))
            {
                DeleteTemplateFile(existingRequirement.TemplateStoredFilePath);
            }

            var saved = await SaveTemplateFileAsync(templateFile);
            existingRequirement.TemplateOriginalFileName = saved.OriginalFileName;
            existingRequirement.TemplateStoredFilePath = saved.StoredFilePath;
        }

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new
        {
            scholarshipId = existingRequirement.ScholarshipId
        });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var requirement = await _context.ScholarshipRequirements
            .Include(item => item.Scholarship)
            .FirstOrDefaultAsync(item =>
                item.RequirementId == id);

        if (requirement == null)
        {
            return NotFound();
        }

        return View(requirement);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var requirement = await _context.ScholarshipRequirements
            .FirstOrDefaultAsync(item =>
                item.RequirementId == id);

        if (requirement == null)
        {
            return NotFound();
        }

        var scholarshipId = requirement.ScholarshipId;

        var hasDocuments = await _context.ApplicationDocuments
            .AnyAsync(document => document.RequirementId == id);

        if (hasDocuments)
        {
            TempData["Error"] =
                "Students already uploaded documents for this requirement, so it cannot be deleted. Make it optional instead.";

            return RedirectToAction(nameof(Index), new
            {
                scholarshipId
            });
        }

        if (!string.IsNullOrEmpty(requirement.TemplateStoredFilePath))
        {
            DeleteTemplateFile(requirement.TemplateStoredFilePath);
        }

        _context.ScholarshipRequirements.Remove(requirement);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new
        {
            scholarshipId
        });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadTemplate(int id)
    {
        var requirement = await _context.ScholarshipRequirements
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.RequirementId == id);

        if (requirement == null)
        {
            return NotFound();
        }

        if (!string.IsNullOrEmpty(requirement.TemplateStoredFilePath))
        {
            var relativePath = requirement.TemplateStoredFilePath.TrimStart('/');
            var fullPath = Path.Combine(_environment.WebRootPath, relativePath);

            if (System.IO.File.Exists(fullPath))
            {
                var fileBytes = await System.IO.File.ReadAllBytesAsync(fullPath);
                var downloadName = requirement.TemplateOriginalFileName ?? Path.GetFileName(fullPath);
                return File(fileBytes, "application/octet-stream", downloadName);
            }
        }

        return RedirectToAction(nameof(ApplicationFormTemplate), new { id = requirement.RequirementId });
    }

    [HttpGet]
    public async Task<IActionResult> ApplicationFormTemplate(int? id)
    {
        var requirement = id.HasValue
            ? await _context.ScholarshipRequirements
                .Include(item => item.Scholarship)
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.RequirementId == id)
            : null;

        return View(requirement);
    }

    private static string? ValidateTemplateFile(IFormFile file)
    {
        const long maxTemplateBytes = 5 * 1024 * 1024;
        if (file.Length > maxTemplateBytes)
        {
            return "Template file size must not exceed 5 MB.";
        }

        var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".png", ".jpg", ".jpeg" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
        {
            return "Template file must be a PDF, Word document (DOC/DOCX), or image (JPG/PNG).";
        }
        return null;
    }
    private async Task<(string OriginalFileName, string StoredFilePath)> SaveTemplateFileAsync(IFormFile file)
    {
        var templatesFolder = Path.Combine(_environment.WebRootPath, "templates");
        Directory.CreateDirectory(templatesFolder);
        var safeName = Path.GetFileName(file.FileName);
        var uniqueFileName = $"{Guid.NewGuid()}_{safeName}";
        var fullPath = Path.Combine(templatesFolder, uniqueFileName);
        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);
        return (safeName, "/templates/" + uniqueFileName);
    }
    private void DeleteTemplateFile(string storedFilePath)
    {
        var relativePath = storedFilePath.TrimStart('/');
        var fullPath = Path.Combine(_environment.WebRootPath, relativePath);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}