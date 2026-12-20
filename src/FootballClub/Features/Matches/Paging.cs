using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace FootballClub.Features.Matches;

/// <summary>
/// The page a list page shows, from its <c>page</c> query string value. Anything that isn't a whole number from 1 up
/// means page 1. <see cref="PagingOutputCacheVaryBy"/> gives each page its own output cache entry.
/// </summary>
public sealed record Paging(int Page, int PageSize)
{
    public const string QueryKey = "page";
    public const int DefaultPageSize = 20;

    public int Skip => (Page - 1) * PageSize;

    public static Paging From(HttpRequest request, int pageSize = DefaultPageSize) =>
        new(int.TryParse(request.Query[QueryKey], NumberStyles.None, CultureInfo.InvariantCulture, out int page) && page > 0 ? page : 1, pageSize);

    public int PageCount(int total) => Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));

    /// <summary>Past the last page, which a list page answers with 404.</summary>
    public bool IsBeyond(int total) => Page > PageCount(total);
}
