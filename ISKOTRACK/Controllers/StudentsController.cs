using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers
{
  
    [Authorize(Roles = "Admin")]
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Students
        public async Task<IActionResult> Index()
        {
            var students = await _userManager.GetUsersInRoleAsync("Student");

            var profiles = await _context.StudentProfiles
                .AsNoTracking()
                .ToListAsync();

            var rows = students
                .OrderBy(student => student.LastName)
                .ThenBy(student => student.FirstName)
                .Select(student =>
                {
                    var profile = profiles
                        .FirstOrDefault(item => item.UserId == student.Id);

                    return new StudentRowViewModel
                    {
                        Name = student.DisplayName(),
                        Email = student.Email ?? string.Empty,
                        StudentNumber = profile?.StudentNumber ?? student.StudentNumber(),
                        Program = profile?.Program,
                        YearLevel = profile?.YearLevel,
                        Gwa = profile?.Gwa,
                        HasProfile = profile != null
                    };
                })
                .ToList();

            return View(rows);
        }
    }
}
