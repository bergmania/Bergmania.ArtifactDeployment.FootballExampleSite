using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Privacy;

/// <summary>
/// The address and name of the privacy page. The text describes what the code does with personal data and is the
/// same for every club, so it ships with the code (Views/Partials/Privacy) and needs no content import.
/// </summary>
public static class PrivacyPage
{
    public const string TemplateAlias = "privacyPage";

    public static string Title(string culture) => IsDanish(culture) ? "Privatliv" : "Privacy";

    /// <summary>The page's path on the club's own hostname, "/privatliv/" or "/en/privacy/".</summary>
    public static string Url(Home home, string culture) =>
        $"{home.Url(culture: culture, mode: UrlMode.Relative).TrimEnd('/')}/{Segment(culture)}/";

    /// <summary>True when <paramref name="route"/>, relative to the club's domain, is the page in that culture.</summary>
    public static bool IsMatch(string route, string? culture) =>
        culture is not null && string.Equals(route.Trim('/'), Segment(culture), StringComparison.OrdinalIgnoreCase);

    private static string Segment(string culture) => IsDanish(culture) ? "privatliv" : "privacy";

    private static bool IsDanish(string culture) => culture.StartsWith("da", StringComparison.OrdinalIgnoreCase);
}
