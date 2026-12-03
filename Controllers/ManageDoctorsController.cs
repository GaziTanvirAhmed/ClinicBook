using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Controllers;

// Only admins can open anything in this controller. The check happens on the
// server, so hiding the menu link is not what protects these pages.
[Authorize(Roles = AdminSetup.Role)]
[AutoValidateAntiforgeryToken]
public class ManageDoctorsController(ApplicationDbContext db, IStringLocalizer<SharedResource> t) : Controller
{
    // Only these fields may be filled from the form (protects against over-posting).
    private const string FormFields = "Id,Name,Specialty,About,VisitingHours,Fee";

    public async Task<IActionResult> Index()
        => View(await db.Doctors.AsNoTracking().OrderBy(d => d.Name).ToListAsync());

    public IActionResult Create() => View(new Doctor());

    [HttpPost]
    public async Task<IActionResult> Create([Bind(FormFields)] Doctor doctor)
    {
        if (!ModelState.IsValid) return View(doctor);

        doctor.Id = 0; // the database chooses the id
        db.Doctors.Add(doctor);
        await db.SaveChangesAsync();

        TempData["Message"] = t["{0} was added.", t[doctor.Name].Value].Value;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var doctor = await db.Doctors.FindAsync(id);
        return doctor is null ? NotFound() : View(doctor);
    }

    [HttpPost]
    // [FromRoute]: take id from the URL. Without it, the form's "Id" field wins
    // and the check below would compare the form value with itself.
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind(FormFields)] Doctor doctor)
    {
        if (id != doctor.Id) return BadRequest();
        if (!ModelState.IsValid) return View(doctor);
        if (!await db.Doctors.AnyAsync(d => d.Id == id)) return NotFound();

        db.Doctors.Update(doctor);
        await db.SaveChangesAsync();

        TempData["Message"] = t["{0} was updated.", t[doctor.Name].Value].Value;
        return RedirectToAction(nameof(Index));
    }

    // GET only shows the question. Nothing is deleted until the form is posted.
    public async Task<IActionResult> Delete(int id)
    {
        var doctor = await db.Doctors.FindAsync(id);
        return doctor is null ? NotFound() : View(doctor);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var doctor = await db.Doctors.FindAsync(id);
        if (doctor is null) return NotFound();

        // Deleting the doctor would also lose the patients' booking history.
        if (await db.Appointments.AnyAsync(a => a.TimeSlot!.DoctorId == id))
        {
            TempData["Error"] = t["{0} has appointments, so the doctor cannot be deleted.", t[doctor.Name].Value].Value;
            return RedirectToAction(nameof(Index));
        }

        db.Doctors.Remove(doctor);
        await db.SaveChangesAsync();

        TempData["Message"] = t["{0} was deleted.", t[doctor.Name].Value].Value;
        return RedirectToAction(nameof(Index));
    }
}
