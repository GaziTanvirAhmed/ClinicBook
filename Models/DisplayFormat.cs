using System.Globalization;

namespace ClinicBook.Models;

public static class DisplayFormat
{
    // For example: Sun, 6 Dec 2026, 5:30 PM (the same on every computer).
    public static string ForDisplay(this DateTime time)
        => time.ToString("ddd, d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);
}
