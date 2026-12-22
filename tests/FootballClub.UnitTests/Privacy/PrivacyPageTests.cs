using FootballClub.Features.Privacy;

namespace FootballClub.UnitTests.Privacy;

public sealed class PrivacyPageTests
{
    [Test]
    [Arguments("/privatliv", "da-DK", true)]
    [Arguments("/privatliv/", "da-DK", true)]
    [Arguments("/Privacy", "en-US", true)]
    [Arguments("/privacy", "da-DK", false)]
    [Arguments("/privatliv", "en-US", false)]
    [Arguments("/holdet/privatliv", "da-DK", false)]
    [Arguments("/", "da-DK", false)]
    [Arguments("/privatliv", null, false)]
    public async Task IsMatch_RouteInCulture_MatchesOnlyThatLanguagesPath(string route, string? culture, bool expected) =>
        await Assert.That(PrivacyPage.IsMatch(route, culture)).IsEqualTo(expected);
}
