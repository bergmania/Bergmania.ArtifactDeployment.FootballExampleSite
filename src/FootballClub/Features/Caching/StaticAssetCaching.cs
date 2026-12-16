using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace FootballClub.Features.Caching;

/// <summary>
/// Sets browser and CDN cache headers on static files. Files requested with a version (the <c>v</c> query string
/// that <c>asp-append-version</c> adds) never change at that URL, so they are cached for a year. Unversioned site
/// assets get a short lifetime so a deploy still reaches visitors quickly.
/// </summary>
/// <remarks>
/// For the site's own <c>/assets</c> the version must be the hash of the file this instance serves. During a slot
/// swap both builds answer requests, so the old build can be asked for the new build's URL. Static files ignore
/// the query string, and without this check the old file was cached by the CDN for a year under the new URL.
/// </remarks>
public sealed class StaticAssetCaching : IPostConfigureOptions<StaticFileOptions>
{
    internal const string Versioned = "public, max-age=31536000, immutable";
    internal const string Unversioned = "public, max-age=3600";
    internal const string StaleVersion = "no-cache";

    public void PostConfigure(string? name, StaticFileOptions options)
    {
        Action<StaticFileResponseContext>? previous = options.OnPrepareResponse;
        options.OnPrepareResponse = context =>
        {
            previous?.Invoke(context);
            HttpRequest request = context.Context.Request;
            string? value = CacheControlFor(request.Path, request.Query["v"], () => CurrentVersionedPath(request));
            if (value is not null)
            {
                context.Context.Response.Headers[HeaderNames.CacheControl] = value;
            }
        };
    }

    internal static string? CacheControlFor(PathString path, string? version, Func<string> currentVersionedPath)
    {
        bool ownAsset = path.StartsWithSegments("/assets", StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(version))
        {
            return ownAsset ? Unversioned : null;
        }

        if (!ownAsset)
        {
            return Versioned;
        }

        return string.Equals(currentVersionedPath(), $"{path}?v={version}", StringComparison.Ordinal) ? Versioned : StaleVersion;
    }

    private static string CurrentVersionedPath(HttpRequest request) =>
        request.HttpContext.RequestServices
            .GetRequiredService<IFileVersionProvider>()
            .AddFileVersionToPath(request.PathBase, request.Path.Value!);
}
