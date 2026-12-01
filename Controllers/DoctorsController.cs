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
        var freeSlots = await db.TimeSlots.AsNoTracking()
            .Where(s => s.DoctorId == id && s.StartsAt > now
                && !s.Appointments.Any(a => a.Status != AppointmentStatus.Cancelled))
            .OrderBy(s => s.StartsAt)
            .ToListAsync();

        return View(new DoctorDetailsViewModel { Doctor = doctor, FreeSlots = freeSlots });
    }
}
