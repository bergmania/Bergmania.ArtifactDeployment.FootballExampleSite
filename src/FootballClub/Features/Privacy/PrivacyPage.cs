using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Privacy;

/// <summary>
/// Where a club's privacy page is. A club can pick a page of its own on its home node. Until it does, it shows the
/// standard text, which describes what the code does with personal data and so ships with it (Views/Partials/Privacy).
/// </summary>
public static class PrivacyPage
{
    public const string TemplateAlias = "privacyPage";

    public static string Title(string culture) => IsDanish(culture) ? "Privatliv" : "Privacy";

    /// <summary>The club's own privacy page in that culture, or null when it shows the standard text.</summary>
    public static IPublishedContent? Own(Home home, string culture) =>
        CanUse(home.PrivacyPage, home, culture) ? home.PrivacyPage : null;

    /// <summary>A page counts when it's below the club, so no club links to another's, and published in the culture.</summary>
    public static bool CanUse(IPublishedContent? page, IPublishedContent home, string culture) =>
        page is { TemplateId: > 0 }
        && page.Path.StartsWith(home.Path + ",", StringComparison.Ordinal)
        && page.IsPublished(culture);

    /// <summary>The path of the club's own page, or else of the standard text.</summary>
    public static string Url(Home home, string culture) =>
        Own(home, culture)?.Url(culture: culture, mode: UrlMode.Relative) ?? StandardUrl(home, culture);

    /// <summary>The standard text's path on the club's own hostname, "/privatliv/" or "/en/privacy/".</summary>
    public static string StandardUrl(Home home, string culture) =>
        $"{home.Url(culture: culture, mode: UrlMode.Relative).TrimEnd('/')}/{Segment(culture)}/";

    /// <summary>What links to the page say.</summary>
    public static string LinkText(Home home, string culture) =>
        Own(home, culture)?.Name(culture: culture) ?? Title(culture);

    /// <summary>True when <paramref name="route"/>, relative to the club's domain, is the page in that culture.</summary>
    public static bool IsMatch(string route, string? culture) =>
        culture is not null && string.Equals(route.Trim('/'), Segment(culture), StringComparison.OrdinalIgnoreCase);

    private static string Segment(string culture) => IsDanish(culture) ? "privatliv" : "privacy";

    private static bool IsDanish(string culture) => culture.StartsWith("da", StringComparison.OrdinalIgnoreCase);
}
