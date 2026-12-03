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

[Authorize(Roles = AdminSetup.Role + "," + AdminSetup.DoctorRole)]
// Admins work with every doctor, a doctor only with their own times (see DoctorAccess).
[AutoValidateAntiforgeryToken]
public class ManageSlotsController(ApplicationDbContext db, IStringLocalizer<SharedResource> t, DoctorAccess access) : Controller
{
    private const int SqliteUniqueError = 2067;

    // GET /ManageSlots?doctorId=3
    public async Task<IActionResult> Index(int doctorId)
    {
        if (!await access.MayManageAsync(User, doctorId)) return Forbid();
        var model = await BuildModel(doctorId, new NewSlot(), new ScheduleForm());
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int doctorId, [Bind(Prefix = nameof(ManageSlotsViewModel.NewSlot))] NewSlot newSlot)
    {
        if (!await access.MayManageAsync(User, doctorId)) return Forbid();
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId)) return NotFound();

        const string field = "NewSlot.StartsAt";
        if (newSlot.StartsAt <= DateTime.Now)
        {
            ModelState.AddModelError(field, t["Choose a time in the future."].Value);
        }

        if (ModelState.IsValid)
        {
            db.TimeSlots.Add(new TimeSlot { DoctorId = doctorId, StartsAt = newSlot.StartsAt!.Value });
            try
            {
                await db.SaveChangesAsync();
                TempData["Message"] = t["Time slot added."].Value;
                return RedirectToAction(nameof(Index), new { doctorId });
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueError })
            {
                db.ChangeTracker.Clear();
                ModelState.AddModelError(field, t["This doctor already has that time slot."].Value);
            }
        }

        return View(nameof(Index), await BuildModel(doctorId, newSlot, new ScheduleForm()));
    }

    // Makes many times at once from a weekly schedule. Times the doctor already has are skipped.
    [HttpPost]
    public async Task<IActionResult> Generate(int doctorId, [Bind(Prefix = nameof(ManageSlotsViewModel.Schedule))] ScheduleForm schedule)
    {
        if (!await access.MayManageAsync(User, doctorId)) return Forbid();
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId)) return NotFound();

        var wanted = ModelState.IsValid ? schedule.BuildTimes(DateTime.Now) : [];

        // Times on the doctor's days off are not made.
        var offDays = await db.OffDays.AsNoTracking().Where(o => o.DoctorId == doctorId).ToListAsync();
        var onOffDays = wanted.Count(w => offDays.Any(o => w >= o.FromDate && w < o.ToDate.AddDays(1)));
        wanted = wanted.Where(w => !offDays.Any(o => w >= o.FromDate && w < o.ToDate.AddDays(1))).ToList();
        if (ModelState.IsValid && wanted.Count > ScheduleForm.MaxNewTimes)
        {
            ModelState.AddModelError("Schedule.Weeks", t["That makes {0} times. Please make at most {1} at once.", wanted.Count, ScheduleForm.MaxNewTimes].Value);
        }

        if (ModelState.IsValid)
        {
            var first = wanted.Count > 0 ? wanted.Min() : DateTime.Now;
            var last = wanted.Count > 0 ? wanted.Max() : DateTime.Now;
            var existing = (await db.TimeSlots.AsNoTracking()
                .Where(s => s.DoctorId == doctorId && s.StartsAt >= first && s.StartsAt <= last)
                .Select(s => s.StartsAt)
                .ToListAsync()).ToHashSet();

            var fresh = wanted.Where(t => !existing.Contains(t)).ToList();
            var skipped = wanted.Count - fresh.Count;
            if (fresh.Count == 0)
            {
                ModelState.AddModelError("Schedule.Days", wanted.Count == 0
                    ? t["No future times fit this schedule."].Value
                    : t["All of these times already exist, so nothing was added."].Value);
            }
            else
            {
                db.TimeSlots.AddRange(fresh.Select(t => new TimeSlot { DoctorId = doctorId, StartsAt = t }));
                try
                {
                    await db.SaveChangesAsync();
                    TempData["Message"] = t["Added {0} times.", fresh.Count].Value + (skipped > 0 ? " " + t["{0} already existed and were skipped.", skipped].Value : "")
                        + (onOffDays > 0 ? " " + t["{0} fell on days off and were left out.", onOffDays].Value : "");
                    return RedirectToAction(nameof(Index), new { doctorId });
                }
                catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueError })
                {
                    // Someone added one of these times while we were working. Nothing was saved.
                    db.ChangeTracker.Clear();
                    ModelState.AddModelError("Schedule.Days", t["The times changed while saving. Nothing was added. Please try again."].Value);
                }
            }
        }

        return View(nameof(Index), await BuildModel(doctorId, new NewSlot(), schedule));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var slot = await db.TimeSlots.Include(s => s.Appointments).FirstOrDefaultAsync(s => s.Id == id);
        if (slot is null) return NotFound();
        if (!await access.MayManageAsync(User, slot.DoctorId)) return Forbid();

        if (slot.Appointments.Count > 0)
        {
            TempData["Error"] = t["This time has booking history, so it cannot be deleted."].Value;
        }
        else
        {
            db.TimeSlots.Remove(slot);
            await db.SaveChangesAsync();
            TempData["Message"] = t["Time slot deleted."].Value;
        }

        return RedirectToAction(nameof(Index), new { doctorId = slot.DoctorId });
    }

    private async Task<ManageSlotsViewModel?> BuildModel(int doctorId, NewSlot newSlot, ScheduleForm schedule)
    {
        var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == doctorId);
        if (doctor is null) return null;

        var today = DateTime.Today;
        var slots = await db.TimeSlots.AsNoTracking()
            .Include(s => s.Appointments)
            .Where(s => s.DoctorId == doctorId && s.StartsAt >= today)
            .OrderBy(s => s.StartsAt)
            .ToListAsync();

        var offDays = await db.OffDays.AsNoTracking().Where(o => o.DoctorId == doctorId && o.ToDate >= today).ToListAsync();
        return new ManageSlotsViewModel { Doctor = doctor, Slots = slots, NewSlot = newSlot, Schedule = schedule, OffDays = offDays };
    }
}
