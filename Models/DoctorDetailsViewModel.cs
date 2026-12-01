namespace ClinicBook.Models;

public class DoctorDetailsViewModel
{
    public required Doctor Doctor { get; init; }
    public required List<TimeSlot> FreeSlots { get; init; }
}
