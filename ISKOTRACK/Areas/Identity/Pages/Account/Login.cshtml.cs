#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using ISKOTrack.Data;
using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ISKOTrack.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<LoginModel> _logger;
        private readonly EmailCodeService _emailCodes;

        public LoginModel(
            ApplicationDbContext context,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ILogger<LoginModel> logger,
            EmailCodeService emailCodes)
        {
            _context = context;
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
            _emailCodes = emailCodes;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        public string ReturnUrl { get; set; }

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
                if (user.EmailConfirmed && !user.TwoFactorEnabled)
                {
                    await _userManager.SetTwoFactorEnabledAsync(user, true);
                }

                var result = await _signInManager.PasswordSignInAsync(
                    user,
                    Input.Password,
                    Input.RememberMe,
                    lockoutOnFailure: true);

                if (result.Succeeded || result.RequiresTwoFactor)
                {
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
                }

                if (result.Succeeded)
                {
                    _logger.LogInformation("User logged in.");
                    return LocalRedirect(returnUrl);
                }

                if (result.RequiresTwoFactor)
                {
                    var outcome = await _emailCodes.SendSignInCodeAsync(user);

                    if (outcome.Result == CodeSendResult.Sent || outcome.Result == CodeSendResult.TooSoon)
                    {
                        return RedirectToPage(
                            "./LoginWithEmailCode",
                            new { ReturnUrl = returnUrl, RememberMe = Input.RememberMe });
                    }

                    await _signInManager.SignOutAsync();

                    ModelState.AddModelError(
                        string.Empty,
                        outcome.Result == CodeSendResult.NotConfigured
                            ? "The email service is not set up yet, so your login code could not be sent. Please contact the administrator."
                            : "We could not email your login code. Please try again in a moment.");

                    return Page();
                }

                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out.");
                    return RedirectToPage("./Lockout");
                }

                if (result.IsNotAllowed
                    && !await _userManager.IsEmailConfirmedAsync(user)
                    && await _userManager.CheckPasswordAsync(user, Input.Password))
                {
                    await _emailCodes.SendVerificationCodeAsync(user);

                    return RedirectToPage(
                        "./VerifyEmail",
                        new { Email = user.Email, ReturnUrl = returnUrl });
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

        private string ResolveReturnUrl(string returnUrl)
        {
            var home = Url.Content("~/");

            if (string.IsNullOrEmpty(returnUrl) || returnUrl == home)
            {
                return Url.Action("Index", "Dashboard", new { area = "" }) ?? home;
            }

            return returnUrl;
        }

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
