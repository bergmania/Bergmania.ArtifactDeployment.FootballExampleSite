namespace FootballClub.Features.MediaFiles;

/// <summary>
/// Reads replaceable-media.sha256: lines of "sha256  relative/path" for media files earlier versions shipped.
/// </summary>
internal static class ReplaceableMedia
{
    private const string ResourceName = "FootballClub.replaceable-media.sha256";

    public static ILookup<string, string> Load()
    {
        using Stream? stream = typeof(ReplaceableMedia).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            return Array.Empty<(string Path, string Hash)>().ToLookup(e => e.Path, e => e.Hash);
        }

        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd()).ToLookup(e => e.Path, e => e.Hash, StringComparer.OrdinalIgnoreCase);
    }

    internal static IEnumerable<(string Path, string Hash)> Parse(string content)
    {
        foreach (string line in content.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            string[] parts = trimmed.Split("  ", 2, StringSplitOptions.TrimEntries);
            if (parts.Length == 2)
            {
                yield return (parts[1], parts[0].ToLowerInvariant());
            }
        }
    }
}
