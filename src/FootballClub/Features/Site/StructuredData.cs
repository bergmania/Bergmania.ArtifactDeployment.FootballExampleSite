using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Site;

/// <summary>
/// schema.org JSON-LD for search engines: the club on every page, plus the match, article and breadcrumb trail
/// where they apply. The default serializer escapes &lt; and &gt;, so the output is safe inside a script element.
/// </summary>
public static class StructuredData
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    /// <summary>The JSON-LD for <paramref name="page"/>, with absolute URLs on <paramref name="origin"/>.</summary>
    public static string For(IPublishedContent page, Home home, string origin)
    {
        JsonArray graph = [Club(home, origin)];
        switch (page)
        {
            case Match match:
                graph.Add(Event(match));
                break;
            case NewsArticle article:
                graph.Add(Article(article, home, origin));
                break;
        }

        if (page is not Home)
        {
            graph.Add(Breadcrumbs(page, origin));
        }

        return new JsonObject { ["@context"] = "https://schema.org", ["@graph"] = graph }.ToJsonString(Options);
    }

    private static JsonObject Club(Home home, string origin)
    {
        JsonObject club = new()
        {
            ["@type"] = "SportsTeam",
            ["@id"] = origin + "/#club",
            ["name"] = home.SiteName,
            ["sport"] = "Soccer",
            ["url"] = Absolute(home.Url(mode: UrlMode.Relative), origin),
        };
        if (home.Logo.Webp(512) is { } logo)
        {
            club["logo"] = Absolute(logo, origin);
        }

        JsonArray sameAs = [];
        foreach (string alias in new[] { "facebookUrl", "instagramUrl" })
        {
            if (home.Value<string>(alias) is { Length: > 0 } url && url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                sameAs.Add(url);
            }
        }

        if (sameAs.Count > 0)
        {
            club["sameAs"] = sameAs;
        }

        return club;
    }

    private static JsonObject Event(Match match)
    {
        JsonObject sportsEvent = new()
        {
            ["@type"] = "SportsEvent",
            ["name"] = $"{match.HomeTeam?.Name} – {match.AwayTeam?.Name}",
            ["sport"] = "Soccer",
            ["startDate"] = match.KickOffTime().ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
            ["eventStatus"] = "https://schema.org/EventScheduled",
            ["homeTeam"] = new JsonObject { ["@type"] = "SportsTeam", ["name"] = match.HomeTeam?.Name },
            ["awayTeam"] = new JsonObject { ["@type"] = "SportsTeam", ["name"] = match.AwayTeam?.Name },
        };
        if (!string.IsNullOrWhiteSpace(match.Venue))
        {
            sportsEvent["location"] = new JsonObject { ["@type"] = "Place", ["name"] = match.Venue };
        }

        if (!string.IsNullOrWhiteSpace(match.Competition))
        {
            sportsEvent["superEvent"] = new JsonObject { ["@type"] = "SportsEvent", ["name"] = match.Competition };
        }

        return sportsEvent;
    }

    private static JsonObject Article(NewsArticle article, Home home, string origin)
    {
        JsonObject news = new()
        {
            ["@type"] = "NewsArticle",
            ["headline"] = article.Name,
            ["datePublished"] = article.PublishDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["dateModified"] = article.UpdateDate.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ["publisher"] = new JsonObject { ["@id"] = origin + "/#club" },
            ["mainEntityOfPage"] = Absolute(article.Url(mode: UrlMode.Relative), origin),
        };
        if (!string.IsNullOrWhiteSpace(article.Author))
        {
            news["author"] = new JsonObject { ["@type"] = "Person", ["name"] = article.Author };
        }
        else
        {
            news["author"] = new JsonObject { ["@id"] = origin + "/#club" };
        }

        if (article.Image.Webp(1200, 630) is { } image)
        {
            news["image"] = Absolute(image, origin);
        }

        return news;
    }

    private static JsonObject Breadcrumbs(IPublishedContent page, string origin)
    {
        JsonArray items = [];
        int position = 1;
        foreach (IPublishedContent crumb in page.Ancestors().Reverse().Append(page))
        {
            items.Add(new JsonObject
            {
                ["@type"] = "ListItem",
                ["position"] = position++,
                ["name"] = crumb.Name,
                ["item"] = Absolute(crumb.Url(mode: UrlMode.Relative), origin),
            });
        }

        return new JsonObject { ["@type"] = "BreadcrumbList", ["itemListElement"] = items };
    }

    private static string Absolute(string url, string origin) => url.StartsWith('/') ? origin + url : url;
}
