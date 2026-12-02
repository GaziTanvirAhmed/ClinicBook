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

    // The logged-in account that made the booking.
    public string UserId { get; set; } = "";
    public IdentityUser? User { get; set; }

    // The patient can be someone else, for example a family member.
    public string PatientName { get; set; } = "";
    public string Phone { get; set; } = "";

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    // When the reminder email was sent. Empty means not sent yet.
    public DateTime? ReminderSentAt { get; set; }
}
