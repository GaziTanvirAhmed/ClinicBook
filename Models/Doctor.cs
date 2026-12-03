using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

// One row in the Doctors table.
// The [..] attributes are validation rules and database limits.
public class Doctor
{
    public int Id { get; set; }

    // The login of this doctor (role "Doctor"). Empty when the doctor has no login.
    // Set by the admin only; it is not in the form fields, so it cannot be posted.
    public string? UserId { get; set; }

    [Display(Name = "Name"), Required, StringLength(100)]
    public string Name { get; set; } = "";

    [Display(Name = "Specialty"), Required, StringLength(60)]
    public string Specialty { get; set; } = "";

    [Display(Name = "About"), StringLength(500)]
    public string? About { get; set; }

    [Display(Name = "Visiting hours"), Required, StringLength(100)]
    public string VisitingHours { get; set; } = "";

    // Whole taka. SQLite cannot sort decimal columns, and these fees have no paisa.
    [Display(Name = "Consultation fee (Tk)"), Range(0, 100000)]
    public int Fee { get; set; }
}
