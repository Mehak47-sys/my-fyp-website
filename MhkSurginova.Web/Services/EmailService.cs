using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using MhkSurginova.Web.Options;

namespace MhkSurginova.Web.Services;

public sealed class EmailService(IOptions<EmailOptions> options, ILogger<EmailService> logger) : IEmailService
{
    public async Task SendAsync(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var emailOptions = options.Value;
        if (!emailOptions.Enabled || string.IsNullOrWhiteSpace(emailOptions.Host) || string.IsNullOrWhiteSpace(emailOptions.FromAddress))
        {
            logger.LogInformation("Email delivery skipped because SMTP is not enabled or configured. Intended recipient: {Recipient}", toAddress);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(emailOptions.FromAddress, emailOptions.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };

        message.To.Add(toAddress);

        using var smtpClient = new SmtpClient(emailOptions.Host, emailOptions.Port)
        {
            EnableSsl = emailOptions.UseSsl,
            Credentials = string.IsNullOrWhiteSpace(emailOptions.Username)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(emailOptions.Username, emailOptions.Password)
        };

        await smtpClient.SendMailAsync(message, cancellationToken);
    }
}
