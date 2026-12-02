namespace ClinicBook.Services;

// Settings for sending email. They come from the "Email" section of the configuration
// (appsettings.json or user secrets), never from the source code.
public class EmailOptions
{
    // The sender the patient sees.
    public string FromAddress { get; set; } = "no-reply@clinicbook.test";
    public string FromName { get; set; } = "ClinicBook";

    // The SMTP server. If Host is empty, emails are NOT sent: each one is saved
    // as an .eml file in PickupFolder, so you can open it and see what would be sent.
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public bool UseSsl { get; set; } = true;
    public string PickupFolder { get; set; } = "App_Data/emails";

    // When true, a new account must click the link in the email before it can log in.
    // Turn it on only when real email sending works, or nobody can log in.
    public bool RequireConfirmedAccount { get; set; }
}
