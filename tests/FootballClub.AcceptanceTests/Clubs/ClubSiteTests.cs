using System.Net;
using System.Text.RegularExpressions;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Clubs;

/// <summary>
/// Checks that the hostname decides which club a request gets, and that every club, the one under SITE_URL and
/// the one under CLUB_SITE_URL alike, carries its own colours and no other club's media.
/// </summary>
[SkipUnlessClubSiteSet]
public sealed partial class ClubSiteTests
{
    public static IEnumerable<Func<Uri>> Clubs() => [() => TestSettings.BaseUrl, () => TestSettings.ClubUrl!];

    [Test]
    [Arguments("/")]
    [Arguments("/en/")]
    [Arguments("/nyheder/")]
    public async Task Get_TwoClubHosts_ShowTwoDifferentClubs(string path, CancellationToken cancellationToken)
    {
        (HttpStatusCode clubStatus, string clubBody) = await GetAsync(new Uri(TestSettings.ClubUrl!, path), cancellationToken);
        (HttpStatusCode siteStatus, string siteBody) = await GetAsync(TestSettings.Url(path), cancellationToken);

        await Assert.That(clubStatus).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(siteStatus).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(SiteName(clubBody)).IsNotEmpty();
        await Assert.That(SiteName(clubBody)).IsNotEqualTo(SiteName(siteBody));
    }

    [Test]
    [MethodDataSource(nameof(Clubs))]
    public async Task Get_ClubHost_SetsItsOwnColours(Uri club, CancellationToken cancellationToken)
    {
        (_, string body) = await GetAsync(club, cancellationToken);

        await Assert.That(ColourOverride().IsMatch(body)).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Clubs))]
    public async Task Get_ClubHost_ShowsNoOtherClubsImages(Uri club, CancellationToken cancellationToken)
    {
        (_, string body) = await GetAsync(club, cancellationToken);
        string ownFolder = $"/media/club-media/{club.Host.Split('.')[0]}/";
        string[] clubMedia = ClubMediaRegex().Matches(body).Select(m => m.Value).Distinct().ToArray();

        await Assert.That(clubMedia.All(path => path.StartsWith(ownFolder, StringComparison.Ordinal))).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Clubs))]
    public async Task Get_ClubHost_ServesItsImages(Uri club, CancellationToken cancellationToken)
    {
        (_, string body) = await GetAsync(club, cancellationToken);
        string? image = MediaRegex().Match(body) is { Success: true } match ? match.Value : null;

        await Assert.That(image).IsNotNull();
        using HttpResponseMessage response = await Http.Client.GetAsync(new Uri(club, image), cancellationToken);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(Uri url, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await Http.Client.GetAsync(url, cancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
    }

    /// <summary>The part of the title after "|" on sub pages, or before the dash on the home page.</summary>
    private static string SiteName(string body)
    {
        string title = WebUtility.HtmlDecode(TitleRegex().Match(body).Groups[1].Value).Trim();
        int bar = title.LastIndexOf('|');
        return (bar >= 0 ? title[(bar + 1)..] : title.Split('–')[0]).Trim();
    }

    [GeneratedRegex("<title>([^<]*)</title>")]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"<style>:root\{--pitch:#[0-9a-f]{6}")]
    private static partial Regex ColourOverride();

    [GeneratedRegex(@"/media/club-media/[a-z0-9-]+/[^""'?)\s]+")]
    private static partial Regex ClubMediaRegex();

    [GeneratedRegex(@"/media/[^""'?)\s]+\.(?:jpg|jpeg|png|webp|svg)")]
    private static partial Regex MediaRegex();
}
