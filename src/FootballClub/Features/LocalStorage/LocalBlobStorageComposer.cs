using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace FootballClub.Features.LocalStorage;

/// <summary>
/// Stores media and the ImageSharp cache in blob storage when the site runs under the Aspire AppHost, which
/// points Umbraco:Storage:AzureBlob:Media at the Azurite emulator. Locally this exercises the same blob code path
/// as Umbraco Cloud. On Umbraco Cloud the Cloud storage provider configures blob storage from its own settings
/// (Umbraco:Cloud:Storage:AzureBlob), so this composer stays out of the way there. Without either, media stays on
/// disk in wwwroot/media.
/// </summary>
public sealed class LocalBlobStorageComposer : IComposer
{
    private const string MediaConnectionStringKey = "Umbraco:Storage:AzureBlob:Media:ConnectionString";
    private const string CloudStorageSection = "Umbraco:Cloud:Storage:AzureBlob";

    public void Compose(IUmbracoBuilder builder)
    {
        bool hasLocalBlobStorage = !string.IsNullOrWhiteSpace(builder.Config[MediaConnectionStringKey]);
        bool runsOnUmbracoCloud = builder.Config.GetSection(CloudStorageSection).Exists();

        if (!hasLocalBlobStorage || runsOnUmbracoCloud)
        {
            return;
        }

        builder.AddAzureBlobMediaFileSystem();
        builder.AddAzureBlobImageSharpCache();
    }
}
