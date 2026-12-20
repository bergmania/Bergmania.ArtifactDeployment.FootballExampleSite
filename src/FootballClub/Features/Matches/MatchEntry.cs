namespace FootballClub.Features.Matches;

/// <summary>What the schedule keeps about one match: enough to sort, filter and page without loading it.</summary>
public sealed record MatchEntry(Guid Key, DateTimeOffset KickOff, bool Played, IReadOnlySet<string> Cultures)
{
    /// <summary>Whether the match is published in <paramref name="culture"/>, or in any culture when none is given.</summary>
    public bool IsPublishedIn(string? culture) =>
        string.IsNullOrEmpty(culture) ? Cultures.Count > 0 : Cultures.Contains(culture);
}
