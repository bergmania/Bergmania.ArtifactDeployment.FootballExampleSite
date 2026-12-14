using System.Net;
using System.Text.RegularExpressions;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Clubs;

/// <summary>
/// Checks that the hostname decides which club a request gets, and that each club can carry its own colours.
/// </summary>
[SkipUnlessClubSiteSet]
public sealed partial class ClubSiteTests
{
    [Test]
    [Arguments("/")]
    [Arguments("/en/")]
    [Arguments("/nyheder/")]
    public async Task Get_ClubHost_ShowsThatClubNotTheMainSite(string path, CancellationToken cancellationToken)
    {
        (HttpStatusCode clubStatus, string clubBody) = await GetAsync(new Uri(TestSettings.ClubUrl!, path), cancellationToken);
        (_, string mainBody) = await GetAsync(TestSettings.Url(path), cancellationToken);

        await Assert.That(clubStatus).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(SiteName(clubBody)).IsNotEmpty();
        await Assert.That(SiteName(clubBody)).IsNotEqualTo(SiteName(mainBody));
    }

    [Test]
    public async Task Get_ClubHost_OverridesTheDefaultColours(CancellationToken cancellationToken)
    {
        (_, string clubBody) = await GetAsync(TestSettings.ClubUrl!, cancellationToken);

        await Assert.That(ColourOverride().IsMatch(clubBody)).IsTrue();
    }

    [Test]
    public async Task Get_MainSite_KeepsTheDefaultColours(CancellationToken cancellationToken)
    {
        (_, string mainBody) = await GetAsync(TestSettings.BaseUrl, cancellationToken);

        await Assert.That(ColourOverride().IsMatch(mainBody)).IsFalse();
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
}
