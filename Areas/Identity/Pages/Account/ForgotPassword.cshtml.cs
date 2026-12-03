using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using ClinicBook.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Areas.Identity.Pages.Account;

// Same steps as the default page, but the email is in the language of the visitor.
[AllowAnonymous]
public class ForgotPasswordModel(
    UserManager<IdentityUser> userManager,
    IEmailSender emailSender,
    IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = "";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var user = await userManager.FindByEmailAsync(Input.Email);
        // The answer is the same whether or not the account exists, so nobody can probe for accounts.
        if (user is null || !await userManager.IsEmailConfirmedAsync(user))
            return RedirectToPage("./ForgotPasswordConfirmation");

        var code = await userManager.GeneratePasswordResetTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUrl = Url.Page("/Account/ResetPassword", pageHandler: null,
            values: new { area = "Identity", code }, protocol: Request.Scheme);

        await emailSender.SendEmailAsync(Input.Email, t["Reset Password"],
            t["Please reset your password by <a href='{0}'>clicking here</a>.", HtmlEncoder.Default.Encode(callbackUrl!)]);

        return RedirectToPage("./ForgotPasswordConfirmation");
    }
}
