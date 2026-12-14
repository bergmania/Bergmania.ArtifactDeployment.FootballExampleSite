using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace FootballClub.Features.Clubs;

/// <summary>
/// Keeps a club editor group for every club: at startup (covers clubs imported by uSync) and whenever a club's
/// root node is saved. uSync imports media before content, so a club's media folder exists by the time its
/// root node is saved during an import.
/// </summary>
internal sealed class EnsureClubEditorGroupsHandler(ClubEditorGroups groups, IRuntimeState runtimeState) :
    INotificationAsyncHandler<UmbracoApplicationStartedNotification>,
    INotificationAsyncHandler<ContentSavedNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (runtimeState.Level == RuntimeLevel.Run)
        {
            await groups.EnsureForAllClubsAsync();
        }
    }

    public async Task HandleAsync(ContentSavedNotification notification, CancellationToken cancellationToken)
    {
        foreach (IContent content in notification.SavedEntities)
        {
            await groups.EnsureForClubAsync(content);
        }
    }
}
