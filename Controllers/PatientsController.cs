using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Controllers;

// The admin's view of patients: who they are and their appointment history.
// A "patient" here is an account that has made at least one appointment.
[Authorize(Roles = AdminSetup.Role)]
public class PatientsController(ApplicationDbContext db) : Controller
{
    private const int PageSize = 25;

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var now = DateTime.Now;

        // A clinic has a few thousand appointments at most, so counting in memory is fine and simple.
        var rows = await db.Appointments.AsNoTracking()
            .Where(a => a.UserId != null)
            .Select(a => new { UserId = a.UserId!, a.Status, a.TimeSlot!.StartsAt, a.PatientName })
            .ToListAsync();

        var stats = rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => new
        {
            Total = g.Count(),
            Upcoming = g.Count(r => r.Status != AppointmentStatus.Cancelled && r.StartsAt > now),
            Visited = g.Count(r => r.Status == AppointmentStatus.Confirmed && r.StartsAt <= now),
            Cancelled = g.Count(r => r.Status == AppointmentStatus.Cancelled),
            Last = g.Max(r => r.StartsAt),
            Names = g.Select(r => r.PatientName).Distinct().Order().ToList(),
        });

        var emails = await db.Users.AsNoTracking()
            .Where(u => stats.Keys.Contains(u.Id))
            .Select(u => new { u.Id, u.Email })
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? "");

        // The name and mobile number the patient gave in their profile count for searching too.
        var profiles = await db.PatientProfiles.AsNoTracking()
            .Where(p => stats.Keys.Contains(p.UserId))
            .Select(p => new { p.UserId, p.FullName, p.Phone })
            .ToDictionaryAsync(p => p.UserId);

        var people = stats
            .Where(s => emails.ContainsKey(s.Key))
            .Select(s => new PatientRow(s.Key, emails[s.Key], s.Value.Total, s.Value.Upcoming, s.Value.Visited,
                s.Value.Cancelled, s.Value.Last,
                profiles.TryGetValue(s.Key, out var pr)
                    ? s.Value.Names.Append(pr.FullName).Append(pr.Phone).Distinct().Order().ToList()
                    : s.Value.Names));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            people = people.Where(p => p.Email.Contains(term, StringComparison.OrdinalIgnoreCase)
                || p.Names.Any(n => n.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        var all = people.OrderByDescending(p => p.LastActivity).ThenBy(p => p.Email).ToList();
        var pages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)PageSize));
        page = Math.Clamp(page, 1, pages);

        return View(new PatientListViewModel
        {
            Search = search,
            Items = all.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
            Total = all.Count,
            Page = page,
            Pages = pages,
        });
    }

    public async Task<IActionResult> Details(string id)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var now = DateTime.Now;
        var appointments = await db.Appointments.AsNoTracking()
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .Include(a => a.Prescription)
            .Where(a => a.UserId == id)
            .OrderByDescending(a => a.TimeSlot!.StartsAt)
            .ToListAsync();
        var profile = await db.PatientProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == id);
        if (appointments.Count == 0 && profile is null) return NotFound();

        return View(new PatientDetailsViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? "",
            Appointments = appointments,
            Names = appointments.Select(a => a.PatientName).Distinct().Order().ToList(),
            Profile = profile,
            Upcoming = appointments.Count(a => a.Status != AppointmentStatus.Cancelled && a.TimeSlot!.StartsAt > now),
            Visited = appointments.Count(a => a.Status == AppointmentStatus.Confirmed && a.TimeSlot!.StartsAt <= now),
            Cancelled = appointments.Count(a => a.Status == AppointmentStatus.Cancelled),
        });
    }
}
