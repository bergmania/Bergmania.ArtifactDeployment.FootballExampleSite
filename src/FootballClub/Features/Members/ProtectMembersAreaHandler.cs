using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.PublishedModels;
using uSync.BackOffice;

namespace FootballClub.Features.Members;

/// <summary>
/// Fails closed: a members' area page is protected before it is published, and the publish is cancelled
/// when that isn't possible. Every members' page is checked again at startup and after each uSync import, since
/// uSync can import in the background after startup (BackgroundStartup) and its imports may not raise publish notifications.
/// </summary>
internal sealed class ProtectMembersAreaHandler(MembersAreaProtector protector, IRuntimeState runtimeState) :
    INotificationAsyncHandler<UmbracoApplicationStartedNotification>,
    INotificationAsyncHandler<ContentPublishingNotification>,
    INotificationAsyncHandler<uSyncImportCompletedNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (runtimeState.Level == RuntimeLevel.Run)
        {
            await protector.ProtectAllAsync();
        }
    }

    public async Task HandleAsync(uSyncImportCompletedNotification notification, CancellationToken cancellationToken)
    {
        if (runtimeState.Level == RuntimeLevel.Run)
        {
            await protector.ProtectAllAsync();
        }
    }

    public async Task HandleAsync(ContentPublishingNotification notification, CancellationToken cancellationToken)
    {
        foreach (IContent content in notification.PublishedEntities.Where(c => c.ContentType.Alias == MembersPage.ModelTypeAlias))
        {
            if (!await protector.TryProtectAsync(content))
            {
                notification.CancelOperation(new EventMessage(
                    "Members' area",
                    "This page can only be published when the home page has a login page, so access can be restricted to members.",
                    EventMessageType.Error));
                return;
            }
        }
    }
}
