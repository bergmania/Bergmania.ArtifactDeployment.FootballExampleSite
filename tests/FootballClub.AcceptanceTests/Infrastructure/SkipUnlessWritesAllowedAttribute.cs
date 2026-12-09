namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// Skips a test that creates data unless SITE_ALLOW_WRITES is true.
/// </summary>
public sealed class SkipUnlessWritesAllowedAttribute() : SkipAttribute("Creates data; set SITE_ALLOW_WRITES=true to run it (dev only).")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context) => Task.FromResult(!TestSettings.AllowWrites);
}
