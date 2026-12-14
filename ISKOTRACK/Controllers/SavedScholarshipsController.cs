using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize(Roles = "Student")]
public class SavedScholarshipsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public SavedScholarshipsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId();

        var savedScholarships =
            await _context.SavedScholarships
                .AsNoTracking()
                .Include(saved => saved.Scholarship)
                .Where(saved =>
                    saved.UserId == userId &&
                    saved.Scholarship!.PublicationStatus ==
                        PublicationStatuses.Active)
                .OrderByDescending(saved => saved.SavedAtUtc)
                .ToListAsync();

        return View(savedScholarships);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        int scholarshipId,
        string? returnUrl)
    {
        var scholarshipExists =
            await _context.Scholarships.AnyAsync(
                scholarship =>
                    scholarship.ScholarshipId == scholarshipId &&
                    scholarship.PublicationStatus ==
                        PublicationStatuses.Active);

        if (!scholarshipExists)
        {
            return NotFound();
        }

        var userId = CurrentUserId();

        var alreadySaved =
            await _context.SavedScholarships.AnyAsync(saved =>
                saved.UserId == userId &&
                saved.ScholarshipId == scholarshipId);

        if (!alreadySaved)
        {
            _context.SavedScholarships.Add(
                new SavedScholarship
                {
                    UserId = userId,
                    ScholarshipId = scholarshipId,
                    SavedAtUtc = DateTime.UtcNow
                });

            await _context.SaveChangesAsync();
        }

        return RedirectBack(
            returnUrl,
            scholarshipId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unsave(
        int scholarshipId,
        string? returnUrl)
    {
        var userId = CurrentUserId();

        var savedScholarship =
            await _context.SavedScholarships
                .FirstOrDefaultAsync(saved =>
                    saved.UserId == userId &&
                    saved.ScholarshipId == scholarshipId);

        if (savedScholarship != null)
        {
            _context.SavedScholarships.Remove(
                savedScholarship);

            await _context.SaveChangesAsync();
        }

        return RedirectBack(
            returnUrl,
            scholarshipId);
    }

    private string CurrentUserId()
    {
        return _userManager.GetUserId(User)
            ?? throw new InvalidOperationException(
                "Current user was not found.");
    }

    private IActionResult RedirectBack(
        string? returnUrl,
        int scholarshipId)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(
            "Details",
            "Scholarships",
            new
            {
                id = scholarshipId
            })!;
    }
}