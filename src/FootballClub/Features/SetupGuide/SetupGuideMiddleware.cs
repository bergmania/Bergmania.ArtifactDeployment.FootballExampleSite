using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;

namespace FootballClub.Features.SetupGuide;

/// <summary>
/// Shows the setup guide on every address that no club has as a hostname: 200 on "/" and 404 on any other path.
/// No content node is involved, so it works before anything is imported and no editor can remove it. Every club
/// is treated the same: none of them owns the addresses the platform gives the site.
/// </summary>
internal sealed class SetupGuideMiddleware(
    RequestDelegate next,
    IDomainCacheService domainCache,
    UmbracoRequestPaths requestPaths,
    IOptionsMonitor<GlobalSettings> globalSettings,
    IUmbracoContextAccessor umbracoContextAccessor)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsPageRequest(context) || HasClub(context))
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

    private bool IsPageRequest(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            return false;
        }

        string path = context.Request.Path.Value ?? "/";
        return !requestPaths.IsBackOfficeRequest(path)
            && !requestPaths.IsClientSideRequest(path)
            && !requestPaths.IsInstallerRequest(path)
            && !requestPaths.IsDeliveryApiRequest(path)
            && !IsReserved(path)
            && !(umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? umbraco) && umbraco.InPreviewMode);
    }

    // Umbraco ID's sign-in callbacks live at the site root and are registered here, not under /umbraco.
    private bool IsReserved(string path)
    {
        GlobalSettings settings = globalSettings.CurrentValue;
        return $"{settings.ReservedPaths},{settings.ReservedUrls}"
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(reserved => reserved.TrimStart('~').TrimEnd('/'))
            .Where(reserved => reserved.Length > 1)
            .Any(reserved => path.Equals(reserved, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(reserved + "/", StringComparison.OrdinalIgnoreCase));
    }

    // Umbraco's own matching (ports, paths such as /en, schemes), against the live domain cache, so a hostname
    // added in the backoffice works at once.
    // No filter: Umbraco would call it with every domain when none matches, which would make every host a club.
    private bool HasClub(HttpContext context) =>
        DomainUtilities.SelectDomain(domainCache.GetAll(false), new Uri(context.Request.GetEncodedUrl())) is not null;
}
