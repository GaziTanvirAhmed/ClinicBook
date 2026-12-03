using System.Security.Claims;
using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using ClinicBook.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Controllers;

// The patient's side: book a slot, see my bookings, cancel my booking.
[Authorize]
[AutoValidateAntiforgeryToken]
public class AppointmentsController(ApplicationDbContext db, AppointmentMailer mailer, IStringLocalizer<SharedResource> t, AppointmentRescheduler rescheduler) : Controller
{
    private const int SqliteUniqueError = 2067;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Only my own appointments.
    public async Task<IActionResult> Index()
        => View(await db.Appointments.AsNoTracking()
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .Include(a => a.Prescription)
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.TimeSlot!.StartsAt)
            .ToListAsync());

    public async Task<IActionResult> Book(int slotId)
    {
        var slot = await FindSlot(slotId);
        if (slot is null) return NotFound();
        if (!await IsFreeAsync(slot)) return SlotTaken(slot);

        // Start from the patient's profile so they do not type the same things again.
        var profile = await db.PatientProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == UserId);
        return View(new BookingViewModel
        {
            SlotId = slot.Id,
            Slot = slot,
            PatientName = profile?.FullName ?? "",
            Phone = profile?.Phone ?? "",
        });
    }

    [HttpPost]
    public async Task<IActionResult> Book(BookingViewModel model)
    {
        // Check again: the page may have been open for a long time.
        var slot = await FindSlot(model.SlotId);
        if (slot is null) return NotFound();
        if (!await IsFreeAsync(slot)) return SlotTaken(slot);

        if (!ModelState.IsValid)
        {
            model.Slot = slot;
            return View(model);
        }

        var appointment = new Appointment
        {
            TimeSlotId = slot.Id,
            UserId = UserId, // from the login, never from the form
            PatientName = model.PatientName.Trim(),
            Phone = model.Phone,
            Language = Lang.Current, // emails about this booking are in this language
        };
        db.Appointments.Add(appointment);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueError })
        {
            // Two people passed the check above at the same moment.
            // The unique index let only the first one in.
            return SlotTaken(slot);
        }

        await mailer.SendAsync(appointment.Id, AppointmentEmail.Requested);
        TempData["Message"] = t["Your appointment request was sent. The clinic will confirm it."].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        // "a.UserId == userId" stops one patient cancelling another's booking.
        var userId = UserId;
        var now = DateTime.Now;
        var changed = await db.Appointments
            .Where(a => a.Id == id && a.UserId == userId
                && a.Status != AppointmentStatus.Cancelled && a.TimeSlot!.StartsAt > now)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, AppointmentStatus.Cancelled));

        if (changed == 1)
        {
            await mailer.SendAsync(id, AppointmentEmail.CancelledByPatient);
            TempData["Message"] = t["Your appointment was cancelled."].Value;
        }
        else if (await db.Appointments.AnyAsync(a => a.Id == id && a.UserId == userId))
        {
            TempData["Error"] = t["This appointment can no longer be cancelled."].Value;
        }
        else
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    // Move my appointment to another free time of the same doctor.
    public async Task<IActionResult> Reschedule(int id)
    {
        var model = await rescheduler.BuildAsync(id, UserId);
        if (model is null) return NotFound();
        if (!model.CanChange)
        {
            TempData["Error"] = t["This appointment can no longer be changed."].Value;
            return RedirectToAction(nameof(Index));
        }
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Reschedule(int id, int slotId)
    {
        switch (await rescheduler.MoveAsync(id, slotId, UserId))
        {
            case RescheduleResult.NotFound:
                return NotFound();
            case RescheduleResult.CannotChange:
                TempData["Error"] = t["This appointment can no longer be changed."].Value;
                break;
            case RescheduleResult.TimeUnavailable:
                TempData["Error"] = t["Sorry, that time is no longer available. Please choose another one."].Value;
                return RedirectToAction(nameof(Reschedule), new { id });
            default:
                TempData["Message"] = t["Your appointment was moved. The clinic will confirm the new time."].Value;
                break;
        }
        return RedirectToAction(nameof(Index));
    }

    private Task<TimeSlot?> FindSlot(int id)
        => db.TimeSlots.AsNoTracking()
            .Include(s => s.Doctor)
            .Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == id);

    private async Task<bool> IsFreeAsync(TimeSlot slot)
        => slot.StartsAt > DateTime.Now && !slot.IsBooked && !await db.IsOffDayAsync(slot.DoctorId, slot.StartsAt);

    private RedirectToActionResult SlotTaken(TimeSlot slot)
    {
        TempData["Error"] = t["Sorry, that time is no longer available. Please choose another one."].Value;
        return RedirectToAction("Details", "Doctors", new { id = slot.DoctorId });
    }
}
