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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity sets up its own tables here

        // A doctor cannot have the same time twice.
        builder.Entity<TimeSlot>()
            .HasIndex(s => new { s.DoctorId, s.StartsAt })
            .IsUnique();

        builder.Entity<Appointment>(appointment =>
        {
            appointment.Property(a => a.PatientName).HasMaxLength(100);
            appointment.Property(a => a.Phone).HasMaxLength(11);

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
