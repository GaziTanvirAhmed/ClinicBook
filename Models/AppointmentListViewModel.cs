using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

// The search boxes above the admin's appointment list. They are read from the address (?search=...),
// so a filtered list can be bookmarked, and the same filter is used for the CSV download.
public class AppointmentFilter
{
    // Part of a patient name, mobile number, doctor name or account email.
    [StringLength(100)]
    public string? Search { get; set; }

    public AppointmentStatus? Status { get; set; }
    public int? DoctorId { get; set; }

    // Empty means "from today", so the list starts with what is coming up.
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public int Page { get; set; } = 1;
}

public class AppointmentListViewModel
{
    public required AppointmentFilter Filter { get; init; }
    public required List<Appointment> Items { get; init; }
    public required List<(int Id, string Name)> Doctors { get; init; }
    public int Total { get; init; }
    public int Page { get; init; }
    public int Pages { get; init; }
    public int PageSize { get; init; }
}
