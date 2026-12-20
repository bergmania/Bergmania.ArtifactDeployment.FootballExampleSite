using System.Net;
using System.Text.RegularExpressions;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Pages;

/// <summary>The fixtures and results pages show their matches a page at a time, from the page query string value.</summary>
public sealed partial class MatchListTests
{
    public static IEnumerable<Func<string>> ListPages() =>
        new[] { "/kampprogram/", "/resultater/", "/en/fixtures/", "/en/results/" }.Select(path => (Func<string>)(() => path));

    [Test]
    [MethodDataSource(nameof(ListPages))]
    public async Task Get_PagePastTheLast_IsNotFound(string path, CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync($"{path}?page=9999", cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(body).DoesNotContain("class=\"fc-pager\"");
    }

    [Test]
    [MethodDataSource(nameof(ListPages))]
    public async Task Get_PageThatIsNotANumber_ShowsTheFirstPage(string path, CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync($"{path}?page=abc", cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(CanonicalRegex().Match(body).Groups[1].Value).EndsWith(path);
    }

    /// <summary>The output cache must keep each page apart, or the first page cached answers for all of them.</summary>
    [Test]
    [MethodDataSource(nameof(ListPages))]
    public async Task Get_PagesInTurn_EachAnswersForItself(string path, CancellationToken cancellationToken)
    {
        string beyond = $"{path}?page=9998";

        (HttpResponseMessage first, _) = await Http.GetAsync(beyond, cancellationToken);
        (HttpResponseMessage plain, _) = await Http.GetAsync(path, cancellationToken);
        (HttpResponseMessage again, _) = await Http.GetAsync(beyond, cancellationToken);

        await Assert.That(first.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(plain.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(again.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// With more matches than fit on a page, the pager links the next page, which shows other matches and links back.
    /// The demo clubs fit on one page at the default 20; the Aspire run sets Matches__PageSize=3 to cover this.
    /// </summary>
    [Test]
    [MethodDataSource(nameof(ListPages))]
    public async Task Get_ListWithMorePages_NextPageShowsOtherMatches(string path, CancellationToken cancellationToken)
    {
        (_, string first) = await Http.GetAsync(path, cancellationToken);
        Match next = NextRegex().Match(first);
        if (!next.Success)
        {
            Skip.Test("The list fits on one page here.");
        }

        (HttpResponseMessage response, string second) = await Http.GetAsync(WebUtility.HtmlDecode(next.Groups[1].Value), cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(second).Contains("rel=\"prev\"");
        await Assert.That(MatchLinks(second).Intersect(MatchLinks(first))).IsEmpty();
        await Assert.That(CanonicalRegex().Match(second).Groups[1].Value).EndsWith("?page=2");
    }

    private static string[] MatchLinks(string body) =>
        [.. MatchLinkRegex().Matches(body).Select(m => m.Groups[1].Value)];

    [GeneratedRegex("<a href=\"([^\"]+)\" rel=\"next\"")]
    private static partial Regex NextRegex();

    [GeneratedRegex("href=\"(/(?:en/)?(?:kampprogram|fixtures)/[^/\"]+/)\"")]
    private static partial Regex MatchLinkRegex();

    [GeneratedRegex("<link rel=\"canonical\" href=\"([^\"]+)\"")]
    private static partial Regex CanonicalRegex();
}
