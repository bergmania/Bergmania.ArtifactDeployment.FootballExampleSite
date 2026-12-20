using System.Collections.Concurrent;
using FootballClub.Features.Site;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Matches;

/// <summary>
/// A light, in-memory schedule of each fixtures page's matches: key, kick-off, whether it has a result and the
/// cultures it's published in. The front page and the fixtures and results pages ask it for the few matches they
/// show and load only those, so they cost the same with 10 matches as with 10,000, and the matches themselves don't
/// need to sit in the content cache. A fixtures page's schedule is read from the database in pages the first time
/// it's asked for, and dropped when one of its matches changes (<see cref="MatchScheduleInvalidator"/>). Drafts and
/// preview aren't part of it: it only knows published values.
/// </summary>
public sealed class MatchSchedule(
    IContentService contentService,
    IPublishedContentCache contentCache,
    IVariationContextAccessor variationContextAccessor,
    IOptions<MatchOptions> options)
{
    private const int ReadPageSize = 500;

    // Only what the schedule needs, so a page of matches doesn't load their reports and images.
    private static readonly string[] ReadProperties = ["kickOff", "homeScore", "awayScore"];

    private readonly ConcurrentDictionary<Guid, Lazy<IReadOnlyList<MatchEntry>>> _schedules = new();

    /// <summary>Matches per page on the fixtures and results pages.</summary>
    public int PageSize => Math.Max(1, options.Value.PageSize);

    public MatchList<Match> Upcoming(IPublishedContent? fixtures, DateTimeOffset now, int skip, int take) =>
        Load(fixtures, entries => MatchQueries.Upcoming(entries, Culture, now, skip, take));

    public MatchList<Match> Played(IPublishedContent? fixtures, int skip, int take) =>
        Load(fixtures, entries => MatchQueries.Played(entries, Culture, skip, take));

    /// <summary>Drops one fixtures page's schedule, so the next request reads it again.</summary>
    public void Invalidate(Guid fixturesKey) => _schedules.TryRemove(fixturesKey, out _);

    public void InvalidateAll() => _schedules.Clear();

    private string? Culture => variationContextAccessor.VariationContext?.Culture;

    private MatchList<Match> Load(IPublishedContent? fixtures, Func<IReadOnlyList<MatchEntry>, MatchList<MatchEntry>> query)
    {
        if (fixtures is null)
        {
            return new MatchList<Match>([], 0);
        }

        IReadOnlyList<MatchEntry> entries = _schedules
            // PublicationOnly: a failed read isn't cached, so a passing database hiccup doesn't stick to the page.
            .GetOrAdd(fixtures.Key, _ => new Lazy<IReadOnlyList<MatchEntry>>(() => Read(fixtures.Id), LazyThreadSafetyMode.PublicationOnly))
            .Value;
        MatchList<MatchEntry> page = query(entries);

        // A match can leave the published cache before the schedule hears about it; it just drops out of this page.
        List<Match> matches = [.. page.Items.Select(e => contentCache.GetById(e.Key)).OfType<Match>()];
        return new MatchList<Match>(matches, page.Total);
    }

    private List<MatchEntry> Read(int fixturesId)
    {
        List<MatchEntry> entries = [];
        long pageIndex = 0;
        long total;
        do
        {
            foreach (IContent content in contentService.GetPagedChildren(fixturesId, pageIndex++, ReadPageSize, out total, ReadProperties, filter: null, ordering: null, loadTemplates: false))
            {
                if (content.ContentType.Alias != Match.ModelTypeAlias || !content.Published || content.Trashed)
                {
                    continue;
                }

                if (content.GetValue<DateTime?>("kickOff", published: true) is not { } kickOff)
                {
                    continue;
                }

                bool played = content.GetValue<int?>("homeScore", published: true) is not null
                    && content.GetValue<int?>("awayScore", published: true) is not null;
                HashSet<string> cultures = content.ContentType.VariesByCulture()
                    ? new HashSet<string>(content.PublishedCultures, StringComparer.OrdinalIgnoreCase)
                    : new HashSet<string>([string.Empty], StringComparer.OrdinalIgnoreCase);
                entries.Add(new MatchEntry(content.Key, SiteExtensions.InCopenhagen(kickOff), played, cultures));
            }
        }
        while (pageIndex * ReadPageSize < total);

        return entries;
    }
}
