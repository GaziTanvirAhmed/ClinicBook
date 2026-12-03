using ClinicBook.Data;
using ClinicBook.Localization;
using ClinicBook.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Areas.Identity.Pages.Account.Manage;

// "My details": the patient's own profile.
[Authorize]
public class IndexModel(UserManager<IdentityUser> userManager, ApplicationDbContext db, IStringLocalizer<SharedResource> t) : PageModel
{
    [TempData]
    public string? StatusMessage { get; set; }

    [BindProperty]
    public PatientProfileForm Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return NotFound($"Unable to load user with ID '{userManager.GetUserId(User)}'.");

        var profile = await db.PatientProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == user.Id);
        Input = PatientProfileForm.From(profile);
        if (profile is null) Input.Phone = user.PhoneNumber ?? "";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return NotFound($"Unable to load user with ID '{userManager.GetUserId(User)}'.");

        foreach (var (field, message) in Input.ExtraErrors(DateOnly.FromDateTime(DateTime.Today)))
            ModelState.AddModelError($"Input.{field}", t[message]);
        if (!ModelState.IsValid) return Page();

        // The user id comes from the login, never from the form.
        var profile = await db.PatientProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        if (profile is null)
        {
            profile = new PatientProfile { UserId = user.Id };
            db.PatientProfiles.Add(profile);
        }
        Input.CopyTo(profile);
        await db.SaveChangesAsync();

        if (user.PhoneNumber != Input.Phone) await userManager.SetPhoneNumberAsync(user, Input.Phone);

        StatusMessage = "Your details were saved.";
        return RedirectToPage();
    }
}
