using ClinicBook.Localization;

namespace ClinicBook.Models;

public static class DisplayFormat
{
    // For example: Sun, 6 Dec 2026, 5:30 PM. In Bangla the day, month, digits and
    // time of day are in Bangla. Same on every computer.
    public static string ForDisplay(this DateTime time) => Lang.DateTime(time);
}
