using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using uSync.BackOffice;

namespace FootballClub.Features.Newsletter;

public sealed class NewsletterComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddTransient<AutomateServiceAccount>();
        builder
            .AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, AutomateServiceAccount>()
            .AddNotificationHandler<uSyncImportStartingNotification, EnsureServiceAccountBeforeImportHandler>();
    }
}
