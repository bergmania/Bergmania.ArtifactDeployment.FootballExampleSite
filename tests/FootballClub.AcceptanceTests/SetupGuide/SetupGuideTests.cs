using System.Net;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.SetupGuide;

/// <summary>
/// An address that no club has as a hostname shows the setup guide and never one of the clubs, while the
/// backoffice and the site's files still work there. These run as the smoke test on the live slot too.
/// </summary>
[SkipUnlessNoClubSiteSet]
public sealed class SetupGuideTests
{
    private const string GuideTitle = "<title>No club on this address</title>";

    [Test]
    public async Task Get_Home_ShowsTheSetupGuide(CancellationToken cancellationToken)
    {
        (HttpStatusCode status, string body) = await GetAsync("/", cancellationToken);

        await Assert.That(status).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).Contains(GuideTitle);
    }

    [Test]
    [Arguments("/nyheder/")]
    [Arguments("/en/")]
    [Arguments("/en/news/")]
    [Arguments("/findes-ikke/")]
    public async Task Get_AnyOtherPath_Returns404WithTheSetupGuide(string path, CancellationToken cancellationToken)
    {
        (HttpStatusCode status, string body) = await GetAsync(path, cancellationToken);

        await Assert.That(status).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(body).Contains(GuideTitle);
    }

    [Test]
    [Arguments("/")]
    [Arguments("/nyheder/")]
    public async Task Get_Page_ShowsNoClub(string path, CancellationToken cancellationToken)
    {
        (_, string body) = await GetAsync(path, cancellationToken);

        await Assert.That(body).DoesNotContain("/media/");
        await Assert.That(body).DoesNotContain("fc-wrap");
    }

    [Test]
    public async Task Get_Backoffice_IsServed(CancellationToken cancellationToken)
    {
        (HttpStatusCode status, string body) = await GetAsync("/umbraco", cancellationToken);

        await Assert.That(status).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).Contains("<title>Umbraco");
    }

    [Test]
    public async Task Get_StaticAsset_IsServed(CancellationToken cancellationToken)
    {
        (HttpStatusCode status, _) = await GetAsync("/assets/css/club.css", cancellationToken);

        await Assert.That(status).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Get_RobotsTxt_DisallowsEverything(CancellationToken cancellationToken)
    {
        (HttpStatusCode status, string body) = await GetAsync("/robots.txt", cancellationToken);

        await Assert.That(status).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).Contains("Disallow: /\n");
    }

    [Test]
    public async Task Get_SitemapXml_IsNotFound(CancellationToken cancellationToken)
    {
        (HttpStatusCode status, _) = await GetAsync("/sitemap.xml", cancellationToken);

        await Assert.That(status).IsEqualTo(HttpStatusCode.NotFound);
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(string path, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await Http.Client.GetAsync(new Uri(TestSettings.NoClubUrl!, path), cancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
