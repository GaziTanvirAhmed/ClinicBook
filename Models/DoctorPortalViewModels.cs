namespace ClinicBook.Models;

public class DoctorHomeViewModel
{
    public required Doctor Doctor { get; init; }
    public required List<Appointment> Today { get; init; }
    public int PendingCount { get; init; }
    public int NextWeekCount { get; init; }
    public int FreeTimesNextWeek { get; init; }
    public OffDay? NextOffDay { get; init; }
}

public class DoctorAppointmentsViewModel
{
    public required Doctor Doctor { get; init; }
    public required List<Appointment> Items { get; init; }
    public bool Past { get; init; }
    public int Page { get; init; }
    public int Pages { get; init; }
    public int Total { get; init; }
}

public class DoctorPatientViewModel
{
    public required Doctor Doctor { get; init; }
    public required Appointment Appointment { get; init; }
    public PatientProfile? Profile { get; init; }
    public required List<Appointment> History { get; init; }
}
