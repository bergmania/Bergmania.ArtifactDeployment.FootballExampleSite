namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// Where the suite runs and what it may do there, read from environment variables so CI can point the same
/// tests at dev, the live deployment slot or live.
/// </summary>
public static class TestSettings
{
    /// <summary>
    /// The site under test, for example https://dev-berg-artifact.secent01.umbraco.io. Required.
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

    public static Uri Url(string path) => new(BaseUrl, path);

    private static Uri ReadBaseUrl()
    {
        string? value = Environment.GetEnvironmentVariable("SITE_URL");
        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
        {
            throw new InvalidOperationException("Set SITE_URL to the absolute URL of the site under test, for example https://localhost:44389.");
        }

        return new Uri(uri.GetLeftPart(UriPartial.Authority) + "/");
    }
}
