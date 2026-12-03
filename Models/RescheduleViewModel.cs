namespace ClinicBook.Models;

// What the "move appointment" page shows.
public class RescheduleViewModel
{
    public required Appointment Appointment { get; init; }
    public required List<TimeSlot> Slots { get; init; }
    public int SlotId { get; set; }

    public bool CanChange => Appointment.Status != AppointmentStatus.Cancelled && Appointment.TimeSlot!.StartsAt > DateTime.Now;
}
