using ClinicBook.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<ClinicSettings> ClinicSettings => Set<ClinicSettings>();
    public DbSet<PatientProfile> PatientProfiles => Set<PatientProfile>();
    public DbSet<OffDay> OffDays => Set<OffDay>();

    // Free = in the future, no active appointment, and not on one of the doctor's days off.
    // Every place that shows or counts free times uses this, so they always agree.
    public IQueryable<TimeSlot> FreeSlots(DateTime now) => TimeSlots.Where(s => s.StartsAt > now
        && !s.Appointments.Any(a => a.Status != AppointmentStatus.Cancelled)
        && !OffDays.Any(o => o.DoctorId == s.DoctorId && s.StartsAt >= o.FromDate && s.StartsAt < o.ToDate.AddDays(1)));

    public Task<bool> IsOffDayAsync(int doctorId, DateTime time)
        => OffDays.AnyAsync(o => o.DoctorId == doctorId && time >= o.FromDate && time < o.ToDate.AddDays(1));

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity sets up its own tables here

        // A doctor cannot have the same time twice.
        builder.Entity<TimeSlot>()
            .HasIndex(s => new { s.DoctorId, s.StartsAt })
            .IsUnique();

        builder.Entity<Doctor>(doctor =>
        {
            // One login belongs to one doctor. A removed login leaves the doctor in place.
            doctor.HasOne<Microsoft.AspNetCore.Identity.IdentityUser>().WithMany().HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            doctor.HasIndex(d => d.UserId).IsUnique().HasFilter("\"UserId\" IS NOT NULL");
        });

        builder.Entity<OffDay>(off =>
        {
            off.Property(o => o.Reason).HasMaxLength(100);
            off.HasOne(o => o.Doctor).WithMany().HasForeignKey(o => o.DoctorId).OnDelete(DeleteBehavior.Cascade);
            off.HasIndex(o => new { o.DoctorId, o.FromDate });
        });

        builder.Entity<PatientProfile>(profile =>
        {
            profile.HasKey(p => p.UserId);
            profile.HasOne(p => p.User).WithOne().HasForeignKey<PatientProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            profile.Property(p => p.FullName).HasMaxLength(100);
            profile.Property(p => p.Phone).HasMaxLength(11);
            profile.Property(p => p.BloodGroup).HasMaxLength(3);
            profile.Property(p => p.Address).HasMaxLength(200);
            profile.Property(p => p.City).HasMaxLength(60);
            profile.Property(p => p.EmergencyContactName).HasMaxLength(100);
            profile.Property(p => p.EmergencyContactPhone).HasMaxLength(11);
            profile.Property(p => p.Allergies).HasMaxLength(500);
            profile.Property(p => p.MedicalNotes).HasMaxLength(1000);
        });

        builder.Entity<Appointment>(appointment =>
        {
            appointment.Property(a => a.PatientName).HasMaxLength(100);
            appointment.Property(a => a.Phone).HasMaxLength(11);
            appointment.Property(a => a.Language).HasMaxLength(2).HasDefaultValue("en");

            // Removing an account removes its appointments too.
            appointment.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // A slot with booking history cannot be deleted by accident.
            appointment.HasOne(a => a.TimeSlot)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.TimeSlotId)
                .OnDelete(DeleteBehavior.Restrict);

            // The database itself stops double booking: only one appointment
            // that is not cancelled may use a time slot.
            appointment.HasIndex(a => a.TimeSlotId)
                .IsUnique()
                .HasFilter($"\"Status\" <> {(int)AppointmentStatus.Cancelled}");
        });

        builder.Entity<Prescription>(prescription =>
        {
            prescription.Property(p => p.Complaint).HasMaxLength(1000);
            prescription.Property(p => p.Diagnosis).HasMaxLength(1000);
            prescription.Property(p => p.Advice).HasMaxLength(1000);

            // One prescription per appointment (this makes the AppointmentId index unique).
            // It goes away with its appointment.
            prescription.HasOne(p => p.Appointment).WithOne(a => a.Prescription)
                .HasForeignKey<Prescription>(p => p.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PrescriptionItem>(item =>
        {
            item.Property(i => i.Medicine).HasMaxLength(100);
            item.Property(i => i.Dose).HasMaxLength(50);
            item.Property(i => i.Frequency).HasMaxLength(50);
            item.Property(i => i.Duration).HasMaxLength(50);
            item.Property(i => i.Instructions).HasMaxLength(200);
            item.HasOne(i => i.Prescription).WithMany(p => p.Items)
                .HasForeignKey(i => i.PrescriptionId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
