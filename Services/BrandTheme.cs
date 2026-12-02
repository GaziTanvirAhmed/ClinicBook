using System.Globalization;
using System.Text.RegularExpressions;

namespace ClinicBook.Services;

// Turns the clinic's brand colour into the CSS that re-colours the site.
// The colour is written into the page, so it must be exactly "#rrggbb" and nothing else.
public static partial class BrandTheme
{
    public const string DefaultColor = "#0d6efd";

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexPattern();

    public static bool IsValid(string? color) => color is not null && HexPattern().IsMatch(color);

    // Anything that is not a clean colour becomes the default, so bad data cannot reach the CSS.
    public static string Normalize(string? color) => IsValid(color) ? color!.ToLowerInvariant() : DefaultColor;

    // WCAG contrast of white text on this colour. 4.5 is the usual goal; buttons use bold text, so 4 is accepted.
    public static bool ReadableWithWhiteText(string color) => ContrastWithWhite(color) >= 4.0;

    public static double ContrastWithWhite(string color)
    {
        var (r, g, b) = Parse(color);
        double Channel(int v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        var luminance = 0.2126 * Channel(r) + 0.7152 * Channel(g) + 0.0722 * Channel(b);
        return 1.05 / (luminance + 0.05);
    }

    // The CSS that goes into the page's <style> element.
    public static string Css(string? color)
    {
        var main = Normalize(color);
        var dark = Mix(main, (0, 0, 0), 0.18);
        var soft = Mix(main, (255, 255, 255), 0.88);
        return $$"""
            :root{--brand:{{main}};--brand-dark:{{dark}};--brand-soft:{{soft}};--bs-primary:{{main}};--bs-link-color:{{main}};--bs-link-hover-color:{{dark}}}
            .btn-primary{--bs-btn-bg:{{main}};--bs-btn-border-color:{{main}};--bs-btn-hover-bg:{{dark}};--bs-btn-hover-border-color:{{dark}};--bs-btn-active-bg:{{dark}};--bs-btn-active-border-color:{{dark}};--bs-btn-disabled-bg:{{main}};--bs-btn-disabled-border-color:{{main}}}
            .btn-outline-primary{--bs-btn-color:{{main}};--bs-btn-border-color:{{main}};--bs-btn-hover-bg:{{main}};--bs-btn-hover-border-color:{{main}};--bs-btn-active-bg:{{main}};--bs-btn-active-border-color:{{main}};--bs-btn-disabled-color:{{main}};--bs-btn-disabled-border-color:{{main}}}
            .text-primary{color:{{main}}!important}
            """;
    }

    private static (int R, int G, int B) Parse(string color) => (
        int.Parse(color.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(color.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(color.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    // amount = 0 gives the first colour, 1 gives the second.
    private static string Mix(string color, (int R, int G, int B) other, double amount)
    {
        var (r, g, b) = Parse(color);
        int Blend(int from, int to) => (int)Math.Round(from + (to - from) * amount);
        return $"#{Blend(r, other.R):x2}{Blend(g, other.G):x2}{Blend(b, other.B):x2}";
    }
}
