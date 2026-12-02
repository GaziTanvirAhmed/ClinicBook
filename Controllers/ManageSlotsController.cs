using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Controllers;

[Authorize(Roles = AdminSetup.Role)]
[AutoValidateAntiforgeryToken]
public class ManageSlotsController(ApplicationDbContext db) : Controller
{
    private const int SqliteUniqueError = 2067;

    // GET /ManageSlots?doctorId=3
    public async Task<IActionResult> Index(int doctorId)
    {
        var model = await BuildModel(doctorId, new NewSlot(), new ScheduleForm());
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int doctorId, [Bind(Prefix = nameof(ManageSlotsViewModel.NewSlot))] NewSlot newSlot)
    {
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId)) return NotFound();

        const string field = "NewSlot.StartsAt";
        if (newSlot.StartsAt <= DateTime.Now)
        {
            ModelState.AddModelError(field, "Choose a time in the future.");
        }

        if (ModelState.IsValid)
        {
            db.TimeSlots.Add(new TimeSlot { DoctorId = doctorId, StartsAt = newSlot.StartsAt!.Value });
            try
            {
                await db.SaveChangesAsync();
                TempData["Message"] = "Time slot added.";
                return RedirectToAction(nameof(Index), new { doctorId });
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueError })
            {
                db.ChangeTracker.Clear();
                ModelState.AddModelError(field, "This doctor already has that time slot.");
            }
        }

        return View(nameof(Index), await BuildModel(doctorId, newSlot, new ScheduleForm()));
    }

    // Makes many times at once from a weekly schedule. Times the doctor already has are skipped.
    [HttpPost]
    public async Task<IActionResult> Generate(int doctorId, [Bind(Prefix = nameof(ManageSlotsViewModel.Schedule))] ScheduleForm schedule)
    {
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId)) return NotFound();

        var wanted = ModelState.IsValid ? schedule.BuildTimes(DateTime.Now) : [];
        if (ModelState.IsValid && wanted.Count > ScheduleForm.MaxNewTimes)
        {
            ModelState.AddModelError("Schedule.Weeks", $"That makes {wanted.Count} times. Please make at most {ScheduleForm.MaxNewTimes} at once.");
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
                    ? "No future times fit this schedule."
                    : "All of these times already exist, so nothing was added.");
            }
            else
            {
                db.TimeSlots.AddRange(fresh.Select(t => new TimeSlot { DoctorId = doctorId, StartsAt = t }));
                try
                {
                    await db.SaveChangesAsync();
                    TempData["Message"] = $"Added {fresh.Count} times." + (skipped > 0 ? $" {skipped} already existed and were skipped." : "");
                    return RedirectToAction(nameof(Index), new { doctorId });
                }
                catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueError })
                {
                    // Someone added one of these times while we were working. Nothing was saved.
                    db.ChangeTracker.Clear();
                    ModelState.AddModelError("Schedule.Days", "The times changed while saving. Nothing was added. Please try again.");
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

        if (slot.Appointments.Count > 0)
        {
            TempData["Error"] = "This time has booking history, so it cannot be deleted.";
        }
        else
        {
            db.TimeSlots.Remove(slot);
            await db.SaveChangesAsync();
            TempData["Message"] = "Time slot deleted.";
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

        return new ManageSlotsViewModel { Doctor = doctor, Slots = slots, NewSlot = newSlot, Schedule = schedule };
    }
}
