using System.Linq;
using System.Threading.Tasks;
using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.ViewComponents
{
    // The "Eligibility rules" and "Requirements" cards on a scholarship page.
    // Students also see how their own profile matches. Admins (manage = true) get Add / Edit / Delete.
    // Read only: it never changes data.
    public class ScholarshipRulesViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ScholarshipRulesViewComponent(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync(int scholarshipId, bool manage = false)
        {
            var criteria = await _context.EligibilityCriteria
                .AsNoTracking()
                .Where(item => item.ScholarshipId == scholarshipId)
                .OrderBy(item => item.Field)
                .ToListAsync();

            var requirements = await _context.ScholarshipRequirements
                .AsNoTracking()
                .Where(item => item.ScholarshipId == scholarshipId)
                .OrderBy(item => item.Name)
                .ToListAsync();

            var state = new ScholarshipRulesState
            {
                ScholarshipId = scholarshipId,
                Criteria = criteria,
                Requirements = requirements,
                Manage = manage && UserClaimsPrincipal.IsInRole("Admin"),
                IsStudent = UserClaimsPrincipal.IsInRole("Student")
            };

            if (state.IsStudent)
            {
                var userId = _userManager.GetUserId(UserClaimsPrincipal);

                var profile = string.IsNullOrEmpty(userId)
                    ? null
                    : await _context.StudentProfiles
                        .AsNoTracking()
                        .FirstOrDefaultAsync(item => item.UserId == userId);

                if (profile != null)
                {
                    state.HasProfile = true;
                    state.Match = EligibilityMatcher.Evaluate(profile, criteria);
                }
            }

            return View(state);
        }
    }
}
