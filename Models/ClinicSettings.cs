using System.ComponentModel.DataAnnotations;

namespace ClinicBook.Models;

// The clinic's own details. There is only one row, and its Id is always 1.
// Changing them here re-brands the whole site, so one code base can serve any clinic.
public class ClinicSettings
{
    public const string DefaultName = "ClinicBook";

    public int Id { get; set; } = 1;

    [StringLength(60)]
    public string Name { get; set; } = DefaultName;

    [StringLength(120)]
    public string Tagline { get; set; } = "Online appointment booking";

    [StringLength(30)]
    public string Phone { get; set; } = "";

    [StringLength(100)]
    public string ContactEmail { get; set; } = "";

    [StringLength(200)]
    public string Address { get; set; } = "";

    [StringLength(100)]
    public string OpeningHours { get; set; } = "";

    // Always "#rrggbb". Checked before saving, because it is written into the page's CSS.
    [StringLength(7)]
    public string BrandColor { get; set; } = "#0d6efd";

    // The logo is kept in the database, so there is no upload folder to manage.
    public byte[]? LogoData { get; set; }
    public string? LogoContentType { get; set; }

    // Goes up each time the logo changes, so browsers fetch the new picture.
    public int LogoVersion { get; set; }
}

// The same details without the logo picture, light enough to read on every page.
public record ClinicInfo(
    string Name,
    string Tagline,
    string Phone,
    string ContactEmail,
    string Address,
    string OpeningHours,
    string BrandColor,
    bool HasLogo,
    int LogoVersion)
{
    public bool IsDefault => Name == ClinicSettings.DefaultName;
    public bool HasContactDetails => Phone != "" || ContactEmail != "" || Address != "" || OpeningHours != "";

    public static ClinicInfo Default { get; } = new(
        ClinicSettings.DefaultName, "Online appointment booking", "", "", "", "", "#0d6efd", false, 0);
}
