using System;
using System.Linq;
using System.Threading.Tasks;
using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.ViewComponents
{
    
    public class ApplyButtonViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ApplyButtonViewComponent(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync(Scholarship scholarship)
        {
            var userId = _userManager.GetUserId(UserClaimsPrincipal);
            var today = DateTime.Today;
            int? applicationId = null;
            var notEligible = false;

            if (!string.IsNullOrEmpty(userId))
            {
                var existing = await _context.Applications
                    .AsNoTracking()
                    .Where(item =>
                        item.ScholarshipId == scholarship.ScholarshipId &&
                        item.StudentProfile!.UserId == userId)
                    .Select(item => new { item.ApplicationId, item.Status })
                    .FirstOrDefaultAsync();

                // A cancelled application does not block applying again.
                if (existing != null && existing.Status != ApplicationStatuses.Withdrawn)
                {
                    applicationId = existing.ApplicationId;
                }

                if (applicationId == null)
                {
                    var matches = await EligibilityMatcher.LoadAsync(
                        _context,
                        userId,
                        new[] { scholarship.ScholarshipId });

                    var match = matches.For(scholarship.ScholarshipId);

                    notEligible = match != null
                        && match.Level == MatchLevel.NotEligible;
                }
            }

            return View(new ApplyButtonState
            {
                ScholarshipId = scholarship.ScholarshipId,
                Closed = scholarship.IsClosed(today),
                NotOpenYet = !scholarship.HasOpened(today),
                OpensOn = scholarship.OpensAtUtc,
                Unavailable = !scholarship.IsPublished,
                NotEligible = notEligible,
                ApplicationId = applicationId
            });
        }
    }
}
