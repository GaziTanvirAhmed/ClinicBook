using ClinicBook.Localization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBook.Controllers;

// The English / Bangla switch in the menu. The choice is kept in a cookie.
public class LanguageController : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Set(string lang, string? returnUrl)
    {
        if (!Lang.Supported.Contains(lang)) lang = Lang.English;

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(lang)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true, // a language choice is not tracking
                SameSite = SameSiteMode.Lax,
                HttpOnly = true,
            });

        // Only go back to a page of this site.
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "~/");
    }
}
