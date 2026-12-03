using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Controllers;

// Only admins can open anything in this controller. The check happens on the
// server, so hiding the menu link is not what protects these pages.
[Authorize(Roles = AdminSetup.Role)]
[AutoValidateAntiforgeryToken]
public class ManageDoctorsController(ApplicationDbContext db, IStringLocalizer<SharedResource> t, UserManager<IdentityUser> users) : Controller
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
        if (doctor is null) return NotFound();
        await FillLoginAsync(doctor);
        return View(doctor);
    }

    [HttpPost]
    // [FromRoute]: take id from the URL. Without it, the form's "Id" field wins
    // and the check below would compare the form value with itself.
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind(FormFields)] Doctor doctor)
    {
        if (id != doctor.Id) return BadRequest();
        if (!await db.Doctors.AnyAsync(d => d.Id == id)) return NotFound();
        if (!ModelState.IsValid)
        {
            await FillLoginAsync(doctor);
            return View(doctor);
        }

        db.Doctors.Update(doctor);
        db.Entry(doctor).Property(d => d.UserId).IsModified = false; // the form does not carry the login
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

        var loginId = doctor.UserId;
        db.Doctors.Remove(doctor);
        await db.SaveChangesAsync();
        if (loginId is not null && await users.FindByIdAsync(loginId) is { } login) await users.DeleteAsync(login);

        TempData["Message"] = t["{0} was deleted.", t[doctor.Name].Value].Value;
        return RedirectToAction(nameof(Index));
    }

    // ---- the doctor's own login (role Doctor) ----

    private async Task FillLoginAsync(Doctor doctor)
    {
        ViewData["LoginEmail"] = doctor.UserId is null ? null : (await users.FindByIdAsync(doctor.UserId))?.Email;
    }

    private string Errors(IdentityResult result) => string.Join(" ", result.Errors.Select(e => e.Description));

    private string FirstError() => string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());

    [HttpPost]
    public async Task<IActionResult> CreateLogin(int id, DoctorLoginForm form)
    {
        var doctor = await db.Doctors.FindAsync(id);
        if (doctor is null) return NotFound();
        if (doctor.UserId is not null)
        {
            TempData["Error"] = t["This doctor already has a login."].Value;
            return RedirectToAction(nameof(Edit), new { id });
        }
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstError();
            return RedirectToAction(nameof(Edit), new { id });
        }

        // Always a new account. An existing account is never taken over.
        var login = new IdentityUser { UserName = form.Email.Trim(), Email = form.Email.Trim(), EmailConfirmed = true };
        var created = await users.CreateAsync(login, form.Password);
        if (!created.Succeeded)
        {
            TempData["Error"] = Errors(created);
            return RedirectToAction(nameof(Edit), new { id });
        }

        var inRole = await users.AddToRoleAsync(login, AdminSetup.DoctorRole);
        doctor.UserId = login.Id;
        try
        {
            if (!inRole.Succeeded) throw new InvalidOperationException(Errors(inRole));
            await db.SaveChangesAsync();
        }
        catch
        {
            await users.DeleteAsync(login); // nothing half-made is left behind
            TempData["Error"] = t["The login could not be created."].Value;
            return RedirectToAction(nameof(Edit), new { id });
        }

        TempData["Message"] = t["Login created for {0}.", login.Email!].Value;
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SetLoginPassword(int id, DoctorPasswordForm form)
    {
        var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (doctor is null) return NotFound();
        var login = doctor.UserId is null ? null : await users.FindByIdAsync(doctor.UserId);
        if (login is null) return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstError();
            return RedirectToAction(nameof(Edit), new { id });
        }

        var token = await users.GeneratePasswordResetTokenAsync(login);
        var done = await users.ResetPasswordAsync(login, token, form.Password);
        if (done.Succeeded) TempData["Message"] = t["The password was changed."].Value;
        else TempData["Error"] = Errors(done);
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RemoveLogin(int id)
    {
        var doctor = await db.Doctors.FindAsync(id);
        if (doctor is null) return NotFound();
        if (doctor.UserId is { } loginId)
        {
            doctor.UserId = null;
            await db.SaveChangesAsync();
            if (await users.FindByIdAsync(loginId) is { } login) await users.DeleteAsync(login);
            TempData["Message"] = t["The login was removed."].Value;
        }
        return RedirectToAction(nameof(Edit), new { id });
    }
}
