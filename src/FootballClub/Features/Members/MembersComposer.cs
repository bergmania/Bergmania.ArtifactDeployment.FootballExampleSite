using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using uSync.BackOffice;

namespace FootballClub.Features.Members;

public sealed class MembersComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddTransient<MembersAreaProtector>();
        builder
            .AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, ProtectMembersAreaHandler>()
            .AddNotificationAsyncHandler<ContentPublishingNotification, ProtectMembersAreaHandler>()
            .AddNotificationAsyncHandler<uSyncImportCompletedNotification, ProtectMembersAreaHandler>();
    }
}
