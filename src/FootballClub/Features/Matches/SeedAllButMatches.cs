using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.HybridCache;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Matches;

/// <summary>
/// Seeds every document except matches into the content cache at startup, so a fresh deployment's first visitors
/// don't wait for pages to load from the database. Matches are left out: there can be thousands per club, and the
/// pages that show them ask <see cref="MatchSchedule"/> for the few they need and load only those.
/// </summary>
public sealed class SeedAllButMatches(IDocumentNavigationQueryService navigation) : IDocumentSeedKeyProvider
{
    public ISet<Guid> GetSeedKeys()
    {
        HashSet<Guid> keys = [];
        if (!navigation.TryGetRootKeys(out IEnumerable<Guid> roots))
        {
            return keys;
        }

        foreach (Guid root in roots)
        {
            keys.Add(root);
            if (navigation.TryGetDescendantsKeys(root, out IEnumerable<Guid> descendants))
            {
                keys.UnionWith(descendants);
            }

            if (navigation.TryGetDescendantsKeysOfType(root, Match.ModelTypeAlias, out IEnumerable<Guid> matches))
            {
                keys.ExceptWith(matches);
            }
        }

        return keys;
    }
}
