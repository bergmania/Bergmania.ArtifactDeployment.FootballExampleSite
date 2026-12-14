using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;

namespace FootballClub.Features.Clubs;

public sealed class ClubsComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddTransient<ClubEditorGroups>();
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, EnsureClubEditorGroupsHandler>();
        builder.AddNotificationAsyncHandler<ContentSavedNotification, EnsureClubEditorGroupsHandler>();
    }
}
