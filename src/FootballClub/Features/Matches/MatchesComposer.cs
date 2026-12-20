using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Web.Website.Caching;

namespace FootballClub.Features.Matches;

public sealed class MatchesComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.Configure<MatchOptions>(builder.Config.GetSection(MatchOptions.Section));
        builder.Services.AddSingleton<MatchSchedule>();
        builder.Services.AddSingleton<IDocumentSeedKeyProvider, SeedAllButMatches>();
        builder.Services.AddSingleton<IWebsiteOutputCacheVaryByProvider, PagingOutputCacheVaryBy>();
        builder.AddNotificationHandler<ContentCacheRefresherNotification, MatchScheduleInvalidator>();
    }
}
