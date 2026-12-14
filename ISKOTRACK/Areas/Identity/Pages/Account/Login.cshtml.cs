#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ISKOTrack.Areas.Identity.Pages.Account
{
    // The Log in page. It works like the default Identity one, with three differences:
    //  1. "Log in as" Student or Admin comes first (Role), then the form for that role.
    //  2. The box takes a PUP student number or an email address.
    //  3. After logging in, people land on the Dashboard instead of the Home page.
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(
            ApplicationDbContext context,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ILogger<LoginModel> logger)
        {
            _context = context;
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        public string ReturnUrl { get; set; }

        // "student" or "admin": the "Log in as" card the person picked. null shows the choice.
        [BindProperty(SupportsGet = true)]
        public string Role { get; set; }

        [TempData]
        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Enter your PUP student number or email.")]
            [Display(Name = "PUP Student Number or Email")]
            public string Login { get; set; }

            [Required]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl = ResolveReturnUrl(returnUrl);
            Role = NormalizeRole(Role);

            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ExternalLogins = (await _signInManager
                .GetExternalAuthenticationSchemesAsync())
                .ToList();

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl = ResolveReturnUrl(returnUrl);
            Role = NormalizeRole(Role);

            ExternalLogins = (await _signInManager
                .GetExternalAuthenticationSchemesAsync())
                .ToList();

            ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await FindUserAsync(Input.Login.Trim());

            if (user != null)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    user,
                    Input.Password,
                    Input.RememberMe,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    // The card the person picked has to match the account.
                    var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

                    if ((Role == "admin" && !isAdmin) || (Role == "student" && isAdmin))
                    {
                        await _signInManager.SignOutAsync();

                        ModelState.AddModelError(
                            string.Empty,
                            Role == "admin"
                                ? "This is not an admin account. Choose Student instead."
                                : "This is an admin account. Choose Admin instead.");

                        return Page();
                    }

                    _logger.LogInformation("User logged in.");
                    return LocalRedirect(returnUrl);
                }

                if (result.RequiresTwoFactor)
                {
                    return RedirectToPage(
                        "./LoginWith2fa",
                        new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
                }

                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out.");
                    return RedirectToPage("./Lockout");
                }

                if (result.IsNotAllowed)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Your account is not confirmed yet. Confirm your email first, then log in.");

                    return Page();
                }
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");

            return Page();
        }

        private static string NormalizeRole(string role)
        {
            var value = role?.Trim().ToLowerInvariant();

            return value == "student" || value == "admin" ? value : null;
        }

        // A person who goes straight to the Log in page (no page to go back to)
        // lands on the Dashboard after logging in. Anyone sent here from a page that
        // needs a login goes back to that page.
        private string ResolveReturnUrl(string returnUrl)
        {
            var home = Url.Content("~/");

            if (string.IsNullOrEmpty(returnUrl) || returnUrl == home)
            {
                return Url.Action("Index", "Dashboard", new { area = "" }) ?? home;
            }

            return returnUrl;
        }

        // Email address, or the PUP student number. New accounts use the student number
        // as the user name. Older accounts are found through their student profile.
        private async Task<ApplicationUser> FindUserAsync(string login)
        {
            if (login.Contains('@'))
            {
                return await _userManager.FindByEmailAsync(login);
            }

            var user = await _userManager.FindByNameAsync(login);

            if (user != null)
            {
                return user;
            }

            var studentNumber = login.ToUpperInvariant();

            var userId = await _context.StudentProfiles
                .AsNoTracking()
                .Where(profile => profile.StudentNumber == studentNumber)
                .Select(profile => profile.UserId)
                .FirstOrDefaultAsync();

            return userId == null
                ? null
                : await _userManager.FindByIdAsync(userId);
        }
    }
}
