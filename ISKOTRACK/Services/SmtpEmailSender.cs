using System.Net;
using System.Text.RegularExpressions;
using ISKOTrack.Services;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ISKOTrack.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IOptions<EmailSettings> settings, ILogger<SmtpEmailSender> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            if (!_settings.IsConfigured)
            {
                _logger.LogWarning(
                    "Email is not set up, so \"{Subject}\" was not sent. Fill in the Email section in User Secrets.",
                    subject);
                return;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
            message.ReplyTo.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = subject;
            message.Headers.Add("X-Auto-Response-Suppress", "OOF, AutoReply");

            // Magdagdag ng malinis na security footer sa HTML
            var fullHtml = $@"
                {htmlMessage}
                <hr style=""border:none;border-top:1px solid #e5e7eb;margin:24px 0 12px;"" />
                <p style=""font-size:12px;color:#6b7280;margin:0;"">
                    This is an automated security message from {_settings.FromName}. 
                    If you did not request this email, you may safely ignore it.
                </p>";

            // Gumawa ng Plain-Text fallback mula sa HTML para bumaba ang spam score
            var plainText = BuildPlainText(htmlMessage)
                + $"\n\n---\nThis is an automated security message from {_settings.FromName}. If you did not request this email, you may safely ignore it.";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = fullHtml,
                TextBody = plainText
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_settings.UserName, _settings.Password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        private static string BuildPlainText(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;

            var withLineBreaks = Regex.Replace(html, @"<(br|p|div|h[1-6]|li|tr)[^>]*>", "\n", RegexOptions.IgnoreCase);
            var stripped = Regex.Replace(withLineBreaks, "<.*?>", string.Empty);
            var decoded = WebUtility.HtmlDecode(stripped);
            return Regex.Replace(decoded, @"\n{3,}", "\n\n").Trim();
        }
    }
}
