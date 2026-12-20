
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

// The local development certificate only covers "localhost", so the clubs' local hosts (<club>.localhost)
// are served over plain http instead of being redirected to a certificate error. Every other host is redirected.
app.UseWhen(
    context => !context.Request.Host.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase),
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
