using System.Net;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ISKOTrack.Services;

public enum CodeSendResult
{
    Sent,
    TooSoon,
    NotConfigured,
    Failed
}

public readonly record struct CodeSendOutcome(CodeSendResult Result, int WaitSeconds = 0, string? ErrorMessage = null);

public class EmailCodeService
{
    public const string ConfirmPurpose = "ISKOTrack:ConfirmEmail";

    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(60);

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly IMemoryCache _cache;
    private readonly EmailSettings _settings;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<EmailCodeService> _logger;

    public EmailCodeService(
        UserManager<ApplicationUser> userManager,
        IEmailSender emailSender,
        IMemoryCache cache,
        IOptions<EmailSettings> settings,
        IHostEnvironment environment,
        ILogger<EmailCodeService> logger)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _cache = cache;
        _settings = settings.Value;
        _environment = environment;
        _logger = logger;
    }

    public Task<CodeSendOutcome> SendSignInCodeAsync(ApplicationUser user)
    {
        return SendAsync(
            user,
            "signin",
            () => _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider),
            "Your ISKOTrack sign-in code",
            "Sign-in code",
            "Use this code to finish logging in to ISKOTrack.");
    }

    public Task<CodeSendOutcome> SendVerificationCodeAsync(ApplicationUser user)
    {
        return SendAsync(
            user,
            "verify",
            () => _userManager.GenerateUserTokenAsync(user, TokenOptions.DefaultEmailProvider, ConfirmPurpose),
            "Verify your ISKOTrack email",
            "Verify your email",
            "Use this code to verify your email and finish creating your ISKOTrack account.");
    }

    public Task<bool> VerifyConfirmationCodeAsync(ApplicationUser user, string code)
    {
        return _userManager.VerifyUserTokenAsync(
            user,
            TokenOptions.DefaultEmailProvider,
            ConfirmPurpose,
            NormalizeCode(code));
    }

    public static string NormalizeCode(string? code)
    {
        return new string((code ?? "").Where(char.IsDigit).ToArray());
    }

    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return "your email";
        }

        var at = email.IndexOf('@');

        if (at < 2)
        {
            return email;
        }

        return email[0] + new string('*', Math.Min(at - 2, 6)) + email[at - 1] + email[at..];
    }

    private async Task<CodeSendOutcome> SendAsync(
        ApplicationUser user,
        string kind,
        Func<Task<string>> makeCode,
        string subject,
        string heading,
        string intro)
    {
        var key = $"emailcode:{kind}:{user.Id}";

        if (_cache.TryGetValue(key, out DateTime sentAt))
        {
            var wait = (int)Math.Ceiling((Cooldown - (DateTime.UtcNow - sentAt)).TotalSeconds);

            if (wait > 0)
            {
                return new CodeSendOutcome(CodeSendResult.TooSoon, wait);
            }
        }

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            return new CodeSendOutcome(CodeSendResult.Failed, ErrorMessage: "User email is empty.");
        }

        var code = await makeCode();

        if (!_settings.IsConfigured)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogWarning(
                    "Email is not set up. {Heading} code for {Email} (server log only): {Code}",
                    heading,
                    user.Email,
                    code);
            }
            else
            {
                _logger.LogError("Email is not set up, so a code could not be sent to {Email}.", user.Email);
            }

            return new CodeSendOutcome(CodeSendResult.NotConfigured);
        }

        try
        {
            await _emailSender.SendEmailAsync(
                user.Email,
                subject,
                BuildBody(user, heading, intro, code));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send the {Kind} code to {Email}.", kind, user.Email);
            return new CodeSendOutcome(CodeSendResult.Failed, ErrorMessage: ex.Message);
        }

        _cache.Set(key, DateTime.UtcNow, Cooldown);

        return new CodeSendOutcome(CodeSendResult.Sent);
    }

    private static string BuildBody(ApplicationUser user, string heading, string intro, string code)
    {
        var name = WebUtility.HtmlEncode(user.DisplayName());

        return $@"<div style=""font-family:Segoe UI,Arial,sans-serif;background:#f4efe9;padding:24px;"">
  <div style=""max-width:480px;margin:0 auto;background:#ffffff;border-radius:14px;overflow:hidden;border:1px solid #e6d3bc;"">
    <div style=""background:#6b0f1a;color:#f6d9b0;padding:18px 24px;font-size:22px;font-weight:700;letter-spacing:0.02em;"">ISKOTrack</div>
    <div style=""padding:24px;color:#2b2020;"">
      <h2 style=""margin:0 0 12px;font-size:20px;"">{heading}</h2>
      <p style=""margin:0 0 8px;"">Hi {name},</p>
      <p style=""margin:0 0 20px;"">{intro}</p>
      <div style=""text-align:center;margin:0 0 20px;"">
        <span style=""display:inline-block;background:#fbf3ea;border:2px dashed #b8860b;border-radius:12px;padding:14px 28px;font-size:34px;font-weight:700;letter-spacing:10px;color:#6b0f1a;"">{code}</span>
      </div>
      <p style=""margin:0 0 8px;font-size:14px;"">This code expires in a few minutes. Do not share it with anyone.</p>
      <p style=""margin:0;font-size:14px;color:#6a5a5a;"">If you did not try to log in or register, you can ignore this email.</p>
    </div>
    <div style=""background:#fbf3ea;padding:12px 24px;font-size:12px;color:#6a5a5a;"">Polytechnic University of the Philippines · Scholarship Portal</div>
  </div>
</div>"; 
    }
}