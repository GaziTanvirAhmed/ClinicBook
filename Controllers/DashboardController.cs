using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Controllers;

// The admin's start page: what needs attention today and how busy the coming week is.
[Authorize(Roles = AdminSetup.Role)]
public class DashboardController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var weekEnd = today.AddDays(7);

        var activeTimes = db.Appointments.AsNoTracking()
            .Where(a => a.Status != AppointmentStatus.Cancelled);

        var todays = await activeTimes
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .Where(a => a.TimeSlot!.StartsAt >= today && a.TimeSlot.StartsAt < tomorrow)
            .OrderBy(a => a.TimeSlot!.StartsAt).ThenBy(a => a.Id)
            .ToListAsync();

        var nextWeekTimes = await activeTimes
            .Where(a => a.TimeSlot!.StartsAt >= today && a.TimeSlot.StartsAt < weekEnd)
            .Select(a => a.TimeSlot!.StartsAt)
            .ToListAsync();

        // One row for each of the next 7 days, also the days with no appointments.
        var days = Enumerable.Range(0, 7)
            .Select(i => today.AddDays(i))
            .Select(day => new DayCount(day, nextWeekTimes.Count(t => t.Date == day)))
            .ToList();

        var busy = await activeTimes
            .Where(a => a.TimeSlot!.StartsAt >= today.AddDays(-30) && a.TimeSlot.StartsAt < today.AddDays(30))
            .GroupBy(a => new { a.TimeSlot!.DoctorId, a.TimeSlot.Doctor!.Name })
            .Select(g => new { g.Key.Name, Count = g.Count() })
            .OrderByDescending(d => d.Count).ThenBy(d => d.Name)
            .Take(5)
            .ToListAsync();

        return View(new DashboardViewModel
        {
            Today = todays,
            PendingCount = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending && a.TimeSlot!.StartsAt > now),
            FreeTimesNextWeek = await db.TimeSlots.CountAsync(s => s.StartsAt > now && s.StartsAt < weekEnd
                && !s.Appointments.Any(a => a.Status != AppointmentStatus.Cancelled)),
            NextWeekCount = nextWeekTimes.Count,
            NextDays = days,
            BusyDoctors = busy.Select(d => new DoctorCount(d.Name, d.Count)).ToList(),
        });
    }
}
