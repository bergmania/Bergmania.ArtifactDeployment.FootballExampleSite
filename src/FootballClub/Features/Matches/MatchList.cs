namespace FootballClub.Features.Matches;

/// <summary>A page of matches and how many there are in all.</summary>
public sealed record MatchList<T>(IReadOnlyList<T> Items, int Total);

/// <summary>Filtering, ordering and paging over the schedule's entries. Pure, so the rules live in one place.</summary>
public static class MatchQueries
{
    /// <summary>Matches not played yet and not kicked off, soonest first.</summary>
    public static MatchList<MatchEntry> Upcoming(IEnumerable<MatchEntry> entries, string? culture, DateTimeOffset now, int skip, int take) =>
        Page(entries.Where(e => e.IsPublishedIn(culture) && !e.Played && e.KickOff >= now).OrderBy(e => e.KickOff), skip, take);

    /// <summary>Matches with a result, latest first.</summary>
    public static MatchList<MatchEntry> Played(IEnumerable<MatchEntry> entries, string? culture, int skip, int take) =>
        Page(entries.Where(e => e.IsPublishedIn(culture) && e.Played).OrderByDescending(e => e.KickOff), skip, take);

    private static MatchList<MatchEntry> Page(IEnumerable<MatchEntry> ordered, int skip, int take)
    {
        List<MatchEntry> all = [.. ordered];
        return new MatchList<MatchEntry>([.. all.Skip(Math.Max(0, skip)).Take(Math.Max(0, take))], all.Count);
    }
}
