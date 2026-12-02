namespace ClinicBook.Models;

public record DayCount(DateTime Day, int Count);

public record DoctorCount(string Name, int Count);

// The numbers on the admin dashboard. "Active" means not cancelled.
public class DashboardViewModel
{
    public required List<Appointment> Today { get; init; }
    public int PendingCount { get; init; }
    public int FreeTimesNextWeek { get; init; }
    public int NextWeekCount { get; init; }
    public required List<DayCount> NextDays { get; init; }
    public required List<DoctorCount> BusyDoctors { get; init; }
}
