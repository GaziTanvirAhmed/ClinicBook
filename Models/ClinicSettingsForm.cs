using System.ComponentModel.DataAnnotations;
using ClinicBook.Services;

namespace ClinicBook.Models;

// What the admin types on the Settings page. It is a separate class from ClinicSettings,
// so a posted form can never set fields such as the logo bytes directly.
public class ClinicSettingsForm : IValidatableObject
{
    [Display(Name = "Clinic name"), Required, StringLength(60)]
    public string Name { get; set; } = "";

    [Display(Name = "Tagline"), StringLength(120)]
    public string? Tagline { get; set; }

    [Display(Name = "Phone"), StringLength(30), RegularExpression(@"^[0-9+\-() ]*$", ErrorMessage = "Use only digits, spaces and + - ( )")]
    public string? Phone { get; set; }

    [Display(Name = "Contact email"), StringLength(100), EmailAddress]
    public string? ContactEmail { get; set; }

    [Display(Name = "Address"), StringLength(200)]
    public string? Address { get; set; }

    [Display(Name = "Opening hours"), StringLength(100)]
    public string? OpeningHours { get; set; }

    [Display(Name = "Brand colour"), Required]
    public string BrandColor { get; set; } = "#0d6efd";

    // A new logo. Leave empty to keep the current one.
    [Display(Name = "Logo")]
    public IFormFile? Logo { get; set; }
    public bool RemoveLogo { get; set; }

    // Only for showing the current logo on the page.
    public bool HasLogo { get; set; }
    public int LogoVersion { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!BrandTheme.IsValid(BrandColor))
        {
            yield return new ValidationResult("Choose a colour.", [nameof(BrandColor)]);
        }
        else if (!BrandTheme.ReadableWithWhiteText(BrandColor))
        {
            yield return new ValidationResult("This colour is too light: white text on buttons would be hard to read. Choose a darker one.", [nameof(BrandColor)]);
        }
    }
}
