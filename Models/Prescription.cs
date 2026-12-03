using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

// What the doctor wrote after a visit: findings, medicines and advice.
// One appointment has at most one prescription. It belongs to the appointment, so it is
// seen only by that patient, that doctor and the clinic admin.
public class Prescription
{
    public const int MaxMedicines = 15;

    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    [StringLength(1000)] public string? Complaint { get; set; }
    [StringLength(1000)] public string? Diagnosis { get; set; }
    [StringLength(1000)] public string? Advice { get; set; }

    // A whole day, time part is midnight. Empty when no follow-up is needed.
    public DateTime? FollowUpDate { get; set; }

    public DateTime WrittenAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<PrescriptionItem> Items { get; set; } = [];
}

// One line of the medicine list.
public class PrescriptionItem
{
    public int Id { get; set; }

    public int PrescriptionId { get; set; }
    public Prescription? Prescription { get; set; }

    // The order the doctor wrote them in.
    public int Position { get; set; }

    [StringLength(100)] public string Medicine { get; set; } = "";
    [StringLength(50)] public string? Dose { get; set; }
    [StringLength(50)] public string? Frequency { get; set; }
    [StringLength(50)] public string? Duration { get; set; }
    [StringLength(200)] public string? Instructions { get; set; }
}

// What the prescription form sends.
public class PrescriptionForm
{
    [Display(Name = "Complaints"), StringLength(1000)]
    public string? Complaint { get; set; }

    [Display(Name = "Diagnosis"), StringLength(1000)]
    public string? Diagnosis { get; set; }

    [Display(Name = "Advice"), StringLength(1000)]
    public string? Advice { get; set; }

    [Display(Name = "Follow-up date")]
    public DateTime? FollowUpDate { get; set; }

    public List<PrescriptionItemForm> Items { get; set; } = [];
}

public class PrescriptionItemForm
{
    [Display(Name = "Medicine name"), StringLength(100)]
    public string? Medicine { get; set; }

    [Display(Name = "Dose"), StringLength(50)]
    public string? Dose { get; set; }

    [Display(Name = "How often"), StringLength(50)]
    public string? Frequency { get; set; }

    [Display(Name = "For how long"), StringLength(50)]
    public string? Duration { get; set; }

    [Display(Name = "Instructions"), StringLength(200)]
    public string? Instructions { get; set; }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Medicine) && string.IsNullOrWhiteSpace(Dose)
        && string.IsNullOrWhiteSpace(Frequency) && string.IsNullOrWhiteSpace(Duration) && string.IsNullOrWhiteSpace(Instructions);
}

public class PrescriptionEditViewModel
{
    public required Appointment Appointment { get; init; }
    public required PrescriptionForm Form { get; init; }
    public bool Exists { get; init; }
}

public class PrescriptionViewModel
{
    public required Appointment Appointment { get; init; }
    public required Prescription Prescription { get; init; }
    public required Doctor Doctor { get; init; }
    public PatientProfile? Profile { get; init; }
    // The page opened by the doctor or admin gets the screen layout with a way back.
    public bool Staff { get; init; }
}
