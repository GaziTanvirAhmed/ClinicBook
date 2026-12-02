using System.Text.Encodings.Web;
using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClinicBook.Services;

public enum AppointmentEmail
{
    Requested,
    Confirmed,
    CancelledByPatient,
    CancelledByClinic,
    Reminder,
}

// Writes and sends the emails about one appointment.
// A broken mail server must never break a booking, so errors are logged, not thrown.
public class AppointmentMailer(
    ApplicationDbContext db,
    SmtpEmailSender sender,
    IOptions<EmailOptions> options,
    ILogger<AppointmentMailer> logger)
{
    public async Task<bool> SendAsync(int appointmentId, AppointmentEmail kind)
    {
        try
        {
            var appointment = await db.Appointments.AsNoTracking()
                .Include(a => a.User)
                .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            var to = appointment?.User?.Email;
            if (appointment?.TimeSlot?.Doctor is null || string.IsNullOrWhiteSpace(to))
            {
                return false;
            }

            var (subject, heading, intro) = Words(kind);
            await sender.SendAsync(to, subject, Layout(heading, intro, appointment));
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not send the {Kind} email for appointment {Id}.", kind, appointmentId);
            return false;
        }
    }

    private static (string Subject, string Heading, string Intro) Words(AppointmentEmail kind) => kind switch
    {
        AppointmentEmail.Requested => ("We received your appointment request", "Request received",
            "Thank you. The clinic will confirm your appointment soon. You will get another email when it is confirmed."),
        AppointmentEmail.Confirmed => ("Your appointment is confirmed", "Appointment confirmed",
            "Good news: the clinic confirmed your appointment. Please arrive a few minutes early."),
        AppointmentEmail.CancelledByPatient => ("Your appointment was cancelled", "Appointment cancelled",
            "As you asked, this appointment was cancelled. You can book another time on our website."),
        AppointmentEmail.CancelledByClinic => ("Your appointment was cancelled by the clinic", "Appointment cancelled",
            "Sorry, the clinic had to cancel this appointment. Please book another time on our website."),
        _ => ("Reminder: your appointment is coming up", "Appointment reminder",
            "This is a reminder about your upcoming appointment."),
    };

    // Every value that a person typed is encoded, so it cannot add HTML to the email.
    private string Layout(string heading, string intro, Appointment a)
    {
        string encode(string text) => HtmlEncoder.Default.Encode(text);
        var clinic = encode(options.Value.FromName);
        var doctor = a.TimeSlot!.Doctor!;

        return $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:auto;color:#14304a">
              <h2 style="color:#0d6efd;margin-bottom:4px">{clinic}</h2>
              <h3 style="margin-top:0">{encode(heading)}</h3>
              <p>{encode(intro)}</p>
              <table style="border-collapse:collapse;width:100%;background:#f3f7fb;border-radius:8px">
                <tr><td style="padding:8px 12px;color:#5b6f82">Doctor</td><td style="padding:8px 12px"><b>{encode(doctor.Name)}</b> ({encode(doctor.Specialty)})</td></tr>
                <tr><td style="padding:8px 12px;color:#5b6f82">When</td><td style="padding:8px 12px"><b>{encode(a.TimeSlot.StartsAt.ForDisplay())}</b></td></tr>
                <tr><td style="padding:8px 12px;color:#5b6f82">Patient</td><td style="padding:8px 12px">{encode(a.PatientName)}</td></tr>
                <tr><td style="padding:8px 12px;color:#5b6f82">Fee</td><td style="padding:8px 12px">Tk {doctor.Fee}</td></tr>
              </table>
              <p style="color:#5b6f82;font-size:13px">This is an automatic message from {clinic}.</p>
            </div>
            """;
    }
}
