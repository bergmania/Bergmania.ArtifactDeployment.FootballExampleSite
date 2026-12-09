using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>
/// Shows the site's own error page (the first "errorPage" under the matched home node) when no content matches.
/// </summary>
internal sealed class ErrorPageContentFinder(
    IUmbracoContextAccessor umbracoContextAccessor,
    IDocumentNavigationQueryService navigationQueryService) : IContentLastChanceFinder
{
    public Task<bool> TryFindContent(IPublishedRequestBuilder request)
    {
        if (!umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? context))
        {
            return Task.FromResult(false);
        }

        IPublishedContent? home = request.Domain is { } domain
            ? context.Content?.GetById(domain.ContentId)
            : GetFirstRoot(context);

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

    private IPublishedContent? GetFirstRoot(IUmbracoContext context) =>
        navigationQueryService.TryGetRootKeys(out IEnumerable<Guid> rootKeys)
            ? rootKeys.Select(key => context.Content?.GetById(key)).FirstOrDefault(c => c is Home)
            : null;
}
