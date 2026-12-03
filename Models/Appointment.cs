using Microsoft.AspNetCore.Identity;

namespace ClinicBook.Models;

// The numbers are saved in the database, so do not change them.
public enum AppointmentStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2,
}

// One patient's booking of one time slot.
public class Appointment
{
    public int Id { get; set; }

    public int TimeSlotId { get; set; }
    public TimeSlot? TimeSlot { get; set; }

    // The logged-in account that made the booking. Empty when the clinic booked it for a
    // walk-in or phone patient who has no account.
    public string? UserId { get; set; }
    public IdentityUser? User { get; set; }

    // The patient can be someone else, for example a family member.
    public string PatientName { get; set; } = "";
    public string Phone { get; set; } = "";

    // The language the patient used when booking (en or bn). Emails are written in it.
    public string Language { get; set; } = "en";

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    // When the reminder email was sent. Empty means not sent yet.
    public DateTime? ReminderSentAt { get; set; }

    // What the doctor wrote after the visit, if anything.
    public Prescription? Prescription { get; set; }
}
