namespace FootballClub.Features.TestData;

/// <summary>
/// The addresses the acceptance tests write with: <c>acceptance-{guid}@example.test</c>. <c>.test</c> is a reserved
/// top-level domain (RFC 2606), so no real visitor can have one of these addresses.
/// </summary>
public static class TestEmails
{
    public const string Prefix = "acceptance-";
    public const string Domain = "@example.test";

    public static bool IsTestEmail(string? email) =>
        email is not null
        && email.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)
        && email.EndsWith(Domain, StringComparison.OrdinalIgnoreCase);
}
