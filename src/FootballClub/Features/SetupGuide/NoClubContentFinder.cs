using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;

namespace FootballClub.Features.SetupGuide;

/// <summary>
/// The guarantee that an address without a club never shows one. It runs before every other content finder and
/// ends routing with a 404 when no hostname matched, so no finder (by url, by id, by redirect) can pick a club
/// for it. <see cref="SetupGuideMiddleware"/> then shows the setup guide for page requests; anything else (a form
/// post, say) gets Umbraco's plain 404.
/// </summary>
internal sealed class NoClubContentFinder(IUmbracoContextAccessor umbracoContextAccessor) : IContentFinder
{
    public Task<bool> TryFindContent(IPublishedRequestBuilder request)
    {
        // Preview runs on the backoffice's address, which belongs to no club.
        if (request.Domain is not null
            || (umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? context) && context.InPreviewMode))
        {
            return Task.FromResult(false);
        }

        request.SetIs404();
        return Task.FromResult(true);
    }
}
