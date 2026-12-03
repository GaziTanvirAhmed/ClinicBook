using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ClinicBook.Models;

// The numbers are saved in the database, so do not change them.
public enum Gender
{
    Female = 0,
    Male = 1,
    Other = 2,
}

// What the clinic knows about a patient: one row per account.
// Login details stay in the Identity tables; this is the medical-office side.
public class PatientProfile
{
    // The account this profile belongs to. One account, one profile.
    public string UserId { get; set; } = "";
    public IdentityUser? User { get; set; }

    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public string? BloodGroup { get; set; }

    public string? Address { get; set; }
    public string? City { get; set; }

    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }

    public string? Allergies { get; set; }
    public string? MedicalNotes { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static readonly string[] BloodGroups = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];

    public const string MobilePattern = @"^01[3-9][0-9]{8}$";
    public const string MobileError = "Enter an 11 digit mobile number, like 01712345678.";

    // Age in whole years, or null when the date of birth is not known.
    public int? Age(DateOnly today)
    {
        if (DateOfBirth is not { } born) return null;
        var age = today.Year - born.Year;
        if (born.AddYears(age) > today) age--;
        return age;
    }

    // How much of the profile is filled in, 0 to 100.
    public int Completeness()
    {
        var parts = new[]
        {
            FullName, Phone, DateOfBirth?.ToString(), Gender?.ToString(), BloodGroup,
            Address, City, EmergencyContactName, EmergencyContactPhone,
        };
        return parts.Count(p => !string.IsNullOrWhiteSpace(p)) * 100 / parts.Length;
    }

    // "TA" for "Tanvir Ahmed"; falls back to the email's first letter.
    public static string Initials(string? name, string? email)
    {
        var words = (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length >= 2) return string.Concat(char.ToUpperInvariant(words[0][0]), char.ToUpperInvariant(words[^1][0]));
        if (words.Length == 1) return char.ToUpperInvariant(words[0][0]).ToString();
        return string.IsNullOrEmpty(email) ? "?" : char.ToUpperInvariant(email[0]).ToString();
    }
}

// What the profile form sends. It has only the fields a patient may edit.
public class PatientProfileForm
{
    [Display(Name = "Full name"), Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Display(Name = "Mobile number"), Required]
    [RegularExpression(PatientProfile.MobilePattern, ErrorMessage = PatientProfile.MobileError)]
    public string Phone { get; set; } = "";

    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Display(Name = "Gender")]
    public Gender? Gender { get; set; }

    [Display(Name = "Blood group")]
    public string? BloodGroup { get; set; }

    [Display(Name = "Address"), StringLength(200)]
    public string? Address { get; set; }

    [Display(Name = "City"), StringLength(60)]
    public string? City { get; set; }

    [Display(Name = "Contact name"), StringLength(100)]
    public string? EmergencyContactName { get; set; }

    [Display(Name = "Contact mobile")]
    [RegularExpression(PatientProfile.MobilePattern, ErrorMessage = PatientProfile.MobileError)]
    public string? EmergencyContactPhone { get; set; }

    [Display(Name = "Allergies"), StringLength(500)]
    public string? Allergies { get; set; }

    [Display(Name = "Medical notes"), StringLength(1000)]
    public string? MedicalNotes { get; set; }

    public static PatientProfileForm From(PatientProfile? p) => p is null ? new() : new()
    {
        FullName = p.FullName, Phone = p.Phone, DateOfBirth = p.DateOfBirth, Gender = p.Gender,
        BloodGroup = p.BloodGroup, Address = p.Address, City = p.City,
        EmergencyContactName = p.EmergencyContactName, EmergencyContactPhone = p.EmergencyContactPhone,
        Allergies = p.Allergies, MedicalNotes = p.MedicalNotes,
    };

    // Checks that are not a simple attribute. Returns the field and message, or nothing.
    public IEnumerable<(string Field, string Message)> ExtraErrors(DateOnly today)
    {
        if (DateOfBirth is { } born && (born > today || born < today.AddYears(-120)))
            yield return (nameof(DateOfBirth), "Enter a real date of birth.");
        if (!string.IsNullOrEmpty(BloodGroup) && !PatientProfile.BloodGroups.Contains(BloodGroup))
            yield return (nameof(BloodGroup), "Choose a blood group from the list.");
    }

    public void CopyTo(PatientProfile p)
    {
        static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        p.FullName = FullName.Trim();
        p.Phone = Phone;
        p.DateOfBirth = DateOfBirth;
        p.Gender = Gender;
        p.BloodGroup = Clean(BloodGroup);
        p.Address = Clean(Address);
        p.City = Clean(City);
        p.EmergencyContactName = Clean(EmergencyContactName);
        p.EmergencyContactPhone = Clean(EmergencyContactPhone);
        p.Allergies = Clean(Allergies);
        p.MedicalNotes = Clean(MedicalNotes);
        p.UpdatedAt = DateTime.Now;
    }
}
