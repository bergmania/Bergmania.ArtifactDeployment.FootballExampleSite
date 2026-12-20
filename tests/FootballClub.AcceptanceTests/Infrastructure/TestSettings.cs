namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// Where the suite runs and what it may do there, read from environment variables so CI can point the same
/// tests at dev, the live deployment slot or live.
/// </summary>
public static class TestSettings
{
    /// <summary>
    /// The club under test, on one of its own hostnames, for example http://havnebyen-fc.localhost:27424. Required.
    /// </summary>
    public static Uri BaseUrl { get; } = ReadBaseUrl();

    /// <summary>
    /// True when tests may create data: a member account and a contact form entry. Only turn this on for dev,
    /// never for the live slot, which shares the live database.
    /// </summary>
    public static bool AllowWrites { get; } =
        string.Equals(Environment.GetEnvironmentVariable("SITE_ALLOW_WRITES"), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A second club on the same install, for example http://egeby-fc.localhost:27424. Optional: the club
    /// tests are skipped without it, because only the multi-club setup has more than one club.
    /// </summary>
    public static Uri? ClubUrl { get; } =
        Uri.TryCreate(Environment.GetEnvironmentVariable("CLUB_SITE_URL"), UriKind.Absolute, out Uri? club) ? club : null;

    /// <summary>
    /// An address of the same install that no club has as a hostname, for example the environment's Umbraco Cloud
    /// hostname or http://no-club.localhost:27424. Optional: the setup guide tests are skipped without it.
    /// </summary>
    public static Uri? NoClubUrl { get; } =
        Uri.TryCreate(Environment.GetEnvironmentVariable("NO_CLUB_SITE_URL"), UriKind.Absolute, out Uri? noClub) ? noClub : null;

    /// <summary>True on this machine, where the dev certificate is self-signed.</summary>
    /// <summary>Mailpit's web address, set when the Aspire stack runs the site; the mail tests skip without it.</summary>
    public static Uri? MailpitUrl =>
        Uri.TryCreate(Environment.GetEnvironmentVariable("MAILPIT_URL"), UriKind.Absolute, out Uri? url) ? url : null;

    public static bool IsLocal(Uri url) =>
        url.IsLoopback || url.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);

    public static Uri Url(string path) => new(BaseUrl, path);

    private static Uri ReadBaseUrl()
    {
        string? value = Environment.GetEnvironmentVariable("SITE_URL");
        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
        {
            throw new InvalidOperationException("Set SITE_URL to the absolute URL of a club under test, for example http://havnebyen-fc.localhost:27424, or set SITE_RUN_ASPIRE=true to start the local stack.");
        }

        return new Uri(uri.GetLeftPart(UriPartial.Authority) + "/");
    }
}
