using Aspire.Hosting.Azure;

// The only way to run the football club site locally, the way Umbraco Cloud runs it: SQL Server and blob storage
// instead of wwwroot/media, plus Mailpit to catch outgoing mail. See "Run locally" in the README.
IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

// The first boot creates the backoffice user from these. The password is generated once and kept in this
// project's user secrets; the dashboard shows it under the parameter's details.
IResourceBuilder<ParameterResource> adminEmail = builder.AddParameter("umbraco-admin-email", "admin@footballclub.local");
IResourceBuilder<ParameterResource> adminPassword = builder.AddParameter(
    "umbraco-admin-password",
    new GenerateParameterDefault { MinLength = 16, Special = false },
    secret: true,
    persist: true);

// Persistent containers with data volumes survive AppHost restarts, so only the very first run installs Umbraco
// and imports the uSync files.
IResourceBuilder<SqlServerDatabaseResource> database = builder.AddSqlServer("sql")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("umbraco");

IResourceBuilder<AzureStorageResource> storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(azurite => azurite
        .WithDataVolume()
        .WithLifetime(ContainerLifetime.Persistent));
IResourceBuilder<AzureBlobStorageResource> blobs = storage.AddBlobs("blobs");
storage.AddBlobContainer("media", blobContainerName: "media");

IResourceBuilder<MailPitContainerResource> mailpit = builder.AddMailPit("mailpit");

// The launch profile keeps ports 27424 (http) and 44389 (https): the clubs' local domains in uSync include them.
builder.AddDotnetProject(
        "footballclub",
        "../FootballClub/FootballClub.csproj",
        options => options.LaunchProfileName = "Umbraco.Web.UI")
    .WithReference(database, connectionName: "umbracoDbDSN")
    .WithEnvironment("ConnectionStrings__umbracoDbDSN_ProviderName", "Microsoft.Data.SqlClient")
    .WithEnvironment("Umbraco__Automate__UseNamedConnectionString", "umbracoDbDSN")
    .WithEnvironment("Umbraco__CMS__Unattended__InstallUnattended", "true")
    // A kept database (a persistent volume, or CI's cached one) upgrades itself after a package update.
    .WithEnvironment("Umbraco__CMS__Unattended__UpgradeUnattended", "true")
    .WithEnvironment("Umbraco__CMS__Unattended__UnattendedUserName", "Administrator")
    .WithEnvironment("Umbraco__CMS__Unattended__UnattendedUserEmail", adminEmail)
    .WithEnvironment("Umbraco__CMS__Unattended__UnattendedUserPassword", adminPassword)
    // A fresh database gets everything on first boot, content included, instead of only the settings. Every later
    // start also imports the automations, which uSync keeps in their own group, so an older database catches up.
    .WithEnvironment("uSync__Settings__FirstBootGroup", "All")
    .WithEnvironment("uSync__Settings__ImportAtStartup", "Settings,Automate")
    // Umbraco Cloud's backoffice login only works on Cloud. Its package still needs a client ID to start, so give it
    // a placeholder and turn it off (a fresh clone or CI has no appsettings.Local.json).
    .WithEnvironment("Umbraco__Cloud__Identity__Enabled", "false")
    .WithEnvironment("Umbraco__Cloud__Identity__ClientId", "00000000-0000-0000-0000-000000000000")
    .WithEnvironment("Umbraco__Cloud__Identity__ClientSecret", "local-placeholder")
    .WithEnvironment("Umbraco__Storage__AzureBlob__Media__ConnectionString", blobs.Resource.ConnectionStringExpression)
    .WithEnvironment("Umbraco__Storage__AzureBlob__Media__ContainerName", "media")
    // A pickup directory wins over the SMTP host, so clear the one appsettings.Development.json sets.
    .WithEnvironment("Umbraco__CMS__Global__Smtp__DeliveryMethod", "Network")
    .WithEnvironment("Umbraco__CMS__Global__Smtp__PickupDirectoryLocation", string.Empty)
    .WithEnvironment("Umbraco__CMS__Global__Smtp__Host", mailpit.Resource.Host)
    .WithEnvironment("Umbraco__CMS__Global__Smtp__Port", mailpit.Resource.Port)
    .WithEnvironment("Umbraco__CMS__Global__Smtp__SecureSocketOptions", "None")
    .WithUrl("http://havnebyen-fc.localhost:27424/", "Havnebyen FC")
    .WithUrl("http://egeby-fc.localhost:27424/", "Egeby FC")
    .WithUrl("http://localhost:27424/umbraco", "Backoffice")
    .WithHttpHealthCheck("/health")
    .WaitFor(database)
    .WaitFor(blobs)
    .WaitFor(mailpit);

builder.Build().Run();
