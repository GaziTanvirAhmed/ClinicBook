using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Localization;

public static class LocalizationSetup
{
    // Registers the dictionary localizer and the filters. Call it on the MVC builder.
    public static IMvcBuilder AddBangla(this IMvcBuilder mvc)
    {
        mvc.Services.AddSingleton<IStringLocalizerFactory, DictionaryLocalizerFactory>();
        mvc.Services.AddTransient(typeof(IStringLocalizer<>), typeof(DictionaryLocalizer<>));
        mvc.Services.AddSingleton<IStringLocalizer, DictionaryLocalizer>();

        mvc.AddMvcOptions(options =>
        {
            options.ModelMetadataDetailsProviders.Add(new DefaultValidationMessages());
            options.ModelMetadataDetailsProviders.Add(new LocalizedFieldNames());
            options.Filters.Add<TranslateModelErrors>();
        });
        // The texts of [Required], [Display] and so on are looked up in the dictionary too.
        mvc.AddDataAnnotationsLocalization(options =>
            options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));
        return mvc;
    }

    // English is the default. The choice of the visitor is kept in a cookie.
    public static void UseBangla(this WebApplication app)
    {
        var options = new RequestLocalizationOptions()
            .SetDefaultCulture(app.Configuration["Localization:DefaultLanguage"] is "bn" ? Lang.Bangla : Lang.English)
            .AddSupportedCultures(Lang.Supported)
            .AddSupportedUICultures(Lang.Supported);
        // Only the cookie decides. The browser's own language list is ignored on purpose.
        options.RequestCultureProviders = [new CookieRequestCultureProvider()];
        app.UseRequestLocalization(options);
    }
}

// A field without [Display] is named after its property, for example "Email". When the
// dictionary knows that word, the Bangla page uses it in labels and error messages.
public class LocalizedFieldNames : IDisplayMetadataProvider
{
    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        var name = context.Key.Name;
        if (name is null || context.DisplayMetadata.DisplayName is not null) return;
        if (BanglaText.Words.ContainsKey(name))
            context.DisplayMetadata.DisplayName = () => Lang.IsBangla ? BanglaText.Words[name] : name;
    }
}

// The built-in messages of the validation attributes have no name we can look up,
// so we write them down here. Then the dictionary can translate them.
public class DefaultValidationMessages : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (!string.IsNullOrEmpty(attribute.ErrorMessage) || !string.IsNullOrEmpty(attribute.ErrorMessageResourceName)) continue;

            attribute.ErrorMessage = attribute switch
            {
                RequiredAttribute => "The {0} field is required.",
                StringLengthAttribute { MinimumLength: > 0 } => "The {0} must be at least {2} and at most {1} characters long.",
                StringLengthAttribute => "The field {0} must be a string with a maximum length of {1}.",
                EmailAddressAttribute => "The {0} field is not a valid e-mail address.",
                RangeAttribute => "The field {0} must be between {1} and {2}.",
                _ => null,
            };
        }
    }
}

// Some messages are written by the Identity library, for example "Invalid login attempt."
// This looks them up in the dictionary just before the page is drawn.
public class TranslateModelErrors : IAsyncResultFilter
{
    public Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (Lang.IsBangla)
        {
            foreach (var entry in context.ModelState.Values)
            {
                if (!entry.Errors.Any(e => BanglaText.Words.ContainsKey(e.ErrorMessage))) continue;
                var messages = entry.Errors.Select(e => BanglaText.Words.GetValueOrDefault(e.ErrorMessage) ?? e.ErrorMessage).ToList();
                entry.Errors.Clear();
                foreach (var message in messages) entry.Errors.Add(message);
            }
        }
        return next();
    }
}

// The error texts of Identity (wrong password, email already used, weak password ...).
public class LocalizedIdentityErrors(IStringLocalizer<SharedResource> t) : IdentityErrorDescriber
{
    private IdentityError E(string code, string english, params object[] args)
        => new() { Code = code, Description = t[english, args] };

    public override IdentityError DefaultError() => E(nameof(DefaultError), "An unknown failure has occurred.");
    public override IdentityError PasswordMismatch() => E(nameof(PasswordMismatch), "Incorrect password.");
    public override IdentityError InvalidToken() => E(nameof(InvalidToken), "Invalid token.");
    public override IdentityError InvalidEmail(string? email) => E(nameof(InvalidEmail), "Email '{0}' is invalid.", email ?? "");
    public override IdentityError DuplicateEmail(string email) => E(nameof(DuplicateEmail), "Email '{0}' is already taken.", email);
    public override IdentityError DuplicateUserName(string userName) => E(nameof(DuplicateUserName), "Username '{0}' is already taken.", userName);
    public override IdentityError InvalidUserName(string? userName) => E(nameof(InvalidUserName), "Username '{0}' is invalid, can only contain letters or digits.", userName ?? "");
    public override IdentityError PasswordTooShort(int length) => E(nameof(PasswordTooShort), "Passwords must be at least {0} characters.", length);
    public override IdentityError PasswordRequiresNonAlphanumeric() => E(nameof(PasswordRequiresNonAlphanumeric), "Passwords must have at least one non alphanumeric character.");
    public override IdentityError PasswordRequiresDigit() => E(nameof(PasswordRequiresDigit), "Passwords must have at least one digit ('0'-'9').");
    public override IdentityError PasswordRequiresLower() => E(nameof(PasswordRequiresLower), "Passwords must have at least one lowercase ('a'-'z').");
    public override IdentityError PasswordRequiresUpper() => E(nameof(PasswordRequiresUpper), "Passwords must have at least one uppercase ('A'-'Z').");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => E(nameof(PasswordRequiresUniqueChars), "Passwords must use at least {0} different characters.", uniqueChars);
    public override IdentityError UserAlreadyHasPassword() => E(nameof(UserAlreadyHasPassword), "User already has a password set.");
}
