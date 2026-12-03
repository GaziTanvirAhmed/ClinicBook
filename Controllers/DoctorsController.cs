using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Controllers;

public class DoctorsController(ApplicationDbContext db) : Controller
{
    // GET /Doctors?search=karim&specialty=Medicine
    public async Task<IActionResult> Index(string? search, string? specialty)
    {
        var query = db.Doctors.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(d => EF.Functions.Like(d.Name, pattern));
        }

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            query = query.Where(d => d.Specialty == specialty);
        }

        var model = new DoctorListViewModel
        {
            Doctors = await query.OrderBy(d => d.Name).ToListAsync(),
            Specialties = await db.Doctors.Select(d => d.Specialty).Distinct().OrderBy(s => s).ToListAsync(),
            Search = search,
            Specialty = specialty,
        };

        return View(model);
    }

    // GET /Doctors/Details/3
    public async Task<IActionResult> Details(int id)
    {
        var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (doctor is null) return NotFound();

        // Free = in the future and without an appointment that is still active.
        var now = DateTime.Now;
        var freeSlots = await db.FreeSlots(now).AsNoTracking()
            .Where(s => s.DoctorId == id)
            .OrderBy(s => s.StartsAt)
            .ToListAsync();

        // Days off that are still to come, so patients know why there are no times.
        var today = DateTime.Today;
        var offDays = await db.OffDays.AsNoTracking()
            .Where(o => o.DoctorId == id && o.ToDate >= today)
            .OrderBy(o => o.FromDate).Take(10).ToListAsync();

        return View(new DoctorDetailsViewModel { Doctor = doctor, FreeSlots = freeSlots, OffDays = offDays });
    }
}
