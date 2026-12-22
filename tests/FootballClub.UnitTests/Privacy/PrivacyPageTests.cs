using FootballClub.Features.Privacy;
using Umbraco.Cms.Core.Models.PublishedContent;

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

    [Test]
    [Arguments("-1,100,200", 5, "da-DK", true)]
    [Arguments("-1,100,150,200", 5, "da-DK", true)]
    [Arguments("-1,100,200", 5, "en-US", false)]
    [Arguments("-1,1001,200", 5, "da-DK", false)]
    [Arguments("-1,300,200", 5, "da-DK", false)]
    [Arguments("-1,100", 5, "da-DK", false)]
    [Arguments("-1,100,200", 0, "da-DK", false)]
    public async Task CanUse_PickedPage_MustBeAPublishedPageBelowTheClub(string path, int templateId, string culture, bool expected)
    {
        IPublishedContent page = Page(path, templateId);

        await Assert.That(PrivacyPage.CanUse(page, Page("-1,100", 5), culture)).IsEqualTo(expected);
    }

    [Test]
    public async Task CanUse_NothingPicked_IsFalse() =>
        await Assert.That(PrivacyPage.CanUse(null, Page("-1,100", 5), "da-DK")).IsFalse();

    // Published in Danish only.
    private static IPublishedContent Page(string path, int templateId) =>
        Fake<IPublishedContent>.Create((method, args) => method.Name switch
        {
            "get_Path" => path,
            "get_TemplateId" => templateId,
            "IsPublished" => args[0] is "da-DK",
            _ => null,
        });
}
