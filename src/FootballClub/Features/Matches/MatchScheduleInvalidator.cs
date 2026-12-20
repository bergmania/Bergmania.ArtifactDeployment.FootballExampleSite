using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Navigation;

namespace FootballClub.Features.Matches;

/// <summary>
/// Drops the schedule of the fixtures page whose match changed. Content cache refresher notifications reach every
/// server, so a load-balanced site stays in step. A whole-tree refresh, a moved branch or a removal clears every
/// schedule, as the old parent may no longer be known.
/// </summary>
public sealed class MatchScheduleInvalidator(MatchSchedule schedule, IDocumentNavigationQueryService navigation)
    : INotificationHandler<ContentCacheRefresherNotification>
{
    public void Handle(ContentCacheRefresherNotification notification)
    {
        if (notification.MessageObject is not ContentCacheRefresher.JsonPayload[] payloads)
        {
            schedule.InvalidateAll();
            return;
        }

        foreach (ContentCacheRefresher.JsonPayload payload in payloads)
        {
            if (payload.ChangeTypes.HasType(TreeChangeTypes.RefreshAll)
                || payload.ChangeTypes.HasType(TreeChangeTypes.RefreshBranch)
                || payload.ChangeTypes.HasType(TreeChangeTypes.Remove)
                || payload.Key is not { } key)
            {
                schedule.InvalidateAll();
                return;
            }

            schedule.Invalidate(key);
            if (navigation.TryGetParentKey(key, out Guid? parentKey) && parentKey is { } parent)
            {
                schedule.Invalidate(parent);
            }
        }
    }
}
