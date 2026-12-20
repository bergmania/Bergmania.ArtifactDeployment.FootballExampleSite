using System.Net;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>What the page's head tells search engines and link previews.</summary>
public static partial class SeoExtensions
{
    private const int DescriptionLength = 160;

    // The first of these with a value describes the page.
    private static readonly string[] DescriptionAliases = ["metaDescription", "teaser", "intro", "aboutText", "footerText"];

    // The first of these with an image is the link preview image.
    private static readonly string[] ImageAliases = ["image", "matchImage", "detailImage", "photo", "backgroundImage", "aboutImage"];

    /// <summary>A plain-text description of at most 160 characters, falling back to the club's own text.</summary>
    public static string? Description(this IPublishedContent page, Home home)
    {
        foreach (IPublishedContent source in new[] { page, home })
        {
            foreach (string alias in DescriptionAliases)
            {
                if (PlainText(source.Value(alias)?.ToString()) is { Length: > 0 } text)
                {
                    return Shorten(text);
                }
            }
        }

        return null;
    }

    /// <summary>The page's own image, or null when it has none (the view then falls back to the club's logo).</summary>
    public static MediaWithCrops? ShareImage(this IPublishedContent page)
    {
        foreach (string alias in ImageAliases)
        {
            if (page.Value<MediaWithCrops>(alias) is { } image)
            {
                return image;
            }
        }

        return null;
    }

    private static string? PlainText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string text = WebUtility.HtmlDecode(Tags().Replace(value, " "));
        return Whitespace().Replace(text, " ").Trim();
    }

    private static string Shorten(string text)
    {
        if (text.Length <= DescriptionLength)
        {
            return text;
        }

        int cut = text.LastIndexOf(' ', DescriptionLength - 1);
        return string.Concat(text.AsSpan(0, cut > 80 ? cut : DescriptionLength - 1), "…");
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
