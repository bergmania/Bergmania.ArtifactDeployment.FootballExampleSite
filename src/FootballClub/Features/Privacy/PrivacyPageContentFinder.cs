using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Privacy;

/// <summary>
/// Routes the standard text's address to the club's home node, rendered with the privacy template. A club with a page
/// of its own redirects there, so old links keep working.
/// </summary>
internal sealed class PrivacyPageContentFinder(IUmbracoContextAccessor umbracoContextAccessor) : IContentFinder
{
    public Task<bool> TryFindContent(IPublishedRequestBuilder request)
    {
        if (request.Domain is not { } domain
            || !PrivacyPage.IsMatch(DomainUtilities.PathRelativeToDomain(domain.Uri, request.AbsolutePathDecoded), request.Culture)
            || !umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? umbracoContext)
            || umbracoContext.Content?.GetById(domain.ContentId) is not Home home)
        {
            return Task.FromResult(false);
        }

        if (PrivacyPage.Own(home, request.Culture!) is not null)
        {
            // Temporary: the club can go back to the standard text.
            request.SetRedirect(PrivacyPage.Url(home, request.Culture!));
            return Task.FromResult(true);
        }

        request.SetPublishedContent(home);
        return Task.FromResult(request.TrySetTemplate(PrivacyPage.TemplateAlias));
    }
}
