using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using SixLabors.ImageSharp.Web.Middleware;

namespace FootballClub.Features.Caching;

/// <summary>
/// Caches resized media for a year when the URL carries the <c>v</c> cache buster that <c>GetCropUrl</c> adds.
/// ImageSharp stores the max-age with every image it has resized, so changing
/// <c>Umbraco:CMS:Imaging:Cache:BrowserMaxAge</c> alone only reaches sizes it has not cached yet.
/// </summary>
public sealed class ResizedImageCaching : IPostConfigureOptions<ImageSharpMiddlewareOptions>
{
    public void PostConfigure(string? name, ImageSharpMiddlewareOptions options)
    {
        Func<HttpContext, Task> previous = options.OnPrepareResponseAsync;
        options.OnPrepareResponseAsync = async context =>
        {
            await previous(context);
            if (context.Response.StatusCode == StatusCodes.Status200OK && context.Request.Query.ContainsKey("v"))
            {
                context.Response.Headers[HeaderNames.CacheControl] = StaticAssetCaching.Versioned;
            }
        };
    }
}
