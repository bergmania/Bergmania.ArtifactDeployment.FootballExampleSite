using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace FootballClub.Features.Site;

/// <summary>
/// Stylesheets, minified, for a style element in the page head. A linked stylesheet holds up the first paint until it
/// has downloaded; inline, the page renders from the HTML alone. The site's own is about 7 KiB compressed, and the
/// pages are output-cached, so carrying it on every page costs less than the round trip. Each file is read once and
/// read again when it changes.
/// </summary>
public sealed partial class InlineStyles(IWebHostEnvironment environment)
{
    public const string Site = "/assets/css/club.css";
    public const string Forms = "/App_Plugins/UmbracoForms/assets/themes/default/style.min.css";

    private readonly ConcurrentDictionary<string, (string? Css, IChangeToken Token)> _cache = new();

    /// <summary>The stylesheet at <paramref name="path"/> under wwwroot, or null when there's no such file.</summary>
    public string? Get(string path)
    {
        if (_cache.TryGetValue(path, out var cached) && !cached.Token.HasChanged)
        {
            return cached.Css;
        }

        IFileProvider files = environment.WebRootFileProvider;
        IChangeToken token = files.Watch(path);
        IFileInfo file = files.GetFileInfo(path);
        string? css = null;
        if (file.Exists)
        {
            using StreamReader reader = new(file.CreateReadStream());
            css = Minify(reader.ReadToEnd());
        }

        _cache[path] = (css, token);
        return css;
    }

    /// <summary>
    /// Drops comments and collapses whitespace. Neither stylesheet has url() or strings that need it kept, and
    /// "&lt;/" is escaped so the text can't close the style element.
    /// </summary>
    public static string Minify(string css) =>
        Whitespace().Replace(Comments().Replace(css, string.Empty), " ").Replace("</", "<\\/").Trim();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comments();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
