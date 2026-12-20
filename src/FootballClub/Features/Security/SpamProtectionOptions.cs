namespace FootballClub.Features.Security;

/// <summary>Limits on what one visitor (one IP address) may post, from the "SpamProtection" configuration section.</summary>
public sealed class SpamProtectionOptions
{
    public const string Section = "SpamProtection";

    /// <summary>Front-end form posts (log in, sign up, join, contact, newsletter) per IP address per minute.</summary>
    public int PostsPerMinute { get; init; } = 60;

    /// <summary>New member accounts per IP address per hour.</summary>
    public int SignUpsPerHour { get; init; } = 20;
}
