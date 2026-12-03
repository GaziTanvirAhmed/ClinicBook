using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using ClinicBook.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Controllers;

// The doctor's own pages. Every query is limited to the logged-in doctor's own appointments,
// so a doctor can never see or change another doctor's patients.
[Authorize(Roles = AdminSetup.DoctorRole)]
[AutoValidateAntiforgeryToken]
public class DoctorPortalController(ApplicationDbContext db, DoctorAccess access, AppointmentMailer mailer, IStringLocalizer<SharedResource> t) : Controller
{
    private const int PageSize = 25;

    public async Task<IActionResult> Index()
    {
        if (await OwnDoctorAsync() is not { } doctor) return View("NoProfile");

        var now = DateTime.Now;
        var today = DateTime.Today;
        var weekEnd = today.AddDays(7);
        var mine = db.Appointments.AsNoTracking().Where(a => a.TimeSlot!.DoctorId == doctor.Id && a.Status != AppointmentStatus.Cancelled);

        var model = new DoctorHomeViewModel
        {
            Doctor = doctor,
            Today = await mine.Include(a => a.TimeSlot).Include(a => a.Prescription)
                .Where(a => a.TimeSlot!.StartsAt >= today && a.TimeSlot.StartsAt < today.AddDays(1))
                .OrderBy(a => a.TimeSlot!.StartsAt).ThenBy(a => a.Id).ToListAsync(),
            PendingCount = await mine.CountAsync(a => a.Status == AppointmentStatus.Pending && a.TimeSlot!.StartsAt > now),
            NextWeekCount = await mine.CountAsync(a => a.TimeSlot!.StartsAt >= today && a.TimeSlot.StartsAt < weekEnd),
            FreeTimesNextWeek = await db.FreeSlots(now).CountAsync(s => s.DoctorId == doctor.Id && s.StartsAt < weekEnd),
            NextOffDay = await db.OffDays.AsNoTracking().Where(o => o.DoctorId == doctor.Id && o.ToDate >= today).OrderBy(o => o.FromDate).FirstOrDefaultAsync(),
        };
        return View(model);
    }

    // Upcoming appointments by default, ?past=true for the ones that are over.
    public async Task<IActionResult> Appointments(bool past = false, int page = 1)
    {
        if (await OwnDoctorAsync() is not { } doctor) return View("NoProfile");

        var now = DateTime.Now;
        var today = DateTime.Today;
        var query = db.Appointments.AsNoTracking().Where(a => a.TimeSlot!.DoctorId == doctor.Id);
        query = past ? query.Where(a => a.TimeSlot!.StartsAt < today) : query.Where(a => a.TimeSlot!.StartsAt >= today);

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        var ordered = past
            ? query.OrderByDescending(a => a.TimeSlot!.StartsAt).ThenBy(a => a.Id)
            : query.OrderBy(a => a.TimeSlot!.StartsAt).ThenBy(a => a.Id);
        var items = await ordered.Include(a => a.TimeSlot).Include(a => a.Prescription).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        return View(new DoctorAppointmentsViewModel { Doctor = doctor, Items = items, Past = past, Page = page, Pages = pages, Total = total });
    }

    // What the doctor may know about a patient: only for a patient who has booked with this doctor.
    public async Task<IActionResult> Patient(int id)
    {
        if (await OwnDoctorAsync() is not { } doctor) return View("NoProfile");

        var appointment = await db.Appointments.AsNoTracking().Include(a => a.TimeSlot).Include(a => a.Prescription)
            .FirstOrDefaultAsync(a => a.Id == id && a.TimeSlot!.DoctorId == doctor.Id);
        if (appointment is null) return NotFound();

        PatientProfile? profile = null;
        List<Appointment> history = [appointment];
        if (appointment.UserId is { } userId)
        {
            profile = await db.PatientProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);
            // The history is only the visits with this doctor, not the visits to other doctors.
            history = await db.Appointments.AsNoTracking().Include(a => a.TimeSlot).Include(a => a.Prescription)
                .Where(a => a.UserId == userId && a.TimeSlot!.DoctorId == doctor.Id)
                .OrderByDescending(a => a.TimeSlot!.StartsAt).ToListAsync();
        }
        return View(new DoctorPatientViewModel { Doctor = doctor, Appointment = appointment, Profile = profile, History = history });
    }

    [HttpPost]
    public Task<IActionResult> Confirm(int id, string? returnUrl)
        => ChangeStatus(id, returnUrl, AppointmentStatus.Confirmed, AppointmentStatus.Pending);

    [HttpPost]
    public Task<IActionResult> Cancel(int id, string? returnUrl)
        => ChangeStatus(id, returnUrl, AppointmentStatus.Cancelled, AppointmentStatus.Pending, AppointmentStatus.Confirmed);

    private async Task<IActionResult> ChangeStatus(int id, string? returnUrl, AppointmentStatus to, params AppointmentStatus[] allowedFrom)
    {
        if (await OwnDoctorAsync() is not { } doctor) return Forbid();

        var allowed = allowedFrom.ToList();
        var now = DateTime.Now;
        // Own doctor, right old status and a time that has not passed: checked and changed in one command.
        var changed = await db.Appointments
            .Where(a => a.Id == id && a.TimeSlot!.DoctorId == doctor.Id && allowed.Contains(a.Status) && a.TimeSlot.StartsAt > now)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, to));

        if (changed == 1)
        {
            await mailer.SendAsync(id, to == AppointmentStatus.Confirmed ? AppointmentEmail.Confirmed : AppointmentEmail.CancelledByClinic);
            TempData["Message"] = (to == AppointmentStatus.Confirmed ? t["Appointment confirmed."] : t["Appointment cancelled."]).Value;
        }
        else if (await db.Appointments.AnyAsync(a => a.Id == id && a.TimeSlot!.DoctorId == doctor.Id))
        {
            TempData["Error"] = t["The status of this appointment has already changed."].Value;
        }
        else
        {
            return NotFound(); // not this doctor's appointment, or it does not exist
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    private async Task<Doctor?> OwnDoctorAsync()
    {
        var id = await access.OwnDoctorIdAsync(User);
        return id is null ? null : await db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
    }
}
