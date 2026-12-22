using Microsoft.AspNetCore.Html;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>
/// Read-side helpers used by the views. Everything here is derived from published content.
/// </summary>
public static class SiteExtensions
{
    public static Home Home(this IPublishedContent content) =>
        content.AncestorOrSelf<Home>() ?? throw new InvalidOperationException("Content is not below a Home node.");

    /// <summary>The menu's pages. The club's own privacy page has its own link in the footer, so it's left out.</summary>
    public static IEnumerable<IPublishedContent> NavigationItems(this Home home) =>
        home.Children()
            .Where(c => c.Key != home.PrivacyPage?.Key && c.IsVisible() && c.TemplateId > 0 && !c.Value<bool>("hideFromNavigation"));

    public static T? FirstChildOfType<T>(this Home home)
        where T : class, IPublishedContent =>
        home.Children().OfType<T>().FirstOrDefault();

    public static bool IsPlayed(this Match match) =>
        match.HasValue("homeScore") && match.HasValue("awayScore");

    /// <summary>
    /// Editors enter kick-off as Danish local time without a zone. This pins it to Europe/Copenhagen, so it compares
    /// correctly on a server running in UTC and reaches the browser with its offset.
    /// </summary>
    public static DateTimeOffset KickOffTime(this Match match) => InCopenhagen(match.KickOff);

    /// <summary>A zone-less Danish date and time, pinned to Europe/Copenhagen.</summary>
    public static DateTimeOffset InCopenhagen(DateTime value)
    {
        DateTime local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Copenhagen.GetUtcOffset(local));
    }

    private static readonly TimeZoneInfo Copenhagen =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Copenhagen", out TimeZoneInfo? zone) ? zone
        : TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time");

    /// <summary>
    /// Returns the dictionary key describing the outcome for the given club: Match.Win, Match.Loss or Match.Draw.
    /// </summary>
    public static string OutcomeKeyFor(this Match match, IPublishedContent? club)
    {
        if (club is null || match.HomeScore == match.AwayScore)
        {
            return "Match.Draw";
        }

        bool isHome = match.HomeTeam?.Key == club.Key;
        bool homeWon = match.HomeScore > match.AwayScore;
        return isHome == homeWon ? "Match.Win" : "Match.Loss";
    }

    public static string? LogoUrl(this IPublishedContent? club, bool small = false)
    {
        if (club is not Club c)
        {
            return null;
        }

        return LogoMedia(c, small).Webp(LogoWidth(small));
    }

    /// <summary>width and height attributes for the crest that <see cref="LogoUrl"/> returns.</summary>
    public static IHtmlContent LogoSize(this IPublishedContent? club, bool small = false) =>
        club is Club c ? LogoMedia(c, small).SizeAttributes(LogoWidth(small)) : HtmlString.Empty;

    // Crests show at up to 96px high (fc-crest--lg); twice that covers high-density screens.
    private static int LogoWidth(bool small) => small ? 96 : 240;

    private static IPublishedContent? LogoMedia(Club club, bool small) => (small ? club.SmallLogo : null) ?? club.Logo;

    /// <summary>
    /// The media file's URL with a cache buster that changes when the media item is saved, the same value
    /// <c>GetCropUrl</c> adds, so browsers and the CDN can keep the file for long without serving an old one.
    /// </summary>
    public static string? VersionedUrl(this IPublishedContent? media) =>
        media?.Url() is { Length: > 0 } url ? $"{url}?v={media.UpdateDate.ToFileTimeUtc():x}" : null;

    public static int Age(this Player player, DateTimeOffset now)
    {
        DateTime born = player.DateOfBirth;
        int age = now.Year - born.Year;
        return born.Date > now.Date.AddYears(-age) ? age - 1 : age;
    }
}
