#nullable disable

using System.ComponentModel.DataAnnotations;
using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ISKOTrack.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class VerifyEmailModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly EmailCodeService _emailCodes;
        private readonly ILogger<VerifyEmailModel> _logger;

        public VerifyEmailModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            EmailCodeService emailCodes,
            ILogger<VerifyEmailModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailCodes = emailCodes;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Email { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        public string MaskedEmail { get; set; }

        [TempData]
        public string StatusMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Enter the 6-digit code from your email.")]
            [Display(Name = "Verification code")]
            public string Code { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await FindPendingUserAsync();

            if (user == null)
            {
                return RedirectToPage("./Login");
            }

            MaskedEmail = EmailCodeService.MaskEmail(user.Email);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await FindPendingUserAsync();

            if (user == null)
            {
                return RedirectToPage("./Login");
            }

            MaskedEmail = EmailCodeService.MaskEmail(user.Email);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                return RedirectToPage("./Lockout");
            }

            var valid = await _emailCodes.VerifyConfirmationCodeAsync(user, Input.Code);

            if (!valid)
            {
                await _userManager.AccessFailedAsync(user);

                if (await _userManager.IsLockedOutAsync(user))
                {
                    return RedirectToPage("./Lockout");
                }

                ModelState.AddModelError(
                    "Input.Code",
                    "That code is not right or it has expired. Check your email or ask for a new code.");

                return Page();
            }

            user.EmailConfirmed = true;
            user.TwoFactorEnabled = true;

            var update = await _userManager.UpdateAsync(user);

            if (!update.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "We could not verify your email. Please try again.");
                return Page();
            }

            await _userManager.ResetAccessFailedCountAsync(user);

            _logger.LogInformation("A new account verified its email.");

            await _signInManager.SignInAsync(user, isPersistent: false);

            return LocalRedirect(SafeReturnUrl());
        }

        public async Task<IActionResult> OnPostResendAsync()
        {
            var user = await FindPendingUserAsync();

            if (user == null)
            {
                return RedirectToPage("./Login");
            }

            var outcome = await _emailCodes.SendVerificationCodeAsync(user);

            StatusMessage = outcome.Result switch
            {
                CodeSendResult.Sent => "We sent a new code to your email.",
                CodeSendResult.TooSoon => $"A code was just sent. You can ask for another one in {outcome.WaitSeconds} seconds.",
                CodeSendResult.NotConfigured => "The email service is not set up yet. Please contact the administrator.",
                _ => outcome.ErrorMessage ?? "We could not email the code. Please try again in a moment."
            };

            return RedirectToPage(new { Email, ReturnUrl });
        }

        private async Task<ApplicationUser> FindPendingUserAsync()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                return null;
            }

            var user = await _userManager.FindByEmailAsync(Email.Trim());

            return user != null && !user.EmailConfirmed ? user : null;
        }

        private string SafeReturnUrl()
        {
            if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) && ReturnUrl != "/")
            {
                return ReturnUrl;
            }

            return Url.Action("Index", "Dashboard", new { area = "" }) ?? Url.Content("~/");
        }
    }
}
