namespace ClinicBook.Models;

// One visit time that a doctor offers. Times are the clinic's local time.
public class TimeSlot
{
    public int Id { get; set; }

    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    public DateTime StartsAt { get; set; }

    // A slot can have old cancelled appointments, but only one active one.
    public List<Appointment> Appointments { get; set; } = [];

    public bool IsBooked => Appointments.Any(a => a.Status != AppointmentStatus.Cancelled);
}
