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

// Doctors write prescriptions; the patient, the doctor and the admin read them.
// A prescription of someone else is answered with "not found", so its existence is not revealed.
[Authorize]
[AutoValidateAntiforgeryToken]
public class PrescriptionsController(ApplicationDbContext db, DoctorAccess access, IStringLocalizer<SharedResource> t) : Controller
{
    private const int SqliteUniqueError = 2067;

    // ---- the doctor writes or changes it ----

    [Authorize(Roles = AdminSetup.DoctorRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await OwnAppointmentAsync(id);
        if (appointment is null) return NotFound();
        if (CannotWriteYet(appointment) is { } reason) return Back(reason);

        return View(new PrescriptionEditViewModel
        {
            Appointment = appointment,
            Form = ToForm(appointment.Prescription),
            Exists = appointment.Prescription is not null,
        });
    }

    [HttpPost, ActionName("Edit")]
    [Authorize(Roles = AdminSetup.DoctorRole)]
    public async Task<IActionResult> EditPost(int id, PrescriptionForm form)
    {
        var appointment = await OwnAppointmentAsync(id);
        if (appointment is null) return NotFound();
        if (CannotWriteYet(appointment) is { } reason) return Back(reason);

        form.Items ??= [];
        if (form.Items.Count > Prescription.MaxMedicines) form.Items = form.Items.Take(Prescription.MaxMedicines).ToList();
        // Lines the doctor left empty are dropped; a line with details needs a medicine name.
        var lines = form.Items.Where(i => !i.IsEmpty).ToList();
        for (var i = 0; i < form.Items.Count; i++)
        {
            if (!form.Items[i].IsEmpty && string.IsNullOrWhiteSpace(form.Items[i].Medicine))
                ModelState.AddModelError($"Items[{i}].Medicine", t["Write the medicine name."].Value);
        }
        if (form.FollowUpDate is { } follow && follow.Date < appointment.TimeSlot!.StartsAt.Date)
            ModelState.AddModelError(nameof(form.FollowUpDate), t["The follow-up date cannot be before the visit."].Value);
        if (lines.Count == 0 && string.IsNullOrWhiteSpace(form.Diagnosis) && string.IsNullOrWhiteSpace(form.Advice) && string.IsNullOrWhiteSpace(form.Complaint))
            ModelState.AddModelError(string.Empty, t["Write at least a diagnosis, a medicine or some advice."].Value);

        if (!ModelState.IsValid)
        {
            return View(new PrescriptionEditViewModel { Appointment = appointment, Form = form, Exists = appointment.Prescription is not null });
        }

        var now = DateTime.Now;
        var prescription = appointment.Prescription;
        if (prescription is null)
        {
            prescription = new Prescription { AppointmentId = appointment.Id, WrittenAt = now };
            db.Prescriptions.Add(prescription);
        }
        else
        {
            db.RemoveRange(prescription.Items);
            prescription.Items = [];
        }

        prescription.Complaint = Clean(form.Complaint);
        prescription.Diagnosis = Clean(form.Diagnosis);
        prescription.Advice = Clean(form.Advice);
        prescription.FollowUpDate = form.FollowUpDate?.Date;
        prescription.UpdatedAt = now;
        var position = 0;
        foreach (var line in lines)
        {
            prescription.Items.Add(new PrescriptionItem
            {
                Position = position++,
                Medicine = line.Medicine!.Trim(),
                Dose = Clean(line.Dose),
                Frequency = Clean(line.Frequency),
                Duration = Clean(line.Duration),
                Instructions = Clean(line.Instructions),
            });
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: SqliteUniqueError })
        {
            // Two tabs saved a first prescription at the same moment: ask the doctor to open it again.
            TempData["Error"] = t["This prescription was just saved from another window. Open it again to change it."].Value;
            return RedirectToAction(nameof(Edit), new { id });
        }

        TempData["Message"] = t["Prescription saved."].Value;
        return RedirectToAction(nameof(Show), new { id });
    }

    // ---- reading and printing ----

    public async Task<IActionResult> Show(int id)
    {
        var appointment = await db.Appointments.AsNoTracking()
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .Include(a => a.Prescription!).ThenInclude(p => p.Items)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (appointment?.Prescription is null) return NotFound();

        var staff = false;
        if (User.IsInRole(AdminSetup.Role))
        {
            staff = true;
        }
        else if (User.IsInRole(AdminSetup.DoctorRole))
        {
            if (await access.OwnDoctorIdAsync(User) != appointment.TimeSlot!.DoctorId) return NotFound();
            staff = true;
        }
        else if (appointment.UserId is null || appointment.UserId != User.FindFirstValue(ClaimTypes.NameIdentifier))
        {
            return NotFound();
        }

        PatientProfile? profile = null;
        if (appointment.UserId is { } userId)
            profile = await db.PatientProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);

        appointment.Prescription.Items = appointment.Prescription.Items.OrderBy(i => i.Position).ToList();
        return View(new PrescriptionViewModel
        {
            Appointment = appointment,
            Prescription = appointment.Prescription,
            Doctor = appointment.TimeSlot!.Doctor!,
            Profile = profile,
            Staff = staff,
        });
    }

    // ---- helpers ----

    // The appointment, only if it belongs to the logged-in doctor.
    private async Task<Appointment?> OwnAppointmentAsync(int id)
    {
        var doctorId = await access.OwnDoctorIdAsync(User);
        if (doctorId is null) return null;
        return await db.Appointments
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .Include(a => a.Prescription!).ThenInclude(p => p.Items)
            .FirstOrDefaultAsync(a => a.Id == id && a.TimeSlot!.DoctorId == doctorId);
    }

    // A prescription is for a confirmed visit, from the day of the visit on.
    private string? CannotWriteYet(Appointment appointment)
    {
        if (appointment.Status != AppointmentStatus.Confirmed)
            return t["A prescription can be written only for a confirmed appointment."].Value;
        if (appointment.TimeSlot!.StartsAt.Date > DateTime.Today)
            return t["A prescription can be written from the day of the visit."].Value;
        return null;
    }

    private IActionResult Back(string message)
    {
        TempData["Error"] = message;
        return RedirectToAction("Appointments", "DoctorPortal");
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static PrescriptionForm ToForm(Prescription? p) => p is null
        ? new PrescriptionForm()
        : new PrescriptionForm
        {
            Complaint = p.Complaint, Diagnosis = p.Diagnosis, Advice = p.Advice, FollowUpDate = p.FollowUpDate,
            Items = p.Items.OrderBy(i => i.Position).Select(i => new PrescriptionItemForm
            {
                Medicine = i.Medicine, Dose = i.Dose, Frequency = i.Frequency, Duration = i.Duration, Instructions = i.Instructions,
            }).ToList(),
        };
}
