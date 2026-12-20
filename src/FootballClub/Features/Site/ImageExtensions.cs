using System.Globalization;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>
/// Resized WebP image URLs for the views. Every image goes through the resizer, so an editor's full-size upload
/// never reaches the browser as is. WebP keeps transparency for the cut-out player and crest PNGs; the resizer here
/// can't write AVIF.
/// </summary>
public static class ImageExtensions
{
    private const string WebpFormat = "&format=webp";

    /// <summary>The image resized to <paramref name="width"/> (and <paramref name="height"/>, cropped) as WebP.</summary>
    public static string? Webp(this IPublishedContent? media, int width, int? height = null) =>
        media?.GetCropUrl(width: width, height: height, furtherOptions: WebpFormat);

    /// <summary>
    /// A srcset with the image at each width, keeping the aspect ratio of <paramref name="width"/> by
    /// <paramref name="height"/> when a height is given.
    /// </summary>
    public static string? WebpSrcSet(this IPublishedContent? media, int width, int? height, params int[] widths)
    {
        if (media is null)
        {
            return null;
        }

        return string.Join(", ", widths.Select(w =>
        {
            int? h = height is null ? null : (int)Math.Round(w * (double)height.Value / width);
            return string.Create(CultureInfo.InvariantCulture, $"{media.Webp(w, h)} {w}w");
        }));
    }
}
