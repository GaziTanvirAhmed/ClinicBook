using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

public class ManageSlotsViewModel
{
    public required Doctor Doctor { get; init; }
    public required List<TimeSlot> Slots { get; init; }
    public NewSlot NewSlot { get; init; } = new();
    public ScheduleForm Schedule { get; init; } = new();
    public List<OffDay> OffDays { get; init; } = [];

    public bool IsOff(DateTime time) => OffDays.Any(o => time >= o.FromDate && time < o.ToDate.AddDays(1));
}

public class NewSlot
{
    [Display(Name = "Date and time"), Required]
    public DateTime? StartsAt { get; set; }
}

// "Every Saturday and Monday, 5 PM to 9 PM, 20 minutes each, for 4 weeks."
public class ScheduleForm : IValidatableObject
{
    public const int MaxNewTimes = 400;
    public static readonly int[] AllowedMinutes = [10, 15, 20, 30, 45, 60];

    public List<DayOfWeek> Days { get; set; } = [];

    [Display(Name = "Start from"), Required]
    public DateTime? FromDate { get; set; } = DateTime.Today;

    [Display(Name = "For how many weeks"), Range(1, 8)]
    public int Weeks { get; set; } = 4;

    [Display(Name = "First visit"), Required]
    public TimeOnly? StartTime { get; set; } = new TimeOnly(17, 0);

    [Display(Name = "Last visit ends"), Required]
    public TimeOnly? EndTime { get; set; } = new TimeOnly(21, 0);

    [Display(Name = "Minutes per visit")]
    public int Minutes { get; set; } = 20;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Days.Count == 0)
        {
            yield return new ValidationResult("Choose at least one day.", [nameof(Days)]);
        }
        if (!AllowedMinutes.Contains(Minutes))
        {
            yield return new ValidationResult("Choose one of the listed lengths.", [nameof(Minutes)]);
        }
        if (StartTime is { } start && EndTime is { } end && end <= start)
        {
            yield return new ValidationResult("The end time must be after the first visit time.", [nameof(EndTime)]);
        }
        if (FromDate is { } from && from.Date < DateTime.Today)
        {
            yield return new ValidationResult("Choose today or a later date.", [nameof(FromDate)]);
        }
    }

    // Every start time this schedule describes. Times that already passed are left out.
    public List<DateTime> BuildTimes(DateTime now)
    {
        var times = new List<DateTime>();
        if (FromDate is not { } from || StartTime is not { } start || EndTime is not { } end) return times;

        var step = TimeSpan.FromMinutes(Minutes);
        for (var offset = 0; offset < Weeks * 7; offset++)
        {
            var date = from.Date.AddDays(offset);
            if (!Days.Contains(date.DayOfWeek)) continue;

            // TimeSpan, not TimeOnly: TimeOnly would wrap around at midnight.
            for (var at = start.ToTimeSpan(); at + step <= end.ToTimeSpan(); at += step)
            {
                var startsAt = date + at;
                if (startsAt > now) times.Add(startsAt);
            }
        }
        return times;
    }
}
