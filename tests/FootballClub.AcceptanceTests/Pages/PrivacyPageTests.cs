using System.Net;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Pages;

/// <summary>The privacy page has no content node, so its address, tags and links are checked on their own.</summary>
public sealed class PrivacyPageTests
{
    [Test]
    [Arguments("/privatliv/", "/en/privacy/", "Privatliv", "dataansvarlig")]
    [Arguments("/en/privacy/", "/privatliv/", "Privacy", "data controller")]
    public async Task Get_PrivacyPage_IsItsOwnPageInTheLanguage(string path, string otherPath, string title, string text, CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).Contains($"<title>{title} | ");
        await Assert.That(body).Contains($"<h1>{title}</h1>");
        await Assert.That(body).Contains(text);
        await Assert.That(body).Contains($"<link rel=\"canonical\" href=\"{TestSettings.Url(path)}\"");
        await Assert.That(body).Contains($"<a href=\"{otherPath}\" hreflang=");
    }

    [Test]
    [Arguments("/privacy/")]
    [Arguments("/en/privatliv/")]
    [Arguments("/holdet/privatliv/")]
    public async Task Get_PrivacyPageOnAnotherPath_IsNotFound(string path, CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, _) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    [Arguments("/", "/privatliv/")]
    [Arguments("/bliv-medlem/", "/privatliv/")]
    [Arguments("/kontakt/", "/privatliv/")]
    [Arguments("/en/become-a-member/", "/en/privacy/")]
    [Arguments("/en/contact/", "/en/privacy/")]
    public async Task Get_Page_LinksToThePrivacyPage(string path, string privacyPath, CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(body).Contains($"href=\"{privacyPath}\"");
    }

    [Test]
    public async Task Get_SitemapXml_ListsThePrivacyPage(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/sitemap.xml", cancellationToken);

        await Assert.That(body).Contains($"<loc>{TestSettings.Url("/privatliv/")}</loc>");
        await Assert.That(body).Contains($"<loc>{TestSettings.Url("/en/privacy/")}</loc>");
    }
}
