using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Services;

public enum RescheduleResult
{
    Moved,
    NotFound,       // no such appointment (or it is not the patient's own)
    CannotChange,   // cancelled, or the time has passed
    TimeUnavailable // the new time is taken, passed, on a day off, or belongs to another doctor
}

// Moves an appointment to another free time of the same doctor.
// The appointment keeps its id, so the patient's history stays in one place.
public class AppointmentRescheduler(ApplicationDbContext db, AppointmentMailer mailer)
{
    private const int SqliteUniqueError = 2067;

    // onlyUserId: set for a patient, so nobody can move someone else's appointment.
    // A patient's change has to be confirmed again by the clinic; the clinic's own change keeps the status.
    public async Task<RescheduleResult> MoveAsync(int appointmentId, int newSlotId, string? onlyUserId)
    {
        var now = DateTime.Now;
        var appointment = await db.Appointments.AsNoTracking().Include(a => a.TimeSlot)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && (onlyUserId == null || a.UserId == onlyUserId));
        if (appointment is null) return RescheduleResult.NotFound;
        if (appointment.Status == AppointmentStatus.Cancelled || appointment.TimeSlot!.StartsAt <= now) return RescheduleResult.CannotChange;

        var oldSlotId = appointment.TimeSlotId;
        var doctorId = appointment.TimeSlot.DoctorId;
        if (newSlotId == oldSlotId || !await db.FreeSlots(now).AnyAsync(s => s.Id == newSlotId && s.DoctorId == doctorId))
        {
            return RescheduleResult.TimeUnavailable;
        }

        var byPatient = onlyUserId is not null;
        int changed;
        try
        {
            // Checked and changed in one command. The unique index on the new time lets only one person in.
            changed = await db.Appointments
                .Where(a => a.Id == appointmentId && a.TimeSlotId == oldSlotId && a.Status != AppointmentStatus.Cancelled)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(a => a.TimeSlotId, newSlotId)
                    .SetProperty(a => a.ReminderSentAt, (DateTime?)null)
                    .SetProperty(a => a.Status, a => byPatient && a.Status == AppointmentStatus.Confirmed ? AppointmentStatus.Pending : a.Status));
        }
        catch (Exception ex) when (ex is SqliteException { SqliteExtendedErrorCode: SqliteUniqueError }
            || ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueError })
        {
            return RescheduleResult.TimeUnavailable;
        }

        if (changed != 1) return RescheduleResult.CannotChange;

        await mailer.SendAsync(appointmentId, byPatient ? AppointmentEmail.RescheduledByPatient : AppointmentEmail.RescheduledByClinic);
        return RescheduleResult.Moved;
    }

    // The free times of the same doctor that this appointment could move to.
    public async Task<RescheduleViewModel?> BuildAsync(int appointmentId, string? onlyUserId)
    {
        var now = DateTime.Now;
        var appointment = await db.Appointments.AsNoTracking()
            .Include(a => a.TimeSlot!).ThenInclude(s => s.Doctor)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && (onlyUserId == null || a.UserId == onlyUserId));
        if (appointment is null) return null;

        var slots = await db.FreeSlots(now).AsNoTracking()
            .Where(s => s.DoctorId == appointment.TimeSlot!.DoctorId)
            .OrderBy(s => s.StartsAt).Take(60).ToListAsync();
        return new RescheduleViewModel { Appointment = appointment, Slots = slots };
    }
}
