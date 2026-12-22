using System.Xml;
using FootballClub.Features.Privacy;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace FootballClub.Features.Seo;

/// <summary>
/// Serves /robots.txt and /sitemap.xml per club: the club with a hostname on this address, matched by Umbraco's
/// own domain rules. An address without a club gets a robots.txt that disallows everything and no sitemap.
/// </summary>
internal sealed class SeoFilesMiddleware(RequestDelegate next, IUmbracoContextFactory umbracoContextFactory)
{
    private static readonly string[] Cultures = ["da-DK", "en-US"];
    private const string CacheControl = "public, max-age=3600";

    public async Task InvokeAsync(HttpContext context)
    {
        string? path = context.Request.Path.Value;
        bool robots = string.Equals(path, "/robots.txt", StringComparison.OrdinalIgnoreCase);
        bool sitemap = string.Equals(path, "/sitemap.xml", StringComparison.OrdinalIgnoreCase);
        if ((!robots && !sitemap) || !(HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)))
        {
            await next(context);
            return;
        }

        // Umbraco doesn't create a context for paths with a file extension, and URLs need one.
        using UmbracoContextReference reference = umbracoContextFactory.EnsureUmbracoContext();
        (Home? home, string? origin) = FindClub(context, reference.UmbracoContext);
        if (robots)
        {
            await WriteAsync(context, "text/plain; charset=utf-8", RobotsTxt(home, origin!));
        }
        else if (home is null)
        {
            await next(context);
        }
        else
        {
            await WriteAsync(context, "application/xml; charset=utf-8", SitemapXml(home, origin!));
        }
    }

    // Umbraco doesn't route paths with a file extension, so match the hostname the way Umbraco does for pages
    // (its own domain list and matching rules), on the address's root.
    // Only domains with an explicit hostname count: a host-less domain such as "/" parses to whatever address was
    // asked for, which would hand any Host header a club's files. The origin comes from the matched domain, not
    // from the request.
    private static (Home? Home, string? Origin) FindClub(HttpContext context, IUmbracoContext umbraco)
    {
        Uri root = new($"{context.Request.Scheme}://{context.Request.Host}/");
        foreach (Domain domain in umbraco.Domains.GetAll(false).Where(d => HasHostname(d.Name)))
        {
            Uri uri = DomainUtilities.ParseUriFromDomainName(domain.Name, root);
            if (Uri.Compare(uri, root, UriComponents.HostAndPort, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0
                && umbraco.Content?.GetById(domain.ContentId)?.AncestorOrSelf<Home>() is { } home)
            {
                return (home, uri.GetLeftPart(UriPartial.Authority));
            }
        }

        return (null, null);
    }

    private static bool HasHostname(string name) =>
        !name.StartsWith('/') && (name.Contains('.') || name.Contains(':') || name.Contains("localhost", StringComparison.OrdinalIgnoreCase));

    internal static string RobotsTxt(Home? home, string origin) =>
        home is null
            ? "User-agent: *\nDisallow: /\n"
            : $"User-agent: *\nDisallow: /umbraco/\nDisallow: /newsletterForm\n\nSitemap: {origin}/sitemap.xml\n";

    private static string SitemapXml(Home home, string origin)
    {
        XmlWriterSettings settings = new() { Indent = true, Encoding = new System.Text.UTF8Encoding(false) };
        using MemoryStream text = new();
        using (XmlWriter xml = XmlWriter.Create(text, settings))
        {
            const string ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            const string xhtml = "http://www.w3.org/1999/xhtml";
            xml.WriteStartElement("urlset", ns);
            xml.WriteAttributeString("xmlns", "xhtml", null, xhtml);
            // "*": every culture, since the request carries none; each culture's publish state is checked below.
            foreach (IPublishedContent page in home.DescendantsOrSelf(culture: "*").Where(IsListed))
            {
                string[] cultures = Cultures.Where(c => page.IsPublished(c)).ToArray();
                WriteUrls(cultures, culture => Absolute(page, culture, origin), page.CultureDate);
            }

            // The standard privacy text isn't a content node, so the loop above doesn't find it. It has no date of its
            // own. A club's own privacy page is a content node and already listed.
            WriteUrls(Cultures.Where(c => home.IsPublished(c) && PrivacyPage.Own(home, c) is null).ToArray(), culture => origin + PrivacyPage.Url(home, culture));
            xml.WriteEndElement();

            void WriteUrls(string[] cultures, Func<string, string> url, Func<string, DateTime>? modified = null)
            {
                foreach (string culture in cultures)
                {
                    xml.WriteStartElement("url", ns);
                    xml.WriteElementString("loc", ns, url(culture));
                    if (modified is not null)
                    {
                        xml.WriteElementString("lastmod", ns, modified(culture).ToUniversalTime().ToString("yyyy-MM-dd"));
                    }

                    foreach (string alternate in cultures)
                    {
                        xml.WriteStartElement("xhtml", "link", xhtml);
                        xml.WriteAttributeString("rel", "alternate");
                        xml.WriteAttributeString("hreflang", alternate);
                        xml.WriteAttributeString("href", url(alternate));
                        xml.WriteEndElement();
                    }

                    xml.WriteEndElement();
                }
            }
        }

        return System.Text.Encoding.UTF8.GetString(text.ToArray());
    }

    // Pages a search engine should find: routable, not hidden, and not behind or about the member login.
    private static bool IsListed(IPublishedContent page) =>
        page.TemplateId > 0
        && page.IsVisible()
        && page is not (MembersPage or LoginPage or RegisterPage or ErrorPage);

    private static string Absolute(IPublishedContent page, string culture, string origin)
    {
        string url = page.Url(culture: culture, mode: UrlMode.Relative);
        return url.StartsWith('/') ? origin + url : url;
    }

    private static async Task WriteAsync(HttpContext context, string contentType, string body)
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = contentType;
        context.Response.Headers.CacheControl = CacheControl;
        context.Response.Headers.Vary = "Host";
        if (!HttpMethods.IsHead(context.Request.Method))
        {
            await context.Response.WriteAsync(body, context.RequestAborted);
        }
    }
}
