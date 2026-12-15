#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using ISKOTrack.Data;
using ISKOTrack.Models;
using ISKOTrack.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ISKOTrack.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly EmailCodeService _emailCodes;

        public RegisterModel(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            EmailCodeService emailCodes)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailCodes = emailCodes;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        public class InputModel : IValidatableObject
        {
            [Required(ErrorMessage = "Enter your first name.")]
            [StringLength(100, ErrorMessage = "First name must be 100 characters or fewer.")]
            [RegularExpression(FormRules.NamePattern, ErrorMessage = FormRules.NameMessage)]
            [Display(Name = "First Name")]
            public string FirstName { get; set; }

            [StringLength(100, ErrorMessage = "Middle name must be 100 characters or fewer.")]
            [RegularExpression(FormRules.NamePattern, ErrorMessage = FormRules.NameMessage)]
            [Display(Name = "Middle Name")]
            public string MiddleName { get; set; }

            [Required(ErrorMessage = "Enter your last name.")]
            [StringLength(100, ErrorMessage = "Last name must be 100 characters or fewer.")]
            [RegularExpression(FormRules.NamePattern, ErrorMessage = FormRules.NameMessage)]
            [Display(Name = "Last Name")]
            public string LastName { get; set; }

            [Required(ErrorMessage = "Enter your PUP student number.")]
            [StringLength(20)]
            [RegularExpression(
                @"^\d{4}-\d{5}-[A-Za-z]{2}-\d$",
                ErrorMessage = "Use format 2025-04611-MN-0.")]
            [Display(Name = "PUP Student Number")]
            public string StudentNumber { get; set; }

            [Required(ErrorMessage = "Enter your email address.")]
            [StringLength(256, ErrorMessage = "Email must be 256 characters or fewer.")]
            [EmailAddress(ErrorMessage = FormRules.EmailMessage)]
            [RegularExpression(FormRules.EmailPattern, ErrorMessage = FormRules.EmailMessage)]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Create a password.")]
            [StringLength(
                100,
                MinimumLength = FormRules.PasswordMin,
                ErrorMessage = FormRules.PasswordLengthMessage)]
            [RegularExpression(
                FormRules.PasswordPattern,
                ErrorMessage = FormRules.PasswordPatternMessage)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            [Required(ErrorMessage = "Re-type your password.")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare(
                nameof(Password),
                ErrorMessage = "The two passwords do not match.")]
            public string ConfirmPassword { get; set; }

            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                var parts = new[] { FirstName, MiddleName, LastName }
                    .Where(part => !string.IsNullOrWhiteSpace(part))
                    .Select(part => part.Trim());

                if (string.Join(" ", parts).Length > FormRules.FullNameMax)
                {
                    yield return new ValidationResult(
                        "Full name must be 100 characters or fewer in total.",
                        new[] { nameof(LastName) });
                }
            }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;

            ExternalLogins = (await _signInManager
                .GetExternalAuthenticationSchemesAsync())
                .ToList();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ReturnUrl = returnUrl;

            ExternalLogins = (await _signInManager
                .GetExternalAuthenticationSchemesAsync())
                .ToList();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (!await _roleManager.RoleExistsAsync("Student"))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Student role is missing. Please contact the administrator.");

                return Page();
            }

            var studentNumber = Input.StudentNumber.Trim().ToUpperInvariant();

            if (await _userManager.FindByNameAsync(studentNumber) != null
                || await _context.StudentProfiles.AnyAsync(
                    profile => profile.StudentNumber == studentNumber))
            {
                ModelState.AddModelError(
                    "Input.StudentNumber",
                    "This student number is already registered.");
            }

            if (await _userManager.FindByEmailAsync(Input.Email) != null)
            {
                ModelState.AddModelError(
                    "Input.Email",
                    "An account with this email already exists.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var firstName = Input.FirstName.Trim();
            var middleName = string.IsNullOrWhiteSpace(Input.MiddleName)
                ? null
                : Input.MiddleName.Trim();
            var lastName = Input.LastName.Trim();

            var user = new ApplicationUser
            {
                FirstName = firstName,
                MiddleName = middleName,
                LastName = lastName
            };

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await _userStore.SetUserNameAsync(
                user,
                studentNumber,
                CancellationToken.None);

            await _emailStore.SetEmailAsync(
                user,
                Input.Email,
                CancellationToken.None);

            var createResult =
                await _userManager.CreateAsync(user, Input.Password);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return Page();
            }

            var roleResult =
                await _userManager.AddToRoleAsync(user, "Student");

            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return Page();
            }

            await transaction.CommitAsync();

            _logger.LogInformation(
                "A new student account was created.");

            var outcome = await _emailCodes.SendVerificationCodeAsync(user);

            if (outcome.Result == CodeSendResult.NotConfigured)
            {
                TempData["StatusMessage"] = "The email service is not set up yet, so the code could not be sent. Please contact the administrator.";
            }
            else if (outcome.Result == CodeSendResult.Failed)
            {
                TempData["StatusMessage"] = "We could not email your code. Choose \"send a new code\" below to try again.";
            }

            return RedirectToPage(
                "VerifyEmail",
                new
                {
                    email = Input.Email,
                    returnUrl
                });
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException(
                    "The default UI requires a user store with email support.");
            }

            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}