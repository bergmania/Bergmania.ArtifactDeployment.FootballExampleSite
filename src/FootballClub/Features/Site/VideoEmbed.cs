using System.Text.RegularExpressions;

namespace FootballClub.Features.Site;

/// <summary>
/// Turns a YouTube or Vimeo link an editor pasted into an embed URL the video dialog can frame.
/// Anything else, including non-https and script URLs, gives null so nothing is rendered.
/// YouTube uses the privacy-enhanced youtube-nocookie.com host, which sets no cookies until playback.
/// </summary>
public static partial class VideoEmbed
{
    public static string? EmbedUrl(string? url)
    {
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        string host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
        string? id = host.ToLowerInvariant() switch
        {
            "youtube.com" or "m.youtube.com" or "youtube-nocookie.com" => YouTubeId(uri),
            "youtu.be" => uri.AbsolutePath.Trim('/'),
            "vimeo.com" or "player.vimeo.com" => VimeoId(uri),
            _ => null,
        };

        if (id is null || !SafeId().IsMatch(id))
        {
            return null;
        }

        return host.Contains("vimeo", StringComparison.OrdinalIgnoreCase)
            ? $"https://player.vimeo.com/video/{id}?autoplay=1&dnt=1"
            : $"https://www.youtube-nocookie.com/embed/{id}?autoplay=1&rel=0";
    }

    private static string? YouTubeId(Uri uri)
    {
        string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments is ["embed" or "shorts" or "live", var id, ..])
        {
            return id;
        }

        foreach (string pair in uri.Query.TrimStart('?').Split('&'))
        {
            if (pair.StartsWith("v=", StringComparison.Ordinal))
            {
                return Uri.UnescapeDataString(pair[2..]);
            }
        }

        return null;
    }

    private static string? VimeoId(Uri uri) =>
        uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault(s => s.All(char.IsAsciiDigit));

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex SafeId();
}
