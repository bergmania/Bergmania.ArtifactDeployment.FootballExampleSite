using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.OutputCaching;

namespace FootballClub.Features.Caching;

/// <summary>
/// Keeps any response that contains an anti-forgery token out of the output cache. A token belongs to the visitor's
/// own anti-forgery cookie, so a cached form would fail validation for everybody else. Every form (Umbraco Forms,
/// the member login and registration forms) gets its token through <see cref="IAntiforgery"/>, so this covers
/// forms added later too, without relying on the response also setting a cookie.
/// </summary>
internal sealed class OutputCacheAwareAntiforgery(IAntiforgery inner) : IAntiforgery
{
    public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
    {
        DisableCacheStorage(httpContext);
        return inner.GetAndStoreTokens(httpContext);
    }

    public AntiforgeryTokenSet GetTokens(HttpContext httpContext)
    {
        DisableCacheStorage(httpContext);
        return inner.GetTokens(httpContext);
    }

    public Task<bool> IsRequestValidAsync(HttpContext httpContext) => inner.IsRequestValidAsync(httpContext);

    public Task ValidateRequestAsync(HttpContext httpContext) => inner.ValidateRequestAsync(httpContext);

    public void SetCookieTokenAndHeader(HttpContext httpContext)
    {
        DisableCacheStorage(httpContext);
        inner.SetCookieTokenAndHeader(httpContext);
    }

    private static void DisableCacheStorage(HttpContext httpContext)
    {
        if (httpContext.Features.Get<IOutputCacheFeature>() is { } outputCache)
        {
            outputCache.Context.AllowCacheStorage = false;
        }
    }
}
