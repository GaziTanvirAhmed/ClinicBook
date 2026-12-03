using System.Text.Encodings.Web;
using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Services;

public enum AppointmentEmail
{
    Requested,
    Confirmed,
    CancelledByPatient,
    CancelledByClinic,
    RescheduledByPatient,
    RescheduledByClinic,
    Reminder,
}

// Writes and sends the emails about one appointment.
// A broken mail server must never break a booking, so errors are logged, not thrown.
// The email is in the language the patient used when booking, even when the admin
// (or the reminder timer) is the one who triggers it.
public class AppointmentMailer(
    ApplicationDbContext db,
    SmtpEmailSender sender,
    ClinicProfile clinicProfile,
    IStringLocalizer<SharedResource> t,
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

            var clinic = await clinicProfile.GetAsync();
            using (Lang.Use(appointment.Language))
            {
                var (subject, heading, intro) = Words(kind);
                await sender.SendAsync(to, subject, Layout(clinic, heading, intro, appointment));
            }
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not send the {Kind} email for appointment {Id}.", kind, appointmentId);
            return false;
        }
    }

    private (string Subject, string Heading, string Intro) Words(AppointmentEmail kind) => kind switch
    {
        AppointmentEmail.Requested => (t["We received your appointment request"], t["Request received"],
            t["Thank you. The clinic will confirm your appointment soon. You will get another email when it is confirmed."]),
        AppointmentEmail.Confirmed => (t["Your appointment is confirmed"], t["Appointment confirmed"],
            t["Good news: the clinic confirmed your appointment. Please arrive a few minutes early."]),
        AppointmentEmail.CancelledByPatient => (t["Your appointment was cancelled"], t["Appointment cancelled"],
            t["As you asked, this appointment was cancelled. You can book another time on our website."]),
        AppointmentEmail.CancelledByClinic => (t["Your appointment was cancelled by the clinic"], t["Appointment cancelled"],
            t["Sorry, the clinic had to cancel this appointment. Please book another time on our website."]),
        AppointmentEmail.RescheduledByPatient => (t["Your appointment time was changed"], t["Appointment moved"],
            t["As you asked, your appointment was moved to the time below. The clinic will confirm the new time."]),
        AppointmentEmail.RescheduledByClinic => (t["The clinic moved your appointment"], t["Appointment moved"],
            t["The clinic moved your appointment to the time below. Please contact us if this time does not suit you."]),
        _ => (t["Reminder: your appointment is coming up"], t["Appointment reminder"],
            t["This is a reminder about your upcoming appointment."]),
    };

    // Every value that a person typed is encoded, so it cannot add HTML to the email.
    private string Layout(ClinicInfo clinic, string heading, string intro, Appointment a)
    {
        string encode(string text) => HtmlEncoder.Default.Encode(text);
        var name = encode(clinic.Name);
        var color = BrandTheme.Normalize(clinic.BrandColor);
        var doctor = a.TimeSlot!.Doctor!;
        var contact = string.Join(" | ", new[] { clinic.Phone, clinic.Address, clinic.OpeningHours }.Where(x => x != "").Select(encode));
        var font = Lang.IsBangla ? "Noto Sans Bengali,Nirmala UI,Segoe UI,Arial,sans-serif" : "Segoe UI,Arial,sans-serif";

        return $"""
            <div style="font-family:{font};max-width:520px;margin:auto;color:#14304a">
              <h2 style="color:{color};margin-bottom:4px">{name}</h2>
              <h3 style="margin-top:0">{encode(heading)}</h3>
              <p>{encode(intro)}</p>
              <table style="border-collapse:collapse;width:100%;background:#f3f7fb;border-radius:8px">
                <tr><td style="padding:8px 12px;color:#5b6f82">{encode(t["Doctor"])}</td><td style="padding:8px 12px"><b>{encode(t[doctor.Name])}</b> ({encode(t[doctor.Specialty])})</td></tr>
                <tr><td style="padding:8px 12px;color:#5b6f82">{encode(t["When"])}</td><td style="padding:8px 12px"><b>{encode(a.TimeSlot.StartsAt.ForDisplay())}</b></td></tr>
                <tr><td style="padding:8px 12px;color:#5b6f82">{encode(t["Patient"])}</td><td style="padding:8px 12px">{encode(a.PatientName)}</td></tr>
                <tr><td style="padding:8px 12px;color:#5b6f82">{encode(t["Fee"])}</td><td style="padding:8px 12px">{encode(t["Tk {0}", doctor.Fee])}</td></tr>
              </table>
              <p style="color:#5b6f82;font-size:13px">{contact}</p>
              <p style="color:#5b6f82;font-size:13px">{encode(t["This is an automatic message from {0}.", clinic.Name])}</p>
            </div>
            """;
    }
}
