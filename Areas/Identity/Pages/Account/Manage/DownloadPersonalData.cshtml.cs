using System.Text.Json;
using ClinicBook.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Areas.Identity.Pages.Account.Manage;

// A JSON copy of everything the clinic keeps about the logged-in patient.
[Authorize]
public class DownloadPersonalDataModel(UserManager<IdentityUser> userManager, ApplicationDbContext db) : PageModel
{
    public IActionResult OnGet() => NotFound();

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return NotFound($"Unable to load user with ID '{userManager.GetUserId(User)}'.");

        var profile = await db.PatientProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == user.Id);
        var appointments = await db.Appointments.AsNoTracking()
            .Where(a => a.UserId == user.Id)
            .OrderBy(a => a.TimeSlot!.StartsAt)
            .Select(a => new
            {
                Doctor = a.TimeSlot!.Doctor!.Name,
                Time = a.TimeSlot.StartsAt,
                a.PatientName,
                a.Phone,
                Status = a.Status.ToString(),
            })
            .ToListAsync();

        var data = new
        {
            Account = new { user.Email, user.PhoneNumber },
            Profile = profile is null ? null : new
            {
                profile.FullName, profile.Phone, profile.DateOfBirth, Gender = profile.Gender?.ToString(),
                profile.BloodGroup, profile.Address, profile.City,
                profile.EmergencyContactName, profile.EmergencyContactPhone,
                profile.Allergies, profile.MedicalNotes,
            },
            Appointments = appointments,
        };

        Response.Headers.Append("Content-Disposition", "attachment; filename=MyData.json");
        return new FileContentResult(JsonSerializer.SerializeToUtf8Bytes(data, new JsonSerializerOptions { WriteIndented = true }), "application/json");
    }
}
