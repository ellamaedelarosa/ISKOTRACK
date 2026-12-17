using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ISKOTrack.ViewComponents
{
    public class NotificationBellViewComponent : ViewComponent
    {
        private readonly NotificationService _notifications;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationBellViewComponent(
            NotificationService notifications,
            UserManager<ApplicationUser> userManager)
        {
            _notifications = notifications;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (!UserClaimsPrincipal.IsInRole("Student"))
            {
                return Content(string.Empty);
            }

            var userId = _userManager.GetUserId(UserClaimsPrincipal);

            if (userId == null)
            {
                return Content(string.Empty);
            }

            await _notifications.SyncDeadlineRemindersAsync(userId);

            var unread = await _notifications.CountUnreadAsync(userId);

            return View(unread);
        }
    }
}
