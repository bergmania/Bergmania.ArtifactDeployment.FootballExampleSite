using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Routing;

namespace FootballClub.Features.SetupGuide;

/// <summary>
/// Shows the setup guide on every address that no club has as a hostname: 200 on "/" and 404 on any other path.
/// It runs after Umbraco has routed the request and only replaces content requests whose address matched no
/// hostname, so the backoffice, sign-in callbacks, static files, media and health endpoints never reach it.
/// No content node is involved, so it works before anything is imported and no editor can remove it.
/// </summary>
internal sealed class SetupGuideMiddleware(RequestDelegate next, IUmbracoContextAccessor umbracoContextAccessor)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsContentRequestWithoutClub(context))
        {
            await next(context);
            return;
        }

        bool isHome = context.Request.Path.Value?.Trim('/').Length is null or 0;
        context.Response.StatusCode = isHome ? StatusCodes.Status200OK : StatusCodes.Status404NotFound;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        if (!HttpMethods.IsHead(context.Request.Method))
        {
            await context.Response.WriteAsync(SetupGuidePage.Render(context.Request.Host.Value ?? string.Empty), context.RequestAborted);
        }
    }

    // Umbraco's own domain matching decided this (ports, paths such as /en, the live domain cache), so a hostname
    // added in the backoffice works at once. Forms and other posts go on to Umbraco, where NoClubContentFinder
    // still keeps them away from every club.
    private bool IsContentRequestWithoutClub(HttpContext context) =>
        (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
        && context.Features.Get<UmbracoRouteValues>()?.PublishedRequest is { Domain: null }
        && !(umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? umbraco) && umbraco.InPreviewMode);
}
