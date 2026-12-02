using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicBook.Data;
using ClinicBook.Models;

namespace ClinicBook.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var specialties = await db.Doctors.AsNoTracking()
            .Select(d => d.Specialty).Distinct().OrderBy(s => s).ToListAsync();

        var model = new HomeViewModel
        {
            DoctorCount = await db.Doctors.CountAsync(),
            Specialties = specialties,
            SpecialtyCount = specialties.Count,
            FreeTimeCount = await db.TimeSlots.CountAsync(s => s.StartsAt > now
                && !s.Appointments.Any(a => a.Status != AppointmentStatus.Cancelled)),
            FeaturedDoctors = await db.Doctors.AsNoTracking().OrderBy(d => d.Id).Take(3).ToListAsync()
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
