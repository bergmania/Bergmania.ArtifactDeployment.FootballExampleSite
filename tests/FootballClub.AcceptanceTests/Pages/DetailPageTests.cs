using System.Net;
using System.Text.RegularExpressions;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Pages;

/// <summary>
/// The pages behind the lists (a player, a news article, a match) are reached from their list page, so these tests
/// follow the first link instead of knowing the content.
/// </summary>
public sealed partial class DetailPageTests
{
    public static IEnumerable<Func<(string List, string Prefix)>> Lists() =>
        new (string, string)[]
        {
            ("/holdet/", "/holdet/"), ("/nyheder/", "/nyheder/"), ("/resultater/", "/kampprogram/"), ("/kampprogram/", "/kampprogram/"),
            ("/en/team/", "/en/team/"), ("/en/news/", "/en/news/"), ("/en/results/", "/en/fixtures/"), ("/en/fixtures/", "/en/fixtures/"),
        }.Select(pair => (Func<(string, string)>)(() => pair));

    [Test]
    [MethodDataSource(nameof(Lists))]
    public async Task Get_FirstItemOfList_RendersInTheSiteLayout(string list, string prefix, CancellationToken cancellationToken)
    {
        (_, string listBody) = await Http.GetAsync(list, cancellationToken);
        string? detail = LinkRegex().Matches(listBody)
            .Select(m => m.Groups[1].Value)
            .FirstOrDefault(href => href.StartsWith(prefix, StringComparison.Ordinal) && href.Length > prefix.Length);
        await Assert.That(detail).IsNotNull();

        (HttpResponseMessage response, string body) = await Http.GetAsync(detail!, cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).Contains("<main");
        await Assert.That(H1Regex().IsMatch(body)).IsTrue();
        await Assert.That(body).Contains("rel=\"canonical\"");
        await Assert.That(body).DoesNotContain("@Model");
    }

    [GeneratedRegex("href=\"(/[^\"#?]+/)\"")]
    private static partial Regex LinkRegex();

    [GeneratedRegex("<h1[\\s>]")]
    private static partial Regex H1Regex();
}
