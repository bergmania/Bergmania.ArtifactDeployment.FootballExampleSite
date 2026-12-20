using System.Globalization;
using System.Text.RegularExpressions;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>
/// Turns a club's colours, set on its home node, into CSS custom properties that override the defaults in club.css.
/// Editors can pick any colour, so the theme adjusts them to keep text readable (WCAG 2.2 AA).
/// </summary>
public static partial class ClubTheme
{
    private const string Ink = "#0b1f33";
    private const string White = "#ffffff";
    private const string Chalk = "#f6f3ec";
    private const double TextContrast = 4.5;

    /// <summary>
    /// Returns the declarations for a <c>:root</c> rule, or null when the club uses the default colours.
    /// Only plain hex colours pass, so the value is safe to write into an inline style element.
    /// </summary>
    public static string? CssVariables(this Home home)
    {
        string? primary = Validated(home.Value<string>("primaryColor"));
        string? accent = Validated(home.Value<string>("accentColor"));
        if (primary is null && accent is null)
        {
            return null;
        }

        List<string> declarations = [];
        if (primary is not null)
        {
            // The primary colour is link text on the light page and the background of the chalk text in the pitch
            // sections, so darken it until chalk on it (and so white, and it on the light page) reaches 4.5:1.
            string pitch = DarkenUntilReadable(primary, Chalk);
            declarations.Add($"--pitch:{pitch}");
            declarations.Add($"--pitch-dark:color-mix(in srgb,{pitch} 70%,#000)");
        }

        if (accent is not null)
        {
            // The accent is a background for buttons and tags: keep the colour, pick the text colour that reads.
            declarations.Add($"--coral:{accent}");
            declarations.Add($"--coral-dark:color-mix(in srgb,{accent} 85%,#000)");
            declarations.Add($"--on-coral:{TextOn(accent)}");
        }

        return string.Join(";", declarations);
    }

    /// <summary>Ink or white, whichever has the higher contrast on <paramref name="background"/>.</summary>
    public static string TextOn(string background) =>
        Contrast(Ink, background) >= Contrast(White, background) ? Ink : White;

    /// <summary>Darkens <paramref name="colour"/> in small steps until <paramref name="text"/> on it reaches 4.5:1.</summary>
    public static string DarkenUntilReadable(string colour, string text)
    {
        (double r, double g, double b) = Rgb(colour);
        for (int step = 0; step < 50 && Contrast(text, Hex(r, g, b)) < TextContrast; step++)
        {
            r *= 0.95;
            g *= 0.95;
            b *= 0.95;
        }

        return Hex(r, g, b);
    }

    /// <summary>The WCAG contrast ratio between two hex colours, from 1 to 21.</summary>
    public static double Contrast(string a, string b)
    {
        double la = Luminance(a);
        double lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string hex)
    {
        (double r, double g, double b) = Rgb(hex);
        return (0.2126 * Channel(r)) + (0.7152 * Channel(g)) + (0.0722 * Channel(b));

        static double Channel(double value)
        {
            double c = value / 255;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }

    private static (double R, double G, double B) Rgb(string hex) =>
        (Parse(hex, 1), Parse(hex, 3), Parse(hex, 5));

    private static int Parse(string hex, int start) =>
        int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static string Hex(double r, double g, double b) =>
        string.Create(CultureInfo.InvariantCulture, $"#{(int)Math.Round(r):x2}{(int)Math.Round(g):x2}{(int)Math.Round(b):x2}");

    private static string? Validated(string? value) =>
        value is not null && HexColour().IsMatch(value) ? value.ToLowerInvariant() : null;

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColour();
}
