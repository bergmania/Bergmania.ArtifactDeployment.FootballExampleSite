using System.Text.RegularExpressions;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>
/// Turns a club's colours, set on its home node, into CSS custom properties that override the defaults in club.css.
/// </summary>
public static partial class ClubTheme
{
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
            declarations.Add($"--pitch:{primary}");
            declarations.Add($"--pitch-dark:color-mix(in srgb,{primary} 70%,#000)");
        }

        if (accent is not null)
        {
            declarations.Add($"--coral:{accent}");
            declarations.Add($"--coral-dark:color-mix(in srgb,{accent} 85%,#000)");
        }

        return string.Join(";", declarations);
    }

    private static string? Validated(string? value) =>
        value is not null && HexColour().IsMatch(value) ? value.ToLowerInvariant() : null;

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColour();
}
