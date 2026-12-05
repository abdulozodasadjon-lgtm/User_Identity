using System.Net;
using System.Net.Mail;
using System.Text.Encodings.Web;
using Application.Auth;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendEmailConfirmationAsync(string email, string confirmationUrl)
    {
        var section = configuration.GetSection("Email:Smtp");
        var host = section["Host"];
        var fromEmail = section["FromEmail"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(fromEmail))
        {
            throw new InvalidOperationException(
                "Email:Smtp:Host and Email:Smtp:FromEmail must be configured to send verification emails.");
        }

        var fromName = section["FromName"] ?? "User Identity";
        var port = section.GetValue<int?>("Port") ?? 587;
        var username = section["Username"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(username) != string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Configure both Email:Smtp:Username and Email:Smtp:Password, or leave both empty.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = "Confirm your email address",
            Body = $"""
                <p>Click the link below to verify your email address:</p>
                <p><a href="{HtmlEncoder.Default.Encode(confirmationUrl)}">Verify email</a></p>
                <p>If you did not create an account, you can ignore this message.</p>
                """,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(email));

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = section.GetValue("EnableSsl", true),
            Timeout = 15000
        };
        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(username, password);
        }

        await client.SendMailAsync(message, CancellationToken.None);
    }
}
