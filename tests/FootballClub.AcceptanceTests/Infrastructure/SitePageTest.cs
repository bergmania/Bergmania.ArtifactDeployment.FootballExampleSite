using Microsoft.Playwright;
using TUnit.Playwright;

namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// Base for browser tests: a fresh page per test, pointed at SITE_URL, that records console errors and failed
/// requests to the site's own origin so a test can assert there were none.
/// </summary>
public abstract class SitePageTest : PageTest
{
    protected List<string> ConsoleErrors { get; } = [];

    protected List<string> FailedRequests { get; } = [];

    public override BrowserNewContextOptions ContextOptions(TestContext testContext) => new()
    {
        BaseURL = TestSettings.BaseUrl.ToString(),
        Locale = "da-DK",
        IgnoreHTTPSErrors = TestSettings.IsLocal(TestSettings.BaseUrl),
        ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
    };

    [Before(Test)]
    public void WatchPage()
    {
        Page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                ConsoleErrors.Add(message.Text);
            }
        };
        Page.Response += (_, response) =>
        {
            if (response.Status >= 400 && new Uri(response.Url).Authority == TestSettings.BaseUrl.Authority && !response.Url.Contains("/findes-ikke", StringComparison.Ordinal))
            {
                FailedRequests.Add($"{response.Status} {response.Url}");
            }
        };
    }
}
