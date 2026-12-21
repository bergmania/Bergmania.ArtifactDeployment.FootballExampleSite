
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Environment variables win over the local file, so the Aspire AppHost can point the site at its own database,
// blob storage and mail server while appsettings.Local.json keeps the defaults for a plain "dotnet run".
builder.Configuration.AddEnvironmentVariables();
#endif

// Locally the database comes from the Aspire AppHost. Without it Umbraco would open its installer, so say how to run
// the site instead. Umbraco Cloud sets its own connection string and never runs as Development.
if (builder.Environment.IsDevelopment() && string.IsNullOrEmpty(builder.Configuration.GetConnectionString("umbracoDbDSN")))
{
    throw new InvalidOperationException(
        "No database is configured. Run the site through the Aspire AppHost: dotnet run --project src/FootballClub.AppHost");
}

builder.AddServiceDefaults();

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();


await app.BootUmbracoAsync();

app.MapDefaultEndpoints();

// Local hosts (localhost and <club>.localhost) are served over plain http: the development certificate only
// covers "localhost", and on Linux (CI) it isn't trusted at all, so a redirect would end in a certificate error
// (also for Aspire's health check on http://localhost/health). Every other host is redirected to https.
app.UseWhen(
    context => !IsLocalHost(context.Request.Host.Host),
    branch => branch.UseHttpsRedirection());

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
        // After authentication, so the backoffice and Umbraco ID sign-in still work on an address without a club.
        u.AppBuilder.UseMiddleware<FootballClub.Features.Seo.SeoFilesMiddleware>();
        u.AppBuilder.UseMiddleware<FootballClub.Features.SetupGuide.SetupGuideMiddleware>();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();

static bool IsLocalHost(string host) =>
    host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
    || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);
