using Microsoft.AspNetCore.Identity;

namespace ClinicBook.Data;

// Creates the Admin role and, once, the first admin account.
// The email and password come from "user secrets", never from the source code.
public static class AdminSetup
{
    public const string Role = "Admin";
    public const string DoctorRole = "Doctor";

    public static async Task EnsureAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(Role))
        {
            Check(await roles.CreateAsync(new IdentityRole(Role)));
        }

        if (!await roles.RoleExistsAsync(DoctorRole))
        {
            Check(await roles.CreateAsync(new IdentityRole(DoctorRole)));
        }

        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No admin account set up. Set Admin:Email and Admin:Password with 'dotnet user-secrets'.");
            return;
        }

        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Never promote an account that somebody else may have registered with this email.
            if (!await users.IsInRoleAsync(existing, Role))
            {
                logger.LogWarning("An account with the admin email already exists and is not an admin. It was left unchanged.");
            }
            return;
        }

        var admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var created = await users.CreateAsync(admin, password);
        if (!created.Succeeded)
        {
            logger.LogError("Could not create the admin account: {Errors}", string.Join(" ", created.Errors.Select(e => e.Description)));
            return;
        }

        Check(await users.AddToRoleAsync(admin, Role));
        logger.LogInformation("Admin account created.");
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
