using System.Globalization;
using Microsoft.Extensions.Localization;

namespace ClinicBook.Localization;

// Looks a text up in the Bangla dictionary. The English text itself is the key,
// so a text that is not in the dictionary is simply shown in English.
public class DictionaryLocalizer : IStringLocalizer
{
    public LocalizedString this[string name] => Find(name, null);

    public LocalizedString this[string name, params object[] arguments] => Find(name, arguments);

    private static LocalizedString Find(string name, object[]? arguments)
    {
        var found = false;
        var text = name;
        if (Lang.IsBangla && BanglaText.Words.TryGetValue(name, out var bangla))
        {
            text = bangla;
            found = true;
        }

        if (arguments is { Length: > 0 })
        {
            // Whole numbers get Bangla digits too.
            var args = arguments.Select(a => a is int or long ? (object)Lang.Num(Convert.ToInt64(a)) : a).ToArray();
            text = string.Format(CultureInfo.CurrentCulture, text, args);
        }

        return new LocalizedString(name, text, resourceNotFound: !found);
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        => BanglaText.Words.Select(w => new LocalizedString(w.Key, w.Value));
}

public class DictionaryLocalizer<T> : DictionaryLocalizer, IStringLocalizer<T>
{
}

public class DictionaryLocalizerFactory : IStringLocalizerFactory
{
    public IStringLocalizer Create(Type resourceSource) => new DictionaryLocalizer();

    public IStringLocalizer Create(string baseName, string location) => new DictionaryLocalizer();
}
