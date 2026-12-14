using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

public class ScholarshipsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ScholarshipsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var query = _context.Scholarships
            .AsNoTracking()
            .AsQueryable();

        // Draft and Inactive scholarships are for admins only.
        if (!User.IsInRole("Admin"))
        {
            query = query.Where(item =>
                item.PublicationStatus == PublicationStatuses.Active);
        }

        var scholarships = await query
            .OrderBy(item => item.Deadline)
            .ToListAsync();

        if (User.IsInRole("Student"))
        {
            var userId = _userManager.GetUserId(User);

            if (userId != null)
            {
                var savedIds = await _context.SavedScholarships
                    .Where(saved =>
                        saved.UserId == userId)
                    .Select(saved =>
                        saved.ScholarshipId)
                    .ToListAsync();

                ViewBag.SavedScholarshipIds =
                    savedIds.ToHashSet();
            }
            else
            {
                ViewBag.SavedScholarshipIds =
                    new HashSet<int>();
            }
        }
        else
        {
            ViewBag.SavedScholarshipIds =
                new HashSet<int>();
        }

        return View(scholarships);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var scholarship = await _context.Scholarships
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == id);

        if (scholarship == null)
        {
            return NotFound();
        }

        // A hidden scholarship stays reachable for a student who already applied to it.
        if (!scholarship.IsPublished && !User.IsInRole("Admin"))
        {
            var userId = _userManager.GetUserId(User);

            var applied = userId != null &&
                await _context.Applications.AnyAsync(application =>
                    application.ScholarshipId == scholarship.ScholarshipId &&
                    application.StudentProfile!.UserId == userId);

            if (!applied)
            {
                return NotFound();
            }
        }

        if (User.IsInRole("Student"))
        {
            var userId = _userManager.GetUserId(User);

            ViewBag.IsSaved =
                userId != null &&
                await _context.SavedScholarships
                    .AnyAsync(saved =>
                        saved.UserId == userId &&
                        saved.ScholarshipId ==
                            scholarship.ScholarshipId);
        }
        else
        {
            ViewBag.IsSaved = false;
        }

        return View(scholarship);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [Bind("Title,Provider,Description,AwardAmount,OpensAtUtc,Deadline,PublicationStatus")]
        Scholarship scholarship)
    {
        if (!ModelState.IsValid)
        {
            return View(scholarship);
        }

        _context.Scholarships.Add(scholarship);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var scholarship = await _context.Scholarships
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == id);

        if (scholarship == null)
        {
            return NotFound();
        }

        return View(scholarship);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(
        int id,
        [Bind(
            "ScholarshipId,Title,Provider,Description,AwardAmount,OpensAtUtc,Deadline,PublicationStatus")]
        Scholarship scholarship)
    {
        if (id != scholarship.ScholarshipId)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(scholarship);
        }

        var existingScholarship =
            await _context.Scholarships
                .FirstOrDefaultAsync(item =>
                    item.ScholarshipId == id);

        if (existingScholarship == null)
        {
            return NotFound();
        }

        existingScholarship.Title =
            scholarship.Title;

        existingScholarship.Provider =
            scholarship.Provider;

        existingScholarship.Description =
            scholarship.Description;

        existingScholarship.Deadline =
            scholarship.Deadline;

        existingScholarship.AwardAmount =
            scholarship.AwardAmount;

        existingScholarship.OpensAtUtc =
            scholarship.OpensAtUtc;

        existingScholarship.PublicationStatus =
            scholarship.PublicationStatus;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var scholarship = await _context.Scholarships
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == id);

        if (scholarship == null)
        {
            return NotFound();
        }

        return View(scholarship);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(
        int id)
    {
        var scholarship =
            await _context.Scholarships
                .FirstOrDefaultAsync(item =>
                    item.ScholarshipId == id);

        if (scholarship == null)
        {
            return NotFound();
        }

        // Applications keep their scholarship, so one with applications is switched to Inactive instead.
        var hasApplications = await _context.Applications
            .AnyAsync(application => application.ScholarshipId == id);

        if (hasApplications)
        {
            TempData["Error"] =
                "This scholarship already has applications, so it cannot be deleted. Set it to Inactive instead.";

            return RedirectToAction(nameof(Edit), new { id });
        }

        _context.Scholarships.Remove(scholarship);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}