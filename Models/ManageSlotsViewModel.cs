using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

public class ManageSlotsViewModel
{
    public required Doctor Doctor { get; init; }
    public required List<TimeSlot> Slots { get; init; }
    public NewSlot NewSlot { get; init; } = new();
}

public class NewSlot
{
    [Display(Name = "Date and time"), Required]
    public DateTime? StartsAt { get; set; }
}
