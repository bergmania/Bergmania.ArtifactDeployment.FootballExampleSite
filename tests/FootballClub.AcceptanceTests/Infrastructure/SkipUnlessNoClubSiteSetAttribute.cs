namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// Skips a test that needs an address without a club unless NO_CLUB_SITE_URL is set.
/// </summary>
public sealed class SkipUnlessNoClubSiteSetAttribute() : SkipAttribute("Needs an address without a club; set NO_CLUB_SITE_URL to run it.")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context) => Task.FromResult(TestSettings.NoClubUrl is null);
}
