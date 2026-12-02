using ClinicBook.Data;
using ClinicBook.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Services;

// Runs in the background while the app is running. Every few minutes it emails a
// reminder for each confirmed appointment that starts within the next day.
// Settings (optional): Reminders:HoursBefore (24) and Reminders:CheckEverySeconds (600).
public class ReminderService(IServiceScopeFactory scopes, IConfiguration config, ILogger<ReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var every = TimeSpan.FromSeconds(Math.Max(1, config.GetValue("Reminders:CheckEverySeconds", 600)));
        using var timer = new PeriodicTimer(every);
        do
        {
            try
            {
                await SendDueRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The reminder check failed. It will try again later.");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken token)
    {
        try
        {
            return await timer.WaitForNextTickAsync(token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task SendDueRemindersAsync(CancellationToken token)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var mailer = scope.ServiceProvider.GetRequiredService<AppointmentMailer>();

        var now = DateTime.Now;
        var until = now.AddHours(config.GetValue("Reminders:HoursBefore", 24));
        var due = await db.Appointments
            .Where(a => a.Status == AppointmentStatus.Confirmed && a.ReminderSentAt == null
                && a.TimeSlot!.StartsAt > now && a.TimeSlot.StartsAt <= until)
            .Select(a => a.Id)
            .ToListAsync(token);

        foreach (var id in due)
        {
            // Mark it first, in one database command. If the app ran twice,
            // only one copy could win, so nobody gets two reminders.
            var claimed = await db.Appointments
                .Where(a => a.Id == id && a.ReminderSentAt == null && a.Status == AppointmentStatus.Confirmed)
                .ExecuteUpdateAsync(set => set.SetProperty(a => a.ReminderSentAt, now), token);
            if (claimed != 1) continue;

            if (!await mailer.SendAsync(id, AppointmentEmail.Reminder))
            {
                // Sending failed: undo the mark, so the next check tries again.
                await db.Appointments.Where(a => a.Id == id)
                    .ExecuteUpdateAsync(set => set.SetProperty(a => a.ReminderSentAt, (DateTime?)null), token);
            }
        }
    }
}
