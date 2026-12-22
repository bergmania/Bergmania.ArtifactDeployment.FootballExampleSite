using System.Net;
using System.Text.RegularExpressions;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Pages;

public sealed partial class StaticAssetTests
{
    [Test]
    public async Task Get_Home_ReferencesOwnAssetsWithCacheBuster(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/", cancellationToken);

        string[] assets = AssetRegex().Matches(body).Select(m => m.Groups[1].Value).ToArray();

        await Assert.That(assets).Contains(a => a.StartsWith("/assets/js/club.js?v=", StringComparison.Ordinal));
        await Assert.That(assets).All(a => a.Contains("?v=", StringComparison.Ordinal));
    }

    [Test]
    public async Task Get_VersionedAsset_IsCachedForAYear(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/", cancellationToken);
        // The stylesheet is inline (InlineStyles), so the script is the versioned asset to check.
        string script = AssetRegex().Matches(body).Select(m => m.Groups[1].Value).First(a => a.StartsWith("/assets/js/club.js", StringComparison.Ordinal));

        (HttpResponseMessage response, _) = await Http.GetAsync(WebUtility.HtmlDecode(script), cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.CacheControl?.ToString()).IsEqualTo("public, max-age=31536000, immutable");
    }

    [Test]
    public async Task Get_UnversionedAsset_IsCachedForAnHour(CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, _) = await Http.GetAsync("/assets/js/club.js", cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.CacheControl?.ToString()).IsEqualTo("public, max-age=3600");
    }

    /// <summary>
    /// During a slot swap the old build can be asked for the new build's URL. It must not answer with its own file
    /// marked as cacheable for a year, or the CDN keeps serving the old file under the new URL.
    /// </summary>
    [Test]
    public async Task Get_AssetWithOtherVersion_IsNotCachedAsImmutable(CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, _) = await Http.GetAsync("/assets/js/club.js?v=not-this-build", cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.CacheControl?.ToString()).IsEqualTo("no-cache");
    }

    [Test]
    public async Task Get_Home_AllMediaHaveCacheBuster(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/", cancellationToken);
        string[] media = MediaRefRegex().Matches(body).Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)).Distinct().ToArray();

        await Assert.That(media).IsNotEmpty();
        await Assert.That(media).All(m => m.Contains("v=", StringComparison.Ordinal));
    }

    /// <summary>
    /// The extra query value makes the CDN ask the site. A CDN location can hold a copy, headers included, from before
    /// the last deploy.
    /// </summary>
    [Test]
    public async Task Get_ResizedMedia_IsCachedForAYear(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/", cancellationToken);
        string resized = MediaRefRegex().Matches(body).Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)).First(m => m.Contains("width=", StringComparison.Ordinal));

        (HttpResponseMessage response, _) = await Http.GetAsync($"{resized}&test={Guid.NewGuid():N}", cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.CacheControl?.MaxAge).IsEqualTo(TimeSpan.FromDays(365));
    }

    [Test]
    public async Task Get_Home_AllLocalImagesLoad(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/", cancellationToken);
        string[] images = ImageRegex().Matches(body).Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)).Distinct().ToArray();

        await Assert.That(images).IsNotEmpty();
        foreach (string image in images)
        {
            (HttpResponseMessage response, _) = await Http.GetAsync(image, cancellationToken);
            await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK).Because(image);
        }
    }

    [GeneratedRegex("(?:href|src)=\"(/assets/[^\"]+)\"")]
    private static partial Regex AssetRegex();

    [GeneratedRegex("src=\"(/media/[^\"]+)\"")]
    private static partial Regex ImageRegex();

    [GeneratedRegex("(?:href|src)=\"(/media/[^\"]+)\"")]
    private static partial Regex MediaRefRegex();
}
