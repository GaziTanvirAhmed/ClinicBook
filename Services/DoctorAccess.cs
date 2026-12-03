using System.Security.Claims;
using ClinicBook.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Services;

// Who may work with which doctor's schedule: an admin with every doctor,
// a doctor only with their own. Checked on the server for every action.
public class DoctorAccess(ApplicationDbContext db)
{
    public static string? UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    // The doctor record of the logged-in doctor, or null.
    public async Task<int?> OwnDoctorIdAsync(ClaimsPrincipal user)
    {
        var userId = UserId(user);
        if (userId is null || !user.IsInRole(AdminSetup.DoctorRole)) return null;
        return await db.Doctors.AsNoTracking().Where(d => d.UserId == userId).Select(d => (int?)d.Id).FirstOrDefaultAsync();
    }

    public async Task<bool> MayManageAsync(ClaimsPrincipal user, int doctorId)
    {
        if (user.IsInRole(AdminSetup.Role)) return true;
        return await OwnDoctorIdAsync(user) == doctorId;
    }
}
