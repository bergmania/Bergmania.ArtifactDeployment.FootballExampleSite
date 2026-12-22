namespace FootballClub.AcceptanceTests.Pages;

/// <summary>
/// The pages every environment must serve, in both languages.
/// </summary>
public static class SitePages
{
    public static IEnumerable<Func<string>> All()
    {
        string[] paths =
        [
            "/", "/om-klubben/", "/holdet/", "/kampprogram/", "/resultater/", "/nyheder/", "/galleri/", "/kontakt/", "/log-ind/", "/bliv-medlem/", "/privatliv/",
            "/en/", "/en/about-the-club/", "/en/team/", "/en/fixtures/", "/en/results/", "/en/news/", "/en/gallery/", "/en/contact/", "/en/log-in/", "/en/become-a-member/", "/en/privacy/",
        ];
        return paths.Select(path => (Func<string>)(() => path));
    }
}
