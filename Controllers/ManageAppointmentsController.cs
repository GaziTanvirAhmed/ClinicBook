using ClinicBook.Data;
using ClinicBook.Models;
using ClinicBook.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Controllers;

[Authorize(Roles = AdminSetup.Role)]
[AutoValidateAntiforgeryToken]
public class ManageAppointmentsController(ApplicationDbContext db, AppointmentMailer mailer) : Controller
{
    // Appointments from today onward, the nearest first.
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        return View(await db.Appointments.AsNoTracking()
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .Where(a => a.TimeSlot!.StartsAt >= today)
            .OrderBy(a => a.TimeSlot!.StartsAt).ThenBy(a => a.Id)
            .ToListAsync());
    }

    // Only a pending appointment can be confirmed. A cancelled one stays cancelled.
    [HttpPost]
    public Task<IActionResult> Confirm(int id)
        => ChangeStatus(id, AppointmentStatus.Confirmed, AppointmentStatus.Pending);

    [HttpPost]
    public Task<IActionResult> Cancel(int id)
        => ChangeStatus(id, AppointmentStatus.Cancelled, AppointmentStatus.Pending, AppointmentStatus.Confirmed);

    // Checking the old status and changing it happen in one database command,
    // so a patient cancelling at the same moment cannot be overwritten.
    private async Task<IActionResult> ChangeStatus(int id, AppointmentStatus to, params AppointmentStatus[] allowedFrom)
    {
        var allowed = allowedFrom.ToList();
        var changed = await db.Appointments
            .Where(a => a.Id == id && allowed.Contains(a.Status))
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, to));

        if (changed == 1)
        {
            await mailer.SendAsync(id, to == AppointmentStatus.Confirmed ? AppointmentEmail.Confirmed : AppointmentEmail.CancelledByClinic);
            TempData["Message"] = $"Appointment {to.ToString().ToLowerInvariant()}.";
        }
        else if (await db.Appointments.AnyAsync(a => a.Id == id))
        {
            TempData["Error"] = "The status of this appointment has already changed.";
        }
        else
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}
