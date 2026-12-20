namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>Skips a test that reads the site's mail unless Mailpit catches it (SITE_RUN_ASPIRE=true).</summary>
public sealed class SkipUnlessMailpitAttribute() : SkipAttribute("Reads the site's mail; runs with SITE_RUN_ASPIRE=true, where Mailpit catches it.")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context) => Task.FromResult(TestSettings.MailpitUrl is null);
}
