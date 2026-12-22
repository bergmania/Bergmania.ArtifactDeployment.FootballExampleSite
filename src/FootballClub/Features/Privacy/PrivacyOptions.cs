namespace FootballClub.Features.Privacy;

/// <summary>Who answers for the personal data on this install. Without them the page names the club and its email.</summary>
public sealed class PrivacyOptions
{
    public const string SectionName = "Privacy";

    public string? Controller { get; init; }

    public string? ContactEmail { get; init; }
}
