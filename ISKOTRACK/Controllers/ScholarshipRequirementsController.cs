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

    public ScholarshipRequirementsController(
        ApplicationDbContext context)
    {
        _context = context;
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
        [Bind(
            "ScholarshipId,Name,IsRequired,AllowedFileTypes,MaxFileSizeBytes")]
        ScholarshipRequirement requirement)
    {
        var scholarshipExists = await _context.Scholarships
            .AnyAsync(item =>
                item.ScholarshipId == requirement.ScholarshipId);

        if (!scholarshipExists)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Scholarship = await _context.Scholarships
                .FindAsync(requirement.ScholarshipId);

            return View(requirement);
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
        [Bind(
            "RequirementId,ScholarshipId,Name,IsRequired,AllowedFileTypes,MaxFileSizeBytes")]
        ScholarshipRequirement requirement)
    {
        if (id != requirement.RequirementId)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(requirement);
        }

        var existingRequirement =
            await _context.ScholarshipRequirements
                .FirstOrDefaultAsync(item =>
                    item.RequirementId == id);

        if (existingRequirement == null)
        {
            return NotFound();
        }

        existingRequirement.Name = requirement.Name;
        existingRequirement.IsRequired = requirement.IsRequired;
        existingRequirement.AllowedFileTypes =
            requirement.AllowedFileTypes;
        existingRequirement.MaxFileSizeBytes =
            requirement.MaxFileSizeBytes;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new
        {
            scholarshipId = requirement.ScholarshipId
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

        _context.ScholarshipRequirements.Remove(requirement);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new
        {
            scholarshipId
        });
    }
}