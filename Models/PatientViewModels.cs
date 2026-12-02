namespace ClinicBook.Models;

// One patient account in the admin's patient list.
public record PatientRow(
    string UserId,
    string Email,
    int Total,
    int Upcoming,
    int Visited,
    int Cancelled,
    DateTime? LastActivity,
    List<string> Names);

public class PatientListViewModel
{
    public string? Search { get; init; }
    public required List<PatientRow> Items { get; init; }
    public int Total { get; init; }
    public int Page { get; init; }
    public int Pages { get; init; }
}

public class PatientDetailsViewModel
{
    public required string UserId { get; init; }
    public required string Email { get; init; }
    public required List<Appointment> Appointments { get; init; }
    public required List<string> Names { get; init; }
    public PatientProfile? Profile { get; init; }
    public int Upcoming { get; init; }
    public int Visited { get; init; }
    public int Cancelled { get; init; }
}
