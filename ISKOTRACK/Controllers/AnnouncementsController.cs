using ISKOTrack.Data;
using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize]
public class AnnouncementsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notifications;

    public AnnouncementsController(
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
        var announcements = await _context.Announcements
            .AsNoTracking()
            .Include(item => item.PostedByUser)
            .OrderByDescending(item => item.PostedAtUtc)
            .ToListAsync();

        return View(announcements);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var announcement = await _context.Announcements
            .AsNoTracking()
            .Include(item => item.PostedByUser)
            .FirstOrDefaultAsync(item =>
                item.AnnouncementId == id);

        if (announcement == null)
        {
            return NotFound();
        }

        return View(announcement);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Title,Body")] Announcement announcement)
    {
        announcement.PostedByUserId =
            _userManager.GetUserId(User)
            ?? throw new InvalidOperationException(
                "Current user was not found.");

        announcement.PostedAtUtc = DateTime.UtcNow;

        ModelState.Remove(nameof(Announcement.PostedByUserId));
        ModelState.Remove(nameof(Announcement.PostedAtUtc));

        if (!ModelState.IsValid)
        {
            return View(announcement);
        }

        _context.Announcements.Add(announcement);
        await _context.SaveChangesAsync();

        await _notifications.AddForAllStudentsAsync(
            NotificationKinds.Announcement,
            "New announcement",
            announcement.Title,
            Url.Action(
                nameof(Details),
                new { id = announcement.AnnouncementId }));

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

        var announcement = await _context.Announcements
            .FindAsync(id);

        if (announcement == null)
        {
            return NotFound();
        }

        return View(announcement);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("AnnouncementId,Title,Body")]
        Announcement announcement)
    {
        if (id != announcement.AnnouncementId)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(announcement);
        }

        var existingAnnouncement =
            await _context.Announcements.FindAsync(id);

        if (existingAnnouncement == null)
        {
            return NotFound();
        }

        existingAnnouncement.Title = announcement.Title;
        existingAnnouncement.Body = announcement.Body;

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

        var announcement = await _context.Announcements
            .FindAsync(id);

        if (announcement == null)
        {
            return NotFound();
        }

        return View(announcement);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var announcement = await _context.Announcements
            .FindAsync(id);

        if (announcement == null)
        {
            return NotFound();
        }

        _context.Announcements.Remove(announcement);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}