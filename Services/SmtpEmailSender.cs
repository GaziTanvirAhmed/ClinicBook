using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;

namespace ClinicBook.Services;

// Sends email for the whole app. ASP.NET Core Identity uses it too, for
// "confirm your email" and "reset your password" messages.
public class SmtpEmailSender(IOptions<EmailOptions> options, IHostEnvironment environment, ClinicProfile clinicProfile, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions settings = options.Value;

    // Used by Identity ("confirm your email", "reset your password").
    // If the mail server is down, the page should still work, so the error is only logged.
    async Task IEmailSender.SendEmailAsync(string email, string subject, string htmlMessage)
    {
        try
        {
            await SendAsync(email, subject, htmlMessage);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not send the email \"{Subject}\".", subject);
        }
    }

    // Throws when sending fails, so the caller can tell and try again later.
    public async Task SendAsync(string email, string subject, string htmlMessage)
    {
        using var client = new SmtpClient();
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            // No server set up: save the email as a file instead of sending it.
            var folder = Path.Combine(environment.ContentRootPath, settings.PickupFolder);
            Directory.CreateDirectory(folder);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = folder;
        }
        else
        {
            client.Host = settings.Host;
            client.Port = settings.Port;
            client.EnableSsl = settings.UseSsl;
            if (!string.IsNullOrEmpty(settings.User))
            {
                client.Credentials = new NetworkCredential(settings.User, settings.Password);
            }
        }

        // The sender's name is the clinic's name from the Settings page.
        var clinic = await clinicProfile.GetAsync();
        using var message = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, clinic.Name),
            Subject = subject,
            Body = htmlMessage,
            IsBodyHtml = true,
        };
        message.To.Add(email);
        await client.SendMailAsync(message);
    }
}
