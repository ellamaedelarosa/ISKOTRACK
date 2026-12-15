using ISKOTrack.Data;
using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize(Roles = "Student")]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly NotificationService _notifications;

    public NotificationsController(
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
        var userId = CurrentUserId();

        await _notifications.SyncDeadlineRemindersAsync(userId);

        var items = await _context.Notifications
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(100)
            .ToListAsync();

        return View(items);
    }

    // Marks one notification as read, then goes to the page it is about.
    public async Task<IActionResult> Open(int id)
    {
        var userId = CurrentUserId();

        var item = await _context.Notifications
            .FirstOrDefaultAsync(notification =>
                notification.NotificationId == id
                && notification.UserId == userId);

        if (item == null)
        {
            return NotFound();
        }

        if (!item.IsRead)
        {
            item.IsRead = true;
            await _context.SaveChangesAsync();
        }

        if (!string.IsNullOrEmpty(item.Url) && Url.IsLocalUrl(item.Url))
        {
            return LocalRedirect(item.Url);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = CurrentUserId();

        await _context.Notifications
            .Where(item => item.UserId == userId && !item.IsRead)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(item => item.IsRead, true));

        return RedirectToAction(nameof(Index));
    }

    private string CurrentUserId()
    {
        return _userManager.GetUserId(User)
            ?? throw new InvalidOperationException(
                "Current user was not found.");
    }
}
