using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace FootballClub.Features.Newsletter;

/// <summary>
/// Routes <c>&lt;page&gt;/newsletterForm</c> to the page, rendered with the newsletterForm template: the fragment the
/// footer loads. A path rather than <c>?altTemplate=</c>, because the output cache key ignores the query string, so
/// the fragment would be answered with the cached page.
/// </summary>
internal sealed class NewsletterFormContentFinder(IDocumentUrlService documentUrlService, IUmbracoContextAccessor umbracoContextAccessor)
    : IContentFinder
{
    internal const string TemplateAlias = "newsletterForm";
    private const string Suffix = "/" + TemplateAlias;

    public Task<bool> TryFindContent(IPublishedRequestBuilder request)
    {
        string path = request.AbsolutePathDecoded;
        if (!path.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase)
            || !umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? umbracoContext))
        {
            return Task.FromResult(false);
        }

        // The page's path relative to the matched domain ("/kontakt", or "/" for the club's home page), looked up
        // below the domain's root node.
        string pagePath = path[..^Suffix.Length];
        pagePath = pagePath.Length == 0 ? "/" : pagePath;
        string route = request.Domain is { } domain ? DomainUtilities.PathRelativeToDomain(domain.Uri, pagePath) : pagePath;

        Guid? key = documentUrlService.GetDocumentKeyByRoute(route, request.Culture, request.Domain?.ContentId, umbracoContext.InPreviewMode);
        IPublishedContent? page = key is { } documentKey ? umbracoContext.Content?.GetById(documentKey) : null;
        if (page is null)
        {
            return Task.FromResult(false);
        }

        request.SetPublishedContent(page);
        return Task.FromResult(request.TrySetTemplate(TemplateAlias));
    }
}
