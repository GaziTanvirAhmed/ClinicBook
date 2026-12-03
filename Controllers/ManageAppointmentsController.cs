using System.Text;
using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using ClinicBook.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Controllers;

[Authorize(Roles = AdminSetup.Role)]
[AutoValidateAntiforgeryToken]
public class ManageAppointmentsController(ApplicationDbContext db, AppointmentMailer mailer, IStringLocalizer<SharedResource> t) : Controller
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
