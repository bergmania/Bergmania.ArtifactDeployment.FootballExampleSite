namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// Skips a test that needs a second club unless CLUB_SITE_URL is set.
/// </summary>
public sealed class SkipUnlessClubSiteSetAttribute() : SkipAttribute("Needs a second club; set CLUB_SITE_URL to run it.")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context) => Task.FromResult(TestSettings.ClubUrl is null);
}
