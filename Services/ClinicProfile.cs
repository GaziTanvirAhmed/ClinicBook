using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Services;

// Gives pages and emails the clinic's details. It reads the database once per request.
public class ClinicProfile(ApplicationDbContext db)
{
    private ClinicInfo? loaded;

    public async Task<ClinicInfo> GetAsync() => loaded ??= await LoadAsync();

    private async Task<ClinicInfo> LoadAsync()
    {
        var info = await db.ClinicSettings.AsNoTracking()
            .Where(s => s.Id == 1)
            .Select(s => new ClinicInfo(s.Name, s.Tagline, s.Phone, s.ContactEmail, s.Address, s.OpeningHours,
                s.BrandColor, s.LogoData != null, s.LogoVersion))
            .FirstOrDefaultAsync();

        return info is null ? ClinicInfo.Default : info with { BrandColor = BrandTheme.Normalize(info.BrandColor) };
    }
}
