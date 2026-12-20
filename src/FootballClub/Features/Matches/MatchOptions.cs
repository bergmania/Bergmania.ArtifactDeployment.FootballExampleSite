namespace FootballClub.Features.Matches;

/// <summary>Settings for the match lists, from the "Matches" configuration section.</summary>
public sealed class MatchOptions
{
    public const string Section = "Matches";

    /// <summary>Matches per page on the fixtures and results pages.</summary>
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}
