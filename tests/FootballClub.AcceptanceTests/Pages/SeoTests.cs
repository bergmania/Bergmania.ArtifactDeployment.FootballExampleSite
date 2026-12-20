using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Pages;

public sealed partial class SeoTests
{
    [Test]
    public async Task Get_Home_SendsSecurityHeaders(CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, _) = await Http.GetAsync("/", cancellationToken);

        await Assert.That(Header(response, "X-Content-Type-Options")).IsEqualTo("nosniff");
        await Assert.That(Header(response, "Referrer-Policy")).IsEqualTo("strict-origin-when-cross-origin");
        await Assert.That(Header(response, "Content-Security-Policy")).Contains("frame-ancestors 'self'");
        await Assert.That(Header(response, "Permissions-Policy")).Contains("camera=()");
    }

    [Test]
    public async Task Get_RobotsTxt_PointsAtTheClubsSitemap(CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync("/robots.txt", cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).Contains("Disallow: /umbraco/");
        await Assert.That(body).Contains($"Sitemap: {TestSettings.Url("/sitemap.xml")}");
    }

    [Test]
    public async Task Get_SitemapXml_ListsThePagesOnThisHostInBothLanguages(CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync("/sitemap.xml", cancellationToken);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        string[] locations = XDocument.Parse(body).Descendants(ns + "loc").Select(l => l.Value).ToArray();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(locations).Contains(TestSettings.Url("/").ToString());
        await Assert.That(locations).Contains(TestSettings.Url("/en/").ToString());
        await Assert.That(locations).All(l => l.StartsWith(TestSettings.BaseUrl.ToString(), StringComparison.Ordinal));
    }

    [Test]
    [MethodDataSource(typeof(SitePages), nameof(SitePages.All))]
    public async Task Get_Page_HasCanonicalDescriptionAndPreview(string path, CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(CanonicalRegex().Match(body).Groups[1].Value).StartsWith(TestSettings.BaseUrl.ToString());
        await Assert.That(DescriptionRegex().Match(body).Groups[1].Value).IsNotEmpty();
        await Assert.That(body).Contains("property=\"og:title\"");
        await Assert.That(body).Contains("property=\"og:image\"");
        await Assert.That(body).Contains("hreflang=\"x-default\"");
    }

    [Test]
    [MethodDataSource(typeof(SitePages), nameof(SitePages.All))]
    public async Task Get_Page_InlinesTheStylesheet(string path, CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync(path, cancellationToken);

        await Assert.That(body).Contains(".fc-wrap");
        await Assert.That(body).DoesNotContain("/assets/css/club.css");
    }

    [Test]
    [MethodDataSource(typeof(SitePages), nameof(SitePages.All))]
    public async Task Get_Page_HasStructuredDataForTheClub(string path, CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync(path, cancellationToken);
        Match script = JsonLdRegex().Match(body);

        await Assert.That(script.Success).IsTrue();
        using System.Text.Json.JsonDocument json = System.Text.Json.JsonDocument.Parse(script.Groups[1].Value);
        string?[] types = json.RootElement.GetProperty("@graph").EnumerateArray().Select(g => g.GetProperty("@type").GetString()).ToArray();
        await Assert.That(types).Contains("SportsTeam");
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out IEnumerable<string>? values) ? string.Join(", ", values) : null;

    [GeneratedRegex("<script type=\"application/ld\\+json\">(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex JsonLdRegex();

    [GeneratedRegex("<link rel=\"canonical\" href=\"([^\"]+)\"")]
    private static partial Regex CanonicalRegex();

    [GeneratedRegex("<meta name=\"description\" content=\"([^\"]*)\"")]
    private static partial Regex DescriptionRegex();
}
