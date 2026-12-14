using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>
/// Shows the site's own error page (the first "errorPage" under the matched home node) when no content matches.
/// </summary>
internal sealed class ErrorPageContentFinder(IUmbracoContextAccessor umbracoContextAccessor) : IContentLastChanceFinder
{
    public Task<bool> TryFindContent(IPublishedRequestBuilder request)
    {
        if (!umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? context))
        {
            return Task.FromResult(false);
        }

        // Without a domain there is no club to take the error page from (the setup guide covers that case).
        IPublishedContent? home = request.Domain is { } domain ? context.Content?.GetById(domain.ContentId) : null;

        IPublishedContent? errorPage = home?
            .Children(request.Culture)?
            .FirstOrDefault(c => c.ContentType.Alias == ErrorPage.ModelTypeAlias);

        if (errorPage is null)
        {
            return Task.FromResult(false);
        }

        request.SetIs404();
        request.SetPublishedContent(errorPage);
        return Task.FromResult(true);
    }
}
