using System.Net;
using System.Text.RegularExpressions;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Pages;

public sealed partial class PageResponseTests
{
    [Test]
    [MethodDataSource(typeof(SitePages), nameof(SitePages.All))]
    public async Task Get_Page_ReturnsHtmlWithTitleAndMain(string path, CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("text/html");
        await Assert.That(body).Contains("<main id=\"main\">");
        await Assert.That(TitleRegex().Match(body).Groups[1].Value.Trim()).IsNotEmpty();
    }

    [Test]
    [MethodDataSource(typeof(SitePages), nameof(SitePages.All))]
    public async Task Get_Page_HasNoTemplateLeftovers(string path, CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(body).DoesNotContain("class=\"tg-");
        await Assert.That(body).DoesNotContain("font-awesome");
        await Assert.That(body).DoesNotContain("templatespoint");
        await Assert.That(body).DoesNotContain("jquery");
    }

    [Test]
    [MethodDataSource(typeof(SitePages), nameof(SitePages.All))]
    public async Task Get_Page_LinksBothLanguageVersions(string path, CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(body).Contains("hreflang=\"da-DK\"");
        await Assert.That(body).Contains("hreflang=\"en-US\"");
    }

    [Test]
    [MethodDataSource(typeof(SitePages), nameof(SitePages.All))]
    public async Task Get_Page_LinksLanguageVersionsOnTheSameHost(string path, CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync(path, cancellationToken);

        // A club has several hostnames per language; the links must stay on the one the visitor uses.
        string origin = TestSettings.BaseUrl.GetLeftPart(UriPartial.Authority);
        foreach (Match link in HreflangHref().Matches(body))
        {
            string href = link.Groups["href"].Value;
            await Assert.That(href.StartsWith('/') || href.StartsWith(origin + "/", StringComparison.OrdinalIgnoreCase)).IsTrue()
                .Because($"{href} should be on {origin}");
        }
    }

    [GeneratedRegex("""<(?:a|link)\b[^>]*?(?:href="(?<href>[^"]*)"[^>]*?hreflang=|hreflang="[^"]*"[^>]*?href="(?<href>[^"]*)")""")]
    private static partial Regex HreflangHref();

    [Test]
    public async Task Get_UnknownPage_ReturnsNotFoundWithSiteLayout(CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync("/findes-ikke-" + Guid.NewGuid().ToString("N"), cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(body).Contains("class=\"fc-header\"");
        await Assert.That(body).Contains("fc-error\"");
    }

    /// <summary>
    /// The menu, close and skip-link labels come from dictionary items. Empty labels mean the environment's
    /// dictionary has not been imported from uSync yet.
    /// </summary>
    [Test]
    public async Task Get_Home_HasDictionaryLabels(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/", cancellationToken);

        await Assert.That(body).DoesNotContain("aria-label=\"\"");
        await Assert.That(body).DoesNotContain("href=\"#main\"></a>");
    }

    [Test]
    public async Task Get_Home_VideoUsesPrivacyEnhancedEmbed(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/", cancellationToken);

        foreach (Match match in DataVideoRegex().Matches(body))
        {
            await Assert.That(match.Groups[1].Value).StartsWith("https://www.youtube-nocookie.com/embed/").Or.StartsWith("https://player.vimeo.com/video/");
        }
    }

    [GeneratedRegex("<title>(.*?)</title>", RegexOptions.Singleline)]
    private static partial Regex TitleRegex();

    [GeneratedRegex("data-video=\"([^\"]*)\"")]
    private static partial Regex DataVideoRegex();
}
