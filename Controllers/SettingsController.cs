using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Controllers;

// The admin's page for the clinic's name, contact details, logo and colour.
[Authorize(Roles = AdminSetup.Role)]
[AutoValidateAntiforgeryToken]
public class SettingsController(ApplicationDbContext db, IStringLocalizer<SharedResource> t) : Controller
{
    private const int MaxLogoBytes = 512 * 1024;

    public async Task<IActionResult> Index()
    {
        var settings = await LoadAsync();
        return View(ToForm(settings));
    }

    [HttpPost]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<IActionResult> Index(ClinicSettingsForm form)
    {
        var settings = await LoadAsync();

        byte[]? logo = null;
        string? logoType = null;
        if (form.Logo is { Length: > 0 } file)
        {
            if (file.Length > MaxLogoBytes)
            {
                ModelState.AddModelError(nameof(form.Logo), t["The logo must be smaller than 512 KB."].Value);
            }
            else
            {
                using var memory = new MemoryStream();
                await file.CopyToAsync(memory);
                logo = memory.ToArray();
                logoType = DetectImageType(logo);
                if (logoType is null)
                {
                    ModelState.AddModelError(nameof(form.Logo), t["The logo must be a PNG, JPG or WebP picture."].Value);
                }
            }
        }

        if (!ModelState.IsValid)
        {
            form.HasLogo = settings.LogoData is not null;
            form.LogoVersion = settings.LogoVersion;
            return View(form);
        }

        settings.Name = form.Name.Trim();
        settings.Tagline = form.Tagline?.Trim() ?? "";
        settings.Phone = form.Phone?.Trim() ?? "";
        settings.ContactEmail = form.ContactEmail?.Trim() ?? "";
        settings.Address = form.Address?.Trim() ?? "";
        settings.OpeningHours = form.OpeningHours?.Trim() ?? "";
        settings.BrandColor = form.BrandColor.ToLowerInvariant();

        if (logo is not null)
        {
            settings.LogoData = logo;
            settings.LogoContentType = logoType;
            settings.LogoVersion++;
        }
        else if (form.RemoveLogo && settings.LogoData is not null)
        {
            settings.LogoData = null;
            settings.LogoContentType = null;
            settings.LogoVersion++;
        }

        await db.SaveChangesAsync();
        TempData["Message"] = t["Settings saved."].Value;
        return RedirectToAction(nameof(Index));
    }

    private async Task<ClinicSettings> LoadAsync()
    {
        var settings = await db.ClinicSettings.FirstOrDefaultAsync(s => s.Id == 1);
        if (settings is null)
        {
            settings = new ClinicSettings();
            db.ClinicSettings.Add(settings);
        }
        return settings;
    }

    private static ClinicSettingsForm ToForm(ClinicSettings s) => new()
    {
        Name = s.Name,
        Tagline = s.Tagline,
        Phone = s.Phone,
        ContactEmail = s.ContactEmail,
        Address = s.Address,
        OpeningHours = s.OpeningHours,
        BrandColor = s.BrandColor,
        HasLogo = s.LogoData is not null,
        LogoVersion = s.LogoVersion,
    };

    // Looks at the first bytes of the file, not at its name, because a name can lie.
    // SVG is not allowed: an SVG file can contain scripts.
    private static string? DetectImageType(byte[] data)
    {
        if (data.Length > 12)
        {
            if (data.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "image/png";
            if (data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return "image/jpeg";
            if (data.AsSpan(0, 4).SequenceEqual("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return "image/webp";
        }
        return null;
    }
}
