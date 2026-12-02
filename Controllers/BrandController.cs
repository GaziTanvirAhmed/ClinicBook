using ClinicBook.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Controllers;

// Serves the clinic's logo to everyone, because the logo is on every page.
public class BrandController(ApplicationDbContext db) : Controller
{
    // GET /Brand/Logo?v=3  (the number changes when the logo changes, so the browser can keep it a long time)
    public async Task<IActionResult> Logo()
    {
        var logo = await db.ClinicSettings.AsNoTracking()
            .Where(s => s.Id == 1 && s.LogoData != null && s.LogoContentType != null)
            .Select(s => new { s.LogoData, s.LogoContentType })
            .FirstOrDefaultAsync();
        if (logo is null) return NotFound();

        Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        return File(logo.LogoData!, logo.LogoContentType!);
    }
}
