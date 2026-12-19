namespace FootballClub.Features.FormEmails;

/// <summary>Output of <see cref="GetClubForFormEntryAction"/>.</summary>
public sealed class ClubForFormEntryOutput
{
    public string? ClubKey { get; init; }

    public string? ClubName { get; init; }

    /// <summary>The club's email from its home page.</summary>
    public string? Email { get; init; }
}
