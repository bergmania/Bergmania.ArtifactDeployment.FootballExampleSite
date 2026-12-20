using FootballClub.Features.Matches;

namespace FootballClub.UnitTests.Matches;

public sealed class MatchQueriesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.FromHours(1));

    private static MatchEntry Entry(int days, bool played, params string[] cultures) =>
        new(Guid.NewGuid(), Now.AddDays(days), played, new HashSet<string>(cultures.Length == 0 ? ["da-DK", "en-US"] : cultures, StringComparer.OrdinalIgnoreCase));

    [Test]
    public async Task Upcoming_MixedMatches_ReturnsUnplayedFromNowSoonestFirst()
    {
        MatchEntry later = Entry(7, played: false);
        MatchEntry soon = Entry(1, played: false);
        MatchEntry past = Entry(-1, played: false);
        MatchEntry played = Entry(2, played: true);

        MatchList<MatchEntry> list = MatchQueries.Upcoming([later, past, played, soon], "da-DK", Now, 0, 10);

        await Assert.That(list.Items).IsEquivalentTo([soon, later], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(list.Total).IsEqualTo(2);
    }

    [Test]
    public async Task Played_MixedMatches_ReturnsResultsLatestFirst()
    {
        MatchEntry old = Entry(-14, played: true);
        MatchEntry recent = Entry(-2, played: true);
        MatchEntry upcoming = Entry(3, played: false);

        MatchList<MatchEntry> list = MatchQueries.Played([old, upcoming, recent], "da-DK", 0, 10);

        await Assert.That(list.Items).IsEquivalentTo([recent, old], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task Played_MatchNotPublishedInCulture_IsLeftOut()
    {
        MatchEntry both = Entry(-1, played: true);
        MatchEntry danishOnly = Entry(-2, played: true, "da-DK");

        MatchList<MatchEntry> list = MatchQueries.Played([both, danishOnly], "en-US", 0, 10);

        await Assert.That(list.Items).IsEquivalentTo([both]);
        await Assert.That(list.Total).IsEqualTo(1);
    }

    [Test]
    public async Task Played_SecondPage_SkipsTheFirstAndCountsAll()
    {
        List<MatchEntry> entries = [.. Enumerable.Range(1, 5).Select(i => Entry(-i, played: true))];

        MatchList<MatchEntry> list = MatchQueries.Played(entries, "da-DK", 2, 2);

        await Assert.That(list.Items).IsEquivalentTo([entries[2], entries[3]], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(list.Total).IsEqualTo(5);
    }

    [Test]
    public async Task Played_NegativeSkipOrTake_IsTreatedAsZero()
    {
        List<MatchEntry> entries = [Entry(-1, played: true), Entry(-2, played: true)];

        await Assert.That(MatchQueries.Played(entries, "da-DK", -5, 1).Items).IsEquivalentTo([entries[0]]);
        await Assert.That(MatchQueries.Played(entries, "da-DK", 0, -1).Items).IsEmpty();
    }
}
