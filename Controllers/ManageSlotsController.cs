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
        var model = await BuildModel(doctorId, new NewSlot());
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

        return View(nameof(Index), await BuildModel(doctorId, newSlot));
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

    private async Task<ManageSlotsViewModel?> BuildModel(int doctorId, NewSlot newSlot)
    {
        var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == doctorId);
        if (doctor is null) return null;

        var today = DateTime.Today;
        var slots = await db.TimeSlots.AsNoTracking()
            .Include(s => s.Appointments)
            .Where(s => s.DoctorId == doctorId && s.StartsAt >= today)
            .OrderBy(s => s.StartsAt)
            .ToListAsync();

        return new ManageSlotsViewModel { Doctor = doctor, Slots = slots, NewSlot = newSlot };
    }
}
