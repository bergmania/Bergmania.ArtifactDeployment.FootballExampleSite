
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
#endif

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();


await app.BootUmbracoAsync();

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
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
