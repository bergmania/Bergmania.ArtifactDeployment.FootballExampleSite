using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace FootballClub.Features.Caching;

/// <summary>
/// Sets browser and CDN cache headers on the site's own static files. Files requested with a
/// version (the <c>v</c> query string that <c>asp-append-version</c> adds) never change at that URL,
/// so they are cached for a year. Unversioned site assets, such as fonts and images referenced
/// from the template's CSS, get a short lifetime so a deploy still reaches visitors quickly.
/// </summary>
public sealed class StaticAssetCaching : IPostConfigureOptions<StaticFileOptions>
{
    internal const string Versioned = "public, max-age=31536000, immutable";
    internal const string Unversioned = "public, max-age=3600";

    public void PostConfigure(string? name, StaticFileOptions options)
    {
        Action<StaticFileResponseContext>? previous = options.OnPrepareResponse;
        options.OnPrepareResponse = context =>
        {
            previous?.Invoke(context);
            string? value = CacheControlFor(context.Context.Request.Path, context.Context.Request.Query.ContainsKey("v"));
            if (value is not null)
            {
                context.Context.Response.Headers[HeaderNames.CacheControl] = value;
            }
        };
    }

    internal static string? CacheControlFor(Microsoft.AspNetCore.Http.PathString path, bool hasVersion)
    {
        if (hasVersion)
        {
            return Versioned;
        }

        return path.StartsWithSegments("/assets", StringComparison.OrdinalIgnoreCase) ? Unversioned : null;
    }
}
