using System.Globalization;
using System.Text;

namespace ClinicBook.Localization;

// Small helpers for the language the current request uses.
public static class Lang
{
    public const string English = "en";
    public const string Bangla = "bn";

    public static readonly string[] Supported = [English, Bangla];

    public static bool IsBangla => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == Bangla;

    public static string Current => IsBangla ? Bangla : English;

    // Switches the language for a block of code, for example to write an email in the
    // patient's language. The old language comes back when the block ends.
    public static IDisposable Use(string? lang)
    {
        var old = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(lang == Bangla ? Bangla : English);
        return new Restore(old);
    }

    private sealed class Restore(CultureInfo old) : IDisposable
    {
        public void Dispose() => CultureInfo.CurrentUICulture = old;
    }

    private const string BanglaDigits = "০১২৩৪৫৬৭৮৯";

    // 1250 -> "১২৫০" in Bangla, "1250" in English.
    public static string Num(long value) => Digits(value.ToString(CultureInfo.InvariantCulture));

    // Changes the 0-9 in a text to Bangla digits when the page is in Bangla.
    public static string Digits(string text)
    {
        if (!IsBangla) return text;
        var sb = new StringBuilder(text.Length);
        foreach (var c in text) sb.Append(c is >= '0' and <= '9' ? BanglaDigits[c - '0'] : c);
        return sb.ToString();
    }

    private static readonly string[] BanglaDays = ["রবি", "সোম", "মঙ্গল", "বুধ", "বৃহস্পতি", "শুক্র", "শনি"];
    private static readonly string[] BanglaDaysFull = ["রবিবার", "সোমবার", "মঙ্গলবার", "বুধবার", "বৃহস্পতিবার", "শুক্রবার", "শনিবার"];
    private static readonly string[] BanglaMonths = ["জানুয়ারি", "ফেব্রুয়ারি", "মার্চ", "এপ্রিল", "মে", "জুন", "জুলাই", "আগস্ট", "সেপ্টেম্বর", "অক্টোবর", "নভেম্বর", "ডিসেম্বর"];

    // The word before the time, like "বিকাল ৫:৩০".
    private static string PartOfDay(int hour) => hour switch
    {
        < 4 => "রাত",
        < 6 => "ভোর",
        < 12 => "সকাল",
        < 16 => "দুপুর",
        < 18 => "বিকাল",
        < 20 => "সন্ধ্যা",
        _ => "রাত",
    };

    // Sun, 6 Dec 2026, 5:30 PM   |   রবি, ৬ ডিসেম্বর ২০২৬, বিকাল ৫:৩০
    public static string DateTime(DateTime t) => IsBangla
        ? $"{BanglaDays[(int)t.DayOfWeek]}, {Digits(t.Day.ToString())} {BanglaMonths[t.Month - 1]} {Digits(t.Year.ToString())}, {Time(t)}"
        : t.ToString("ddd, d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);

    // 5:30 PM   |   বিকাল ৫:৩০
    public static string Time(DateTime t)
    {
        if (!IsBangla) return t.ToString("h:mm tt", CultureInfo.InvariantCulture);
        var hour12 = t.Hour % 12 == 0 ? 12 : t.Hour % 12;
        return $"{PartOfDay(t.Hour)} {Digits($"{hour12}:{t.Minute:00}")}";
    }

    // Saturday, 5 December   |   শনিবার, ৫ ডিসেম্বর
    public static string DayHeading(DateTime t) => IsBangla
        ? $"{BanglaDaysFull[(int)t.DayOfWeek]}, {Digits(t.Day.ToString())} {BanglaMonths[t.Month - 1]}"
        : t.ToString("dddd, d MMMM", CultureInfo.InvariantCulture);

    // Saturday, 5 December 2026   |   শনিবার, ৫ ডিসেম্বর ২০২৬
    public static string LongDate(DateTime t) => IsBangla
        ? $"{DayHeading(t)} {Digits(t.Year.ToString())}"
        : t.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);

    // Sat 5 Dec   |   শনি ৫ ডিসেম্বর
    public static string ShortDay(DateTime t) => IsBangla
        ? $"{BanglaDays[(int)t.DayOfWeek]} {Digits(t.Day.ToString())} {BanglaMonths[t.Month - 1]}"
        : t.ToString("ddd d MMM", CultureInfo.InvariantCulture);

    // 17 May 1990   |   ১৭ মে ১৯৯০
    public static string Date(DateOnly d) => IsBangla
        ? $"{Digits(d.Day.ToString())} {BanglaMonths[d.Month - 1]} {Digits(d.Year.ToString())}"
        : d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
