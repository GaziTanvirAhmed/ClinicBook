using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using ClinicBook.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Controllers;

// The admin marks days when a doctor is away. Times on those days cannot be booked.
[Authorize(Roles = AdminSetup.Role + "," + AdminSetup.DoctorRole)]
[AutoValidateAntiforgeryToken]
public class ManageOffDaysController(ApplicationDbContext db, AppointmentMailer mailer, IStringLocalizer<SharedResource> t, DoctorAccess access) : Controller
{
    // GET /ManageOffDays?doctorId=3
    public async Task<IActionResult> Index(int doctorId)
    {
        if (!await access.MayManageAsync(User, doctorId)) return Forbid();
        var model = await BuildAsync(doctorId, new OffDayForm { DoctorId = doctorId });
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int doctorId, [Bind(Prefix = "Form")] OffDayForm form)
    {
        if (!await access.MayManageAsync(User, doctorId)) return Forbid();
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId)) return NotFound();
        form.DoctorId = doctorId;

        if (!ModelState.IsValid)
        {
            return View(nameof(Index), await BuildAsync(doctorId, form));
        }

        var from = form.From!.Value.Date;
        var to = (form.To ?? form.From).Value.Date;
        db.OffDays.Add(new OffDay { DoctorId = doctorId, FromDate = from, ToDate = to, Reason = string.IsNullOrWhiteSpace(form.Reason) ? null : form.Reason.Trim() });
        await db.SaveChangesAsync();

        // Appointments that are already booked on those days.
        var now = DateTime.Now;
        var end = to.AddDays(1);
        var affected = await db.Appointments
            .Where(a => a.TimeSlot!.DoctorId == doctorId && a.Status != AppointmentStatus.Cancelled
                && a.TimeSlot.StartsAt > now && a.TimeSlot.StartsAt >= from && a.TimeSlot.StartsAt < end)
            .Select(a => a.Id).ToListAsync();

        if (affected.Count == 0)
        {
            TempData["Message"] = t["Day off added."].Value;
        }
        else if (form.CancelAppointments)
        {
            var cancelled = 0;
            foreach (var id in affected)
            {
                // Checked and changed in one command, so a patient cancelling at the same moment is not overwritten.
                var changed = await db.Appointments
                    .Where(a => a.Id == id && a.Status != AppointmentStatus.Cancelled)
                    .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, AppointmentStatus.Cancelled));
                if (changed == 1)
                {
                    cancelled++;
                    await mailer.SendAsync(id, AppointmentEmail.CancelledByClinic);
                }
            }
            TempData["Message"] = t["Day off added. {0} appointments were cancelled and the patients were emailed.", cancelled].Value;
        }
        else
        {
            TempData["Error"] = t["Day off added, but {0} appointments on these days are still active. Review them in All appointments.", affected.Count].Value;
        }
        return RedirectToAction(nameof(Index), new { doctorId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var off = await db.OffDays.FirstOrDefaultAsync(o => o.Id == id);
        if (off is null) return NotFound();
        if (!await access.MayManageAsync(User, off.DoctorId)) return Forbid();

        db.OffDays.Remove(off);
        await db.SaveChangesAsync();
        TempData["Message"] = t["Day off removed. The free times on those days can be booked again."].Value;
        return RedirectToAction(nameof(Index), new { doctorId = off.DoctorId });
    }

    private async Task<OffDayPageModel?> BuildAsync(int doctorId, OffDayForm form)
    {
        var doctor = await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == doctorId);
        if (doctor is null) return null;

        // Days that are over are not interesting any more.
        var today = DateTime.Today;
        var days = await db.OffDays.AsNoTracking()
            .Where(o => o.DoctorId == doctorId && o.ToDate >= today)
            .OrderBy(o => o.FromDate).ToListAsync();
        return new OffDayPageModel { Doctor = doctor, OffDays = days, Form = form };
    }
}
