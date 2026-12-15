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
    public class LoginWithEmailCodeModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly EmailCodeService _emailCodes;
        private readonly ILogger<LoginWithEmailCodeModel> _logger;

        public LoginWithEmailCodeModel(
            SignInManager<ApplicationUser> signInManager,
            EmailCodeService emailCodes,
            ILogger<LoginWithEmailCodeModel> logger)
        {
            _signInManager = signInManager;
            _emailCodes = emailCodes;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool RememberMe { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }

        public string MaskedEmail { get; set; }

        [TempData]
        public string StatusMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Enter the 6-digit code from your email.")]
            [Display(Name = "Login code")]
            public string Code { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

            if (user == null)
            {
                return RedirectToPage("./Login");
            }

            MaskedEmail = EmailCodeService.MaskEmail(user.Email);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

            if (user == null)
            {
                return RedirectToPage("./Login");
            }

            MaskedEmail = EmailCodeService.MaskEmail(user.Email);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var code = EmailCodeService.NormalizeCode(Input.Code);

            var result = await _signInManager.TwoFactorSignInAsync(
                TokenOptions.DefaultEmailProvider,
                code,
                RememberMe,
                rememberClient: false);

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in with an email code.");
                return LocalRedirect(SafeReturnUrl());
            }

            if (result.IsLockedOut)
            {
                return RedirectToPage("./Lockout");
            }

            ModelState.AddModelError(
                "Input.Code",
                "That code is not right or it has expired. Check your email or ask for a new code.");

            return Page();
        }

        public async Task<IActionResult> OnPostResendAsync()
        {
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

            if (user == null)
            {
                return RedirectToPage("./Login");
            }

            var outcome = await _emailCodes.SendSignInCodeAsync(user);

            StatusMessage = outcome.Result switch
            {
                CodeSendResult.Sent => "We sent a new code to your email.",
                CodeSendResult.TooSoon => $"A code was just sent. You can ask for another one in {outcome.WaitSeconds} seconds.",
                CodeSendResult.NotConfigured => "The email service is not set up yet. Please contact the administrator.",
                _ => "We could not email the code. Please try again in a moment."
            };

            return RedirectToPage(new { ReturnUrl, RememberMe });
        }

        private string SafeReturnUrl()
        {
            if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            {
                return ReturnUrl;
            }

            return Url.Action("Index", "Dashboard", new { area = "" }) ?? Url.Content("~/");
        }
    }
}
