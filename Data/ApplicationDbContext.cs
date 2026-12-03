using ClinicBook.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ClinicSettings> ClinicSettings => Set<ClinicSettings>();
    public DbSet<PatientProfile> PatientProfiles => Set<PatientProfile>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity sets up its own tables here

        // A doctor cannot have the same time twice.
        builder.Entity<TimeSlot>()
            .HasIndex(s => new { s.DoctorId, s.StartsAt })
            .IsUnique();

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
    }
}
