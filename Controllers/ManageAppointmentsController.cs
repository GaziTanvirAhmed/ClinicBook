using System.Text;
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

[Authorize(Roles = AdminSetup.Role)]
[AutoValidateAntiforgeryToken]
public class ManageAppointmentsController(ApplicationDbContext db, AppointmentMailer mailer, IStringLocalizer<SharedResource> t, AppointmentRescheduler rescheduler) : Controller
{
    private const int PageSize = 25;
    private const int MaxExportRows = 5000;

    // Appointments from today onward (or from the chosen date), the nearest first, 25 to a page.
    public async Task<IActionResult> Index(AppointmentFilter filter)
    {
        if (!ModelState.IsValid)
        {
            filter = new AppointmentFilter();
            ModelState.Clear();
        }

        var query = Filtered(filter);
        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var page = Math.Clamp(filter.Page, 1, pages);

        var items = await query
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .Include(a => a.Prescription)
            .OrderBy(a => a.TimeSlot!.StartsAt).ThenBy(a => a.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .ToListAsync();

        var doctors = (await db.Doctors.AsNoTracking().OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync())
            .Select(d => (d.Id, d.Name)).ToList();

        return View(new AppointmentListViewModel
        {
            Filter = filter, Items = items, Doctors = doctors,
            Total = total, Page = page, Pages = pages, PageSize = PageSize,
        });
    }

    // The clinic books a time for a patient who phoned or walked in.
    // GET /ManageAppointments/New?doctorId=2 shows that doctor's free times; ?slotId=7 picks one.
    public async Task<IActionResult> New(int? doctorId, int? slotId)
    {
        if (slotId is { } sid)
        {
            var slot = await db.TimeSlots.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sid);
            if (slot is null) return NotFound();
            doctorId = slot.DoctorId;
        }
        var model = new AdminBookingViewModel { DoctorId = doctorId ?? 0, SlotId = slotId ?? 0 };
        await FillAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> New(AdminBookingViewModel model)
    {
        var slot = await db.TimeSlots.AsNoTracking().Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == model.SlotId);
        if (slot is null)
        {
            ModelState.AddModelError(nameof(model.SlotId), t["Choose a time."].Value);
        }
        else
        {
            model.DoctorId = slot.DoctorId;
            if (slot.StartsAt <= DateTime.Now || slot.IsBooked || await db.IsOffDayAsync(slot.DoctorId, slot.StartsAt))
            {
                ModelState.AddModelError(nameof(model.SlotId), t["Sorry, that time is no longer available. Please choose another one."].Value);
            }
        }

        // The account is found by its email. Never created, never changed.
        string? userId = null;
        if (!string.IsNullOrWhiteSpace(model.AccountEmail) && ModelState.GetFieldValidationState(nameof(model.AccountEmail)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
        {
            var email = model.AccountEmail.Trim().ToUpperInvariant();
            userId = await db.Users.AsNoTracking().Where(u => u.NormalizedEmail == email).Select(u => u.Id).FirstOrDefaultAsync();
            if (userId is null) ModelState.AddModelError(nameof(model.AccountEmail), t["No account with this email."].Value);
        }

        if (!ModelState.IsValid)
        {
            await FillAsync(model);
            return View(model);
        }

        var appointment = new Appointment
        {
            TimeSlotId = slot!.Id,
            UserId = userId,
            PatientName = model.PatientName.Trim(),
            Phone = model.Phone,
            Language = Lang.Current,
            Status = AppointmentStatus.Confirmed, // the clinic itself is booking, so no one needs to confirm
        };
        db.Appointments.Add(appointment);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // Someone else took the time at the same moment. The unique index let only one in.
            ModelState.AddModelError(nameof(model.SlotId), t["Sorry, that time is no longer available. Please choose another one."].Value);
            db.ChangeTracker.Clear();
            await FillAsync(model);
            return View(model);
        }

        if (userId is not null) await mailer.SendAsync(appointment.Id, AppointmentEmail.Confirmed);
        TempData["Message"] = t["Appointment booked for {0}.", appointment.PatientName].Value;
        return RedirectToAction(nameof(Index));
    }

    // Move any appointment to another free time of the same doctor. The status is kept.
    public async Task<IActionResult> Reschedule(int id)
    {
        var model = await rescheduler.BuildAsync(id, null);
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
        switch (await rescheduler.MoveAsync(id, slotId, null))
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
                TempData["Message"] = t["Appointment moved."].Value;
                break;
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task FillAsync(AdminBookingViewModel model)
    {
        model.Doctors = (await db.Doctors.AsNoTracking().OrderBy(d => d.Name).Select(d => new { d.Id, d.Name }).ToListAsync())
            .Select(d => (d.Id, d.Name)).ToList();
        if (model.DoctorId > 0)
        {
            var now = DateTime.Now;
            model.Slots = await db.FreeSlots(now).AsNoTracking()
                .Where(s => s.DoctorId == model.DoctorId)
                .OrderBy(s => s.StartsAt).Take(60).ToListAsync();
        }
    }

    // A spreadsheet file (CSV) of the same list, for accounting or for the clinic's own records.
    public async Task<IActionResult> Export(AppointmentFilter filter)
    {
        if (!ModelState.IsValid) filter = new AppointmentFilter();

        var rows = await Filtered(filter)
            .Include(a => a.User)
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .OrderBy(a => a.TimeSlot!.StartsAt).ThenBy(a => a.Id)
            .Take(MaxExportRows)
            .ToListAsync();

        var csv = new StringBuilder("Id,Date,Time,Doctor,Specialty,Patient,Mobile,Account email,Status,Fee (Tk)\r\n");
        foreach (var a in rows)
        {
            var slot = a.TimeSlot!;
            csv.Append(string.Join(',', new[]
            {
                a.Id.ToString(),
                slot.StartsAt.ToString("yyyy-MM-dd"),
                slot.StartsAt.ToString("HH:mm"),
                Csv(slot.Doctor!.Name),
                Csv(slot.Doctor.Specialty),
                Csv(a.PatientName),
                Csv(a.Phone),
                Csv(a.User?.Email),
                a.Status.ToString(),
                slot.Doctor.Fee.ToString(),
            })).Append("\r\n");
        }

        // The first three bytes (BOM) tell Excel the file is UTF-8, so Bangla names show correctly.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"appointments-{DateTime.Today:yyyy-MM-dd}.csv");
    }

    // Only a pending appointment can be confirmed. A cancelled one stays cancelled.
    [HttpPost]
    public Task<IActionResult> Confirm(int id, string? returnUrl)
        => ChangeStatus(id, returnUrl, AppointmentStatus.Confirmed, AppointmentStatus.Pending);

    [HttpPost]
    public Task<IActionResult> Cancel(int id, string? returnUrl)
        => ChangeStatus(id, returnUrl, AppointmentStatus.Cancelled, AppointmentStatus.Pending, AppointmentStatus.Confirmed);

    private IQueryable<Appointment> Filtered(AppointmentFilter filter)
    {
        var from = (filter.From ?? DateTime.Today).Date;
        var query = db.Appointments.AsNoTracking().Where(a => a.TimeSlot!.StartsAt >= from);

        if (filter.To is { } to)
        {
            var end = to.Date.AddDays(1);
            query = query.Where(a => a.TimeSlot!.StartsAt < end);
        }
        if (filter.Status is { } status)
        {
            query = query.Where(a => a.Status == status);
        }
        if (filter.DoctorId is { } doctorId)
        {
            query = query.Where(a => a.TimeSlot!.DoctorId == doctorId);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // % and _ are wildcards in LIKE. They are escaped, so a typed "%" means a real "%".
            var term = filter.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var pattern = $"%{term}%";
            query = query.Where(a =>
                EF.Functions.Like(a.PatientName, pattern, "\\")
                || EF.Functions.Like(a.Phone, pattern, "\\")
                || EF.Functions.Like(a.TimeSlot!.Doctor!.Name, pattern, "\\")
                || EF.Functions.Like(a.User!.Email!, pattern, "\\"));
        }
        return query;
    }

    // One CSV cell. A cell that starts with = + - or @ would run as a formula when opened in Excel,
    // so a patient could type a formula as their name. A leading ' makes it plain text.
    private static string Csv(string? value)
    {
        value ??= "";
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
        {
            value = "'" + value;
        }
        return value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }

    // Checking the old status and changing it happen in one database command,
    // so a patient cancelling at the same moment cannot be overwritten.
    private async Task<IActionResult> ChangeStatus(int id, string? returnUrl, AppointmentStatus to, params AppointmentStatus[] allowedFrom)
    {
        var allowed = allowedFrom.ToList();
        var changed = await db.Appointments
            .Where(a => a.Id == id && allowed.Contains(a.Status))
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, to));

        if (changed == 1)
        {
            await mailer.SendAsync(id, to == AppointmentStatus.Confirmed ? AppointmentEmail.Confirmed : AppointmentEmail.CancelledByClinic);
            TempData["Message"] = (to == AppointmentStatus.Confirmed ? t["Appointment confirmed."] : t["Appointment cancelled."]).Value;
        }
        else if (await db.Appointments.AnyAsync(a => a.Id == id))
        {
            TempData["Error"] = t["The status of this appointment has already changed."].Value;
        }
        else
        {
            return NotFound();
        }

        // Go back to the same filtered page, but only to a page of this site.
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }
}
