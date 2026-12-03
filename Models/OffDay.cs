using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

// Days when a doctor does not see patients (holiday, conference, illness).
// FromDate and ToDate are whole days, both included. The time part is always midnight.
public class OffDay
{
    public int Id { get; set; }

    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }

    // Shown to patients on the doctor's page, for example "Eid holiday".
    [StringLength(100)]
    public string? Reason { get; set; }
}

// What the "add a day off" form sends.
public class OffDayForm : IValidatableObject
{
    public const int MaxDays = 366;

    public int DoctorId { get; set; }

    [Display(Name = "From date"), Required]
    public DateTime? From { get; set; }

    // Empty means just the one day.
    [Display(Name = "To date")]
    public DateTime? To { get; set; }

    [Display(Name = "Reason"), StringLength(100)]
    public string? Reason { get; set; }

    [Display(Name = "Cancel the appointments on these days and email the patients")]
    public bool CancelAppointments { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (From is { } from && from.Date < DateTime.Today)
        {
            yield return new ValidationResult("Choose today or a later date.", [nameof(From)]);
        }
        if (From is { } f && To is { } t)
        {
            if (t.Date < f.Date)
                yield return new ValidationResult("The last day cannot be before the first day.", [nameof(To)]);
            else if ((t.Date - f.Date).TotalDays >= MaxDays)
                yield return new ValidationResult("A day off can be at most one year long.", [nameof(To)]);
        }
    }
}

// Everything the days-off page shows.
public class OffDayPageModel
{
    public required Doctor Doctor { get; init; }
    public required List<OffDay> OffDays { get; init; }
    public required OffDayForm Form { get; init; }
}
