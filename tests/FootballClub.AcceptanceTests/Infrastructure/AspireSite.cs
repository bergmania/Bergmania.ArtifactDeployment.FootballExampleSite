using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// Starts the whole local stack (SQL Server, Azurite, Mailpit and the site) through the Aspire AppHost when
/// SITE_RUN_ASPIRE=true, and points the suite at it. Opt-in, so test discovery in an IDE never starts containers,
/// and CI keeps testing the deployed environments through SITE_URL.
/// </summary>
public static class AspireSite
{
    // The AppHost keeps the site on its launch profile ports, which the clubs' local domains in uSync include.
    private const string SiteOrigin = "http://havnebyen-fc.localhost:27424";
    private const string ClubOrigin = "http://egeby-fc.localhost:27424";
    private const string NoClubOrigin = "http://no-club.localhost:27424";

    // A fresh database installs Umbraco and imports every uSync file before the site reports healthy.
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(30);

    private static DistributedApplication? s_app;

    // Before discovery, because the skip attributes read the settings when tests are registered.
    // A first boot on empty containers (CI) imports every club through uSync, which takes longer than TUnit's
    // five-minute hook default. StartTimeout (30 minutes) bounds the wait itself.
    [Before(TestDiscovery)]
    [Timeout(35 * 60 * 1000)]
    public static async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("SITE_RUN_ASPIRE"), "true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(StartTimeout);

        IDistributedApplicationTestingBuilder builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.FootballClub_AppHost>(
            AppHostArguments(),
            (options, _) => options.DisableDashboard = true,
            timeout.Token);

        // On CI, print the resources' own logs (the site's included), so a failed start says why.
        if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
        {
            builder.Services.AddLogging(logging => logging
                .AddConsole()
                .SetMinimumLevel(LogLevel.Warning)
                .AddFilter("FootballClub.AppHost.Resources", LogLevel.Information));
        }

        // Three matches a page, so the demo clubs' fixtures and results span several pages and the pager is tested.
        IResourceWithEnvironment site = builder.Resources.OfType<IResourceWithEnvironment>().Single(r => r.Name == "footballclub");
        builder.CreateResourceBuilder(site)
            .WithEnvironment("Matches__PageSize", "3")
            // Only the tests import everything on a fresh database (content, media, forms), and the automations on
            // every start so the contact form mails. Running the AppHost yourself behaves like Umbraco Cloud:
            // settings only, content from the uSync dashboard.
            .WithEnvironment("uSync__Settings__FirstBootGroup", "All")
            .WithEnvironment("uSync__Settings__ImportAtStartup", "Settings,Automate")
            // Every test posts from the same address (the runner), and with a warm database the suite sends far more
            // than 60 posts a minute, so the per-IP limits would answer 429 mid-test. The unit tests cover the limits.
            .WithEnvironment("SpamProtection__PostsPerMinute", "100000")
            .WithEnvironment("SpamProtection__SignUpsPerHour", "100000");

        s_app = await builder.BuildAsync(timeout.Token);
        await s_app.StartAsync(timeout.Token);
        await s_app.ResourceNotifications.WaitForResourceHealthyAsync("footballclub", timeout.Token);
        await WaitForClubContentAsync(timeout.Token);

        Environment.SetEnvironmentVariable("SITE_URL", SiteOrigin);
        Environment.SetEnvironmentVariable("CLUB_SITE_URL", ClubOrigin);
        Environment.SetEnvironmentVariable("NO_CLUB_SITE_URL", NoClubOrigin);
        Environment.SetEnvironmentVariable("SITE_ALLOW_WRITES", "true");
        Environment.SetEnvironmentVariable("MAILPIT_URL", s_app.GetEndpoint("mailpit", "http").ToString());
    }

    // CI restores a cached SQL Server volume, whose sa password must match the one Aspire gives the container. Aspire
    // generates a new one per run unless the parameter is set, so CI sets ASPIRE_SQL_PASSWORD. Locally the generated
    // password is kept in the AppHost's user secrets.
    private static string[] AppHostArguments()
    {
        string? sqlPassword = Environment.GetEnvironmentVariable("ASPIRE_SQL_PASSWORD");
        return string.IsNullOrEmpty(sqlPassword)
            ? ["DcpPublisher:RandomizePorts=false"]
            : ["DcpPublisher:RandomizePorts=false", $"Parameters:sql-password={sqlPassword}"];
    }

    // Healthy only means Umbraco runs. On a fresh database uSync may still be importing the clubs, and until then
    // a club's address shows the setup guide. Wait until the home page is the club's own.
    private static async Task WaitForClubContentAsync(CancellationToken cancellationToken)
    {
        using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(30) };
        while (true)
        {
            try
            {
                string html = await client.GetStringAsync(SiteOrigin, cancellationToken);
                if (html.Contains("Havnebyen", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Not answering yet.
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"The site is healthy, but {SiteOrigin} never showed the club. Did uSync import the content?");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
        }
    }

    [After(TestSession)]
    public static async Task StopAsync()
    {
        if (s_app is not null)
        {
            await s_app.DisposeAsync();
            s_app = null;
        }
    }
}
