using System.Security.Cryptography;
using System.Text;

namespace FootballClub.Features.Clubs;

/// <summary>
/// Links a club to its root media folder through a key derived from the club's key, so the link can't be
/// changed by renaming a node. tools/multiclub/generate_clubs.py derives the same key (UUID v5, RFC 4122).
/// </summary>
internal static class ClubMediaFolder
{
    private static readonly Guid Namespace = new("6f1c7f0e-5b8e-4d3a-9b8a-2a1f0c5d7e11");

    /// <summary>
    /// A club's own fallback folder at the media root, which its group gets as media start node while the club's
    /// folder can't be used. One per club, so blocked clubs never share what their editors upload there.
    /// </summary>
    public static Guid LockedKeyFor(Guid clubKey) => UuidV5(Namespace, $"locked-media:{clubKey:D}");

    public static Guid KeyFor(Guid clubKey) => UuidV5(Namespace, $"media-root:{clubKey:D}");

    internal static Guid UuidV5(Guid @namespace, string name)
    {
        byte[] namespaceBytes = @namespace.ToByteArray(bigEndian: true);
        byte[] nameBytes = Encoding.UTF8.GetBytes(name);
        byte[] input = new byte[namespaceBytes.Length + nameBytes.Length];
        namespaceBytes.CopyTo(input, 0);
        nameBytes.CopyTo(input, namespaceBytes.Length);

        byte[] hash = SHA1.HashData(input);
        byte[] bytes = hash[..16];
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }
}
