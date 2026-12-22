using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Privacy;

/// <summary>Routes <see cref="PrivacyPage"/>'s address to the club's home node, rendered with the privacy template.</summary>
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

        request.SetPublishedContent(home);
        return Task.FromResult(request.TrySetTemplate(PrivacyPage.TemplateAlias));
    }
}
