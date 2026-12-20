using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Primitives;
using Umbraco.Cms.Web.Website.Caching;

namespace FootballClub.Features.Matches;

/// <summary>
/// Umbraco's website output cache keys a page on its content and culture only, so without this every ?page= of a
/// list page would get whichever page was cached first.
/// </summary>
public sealed class PagingOutputCacheVaryBy : IWebsiteOutputCacheVaryByProvider
{
    public void ConfigureVaryBy(HttpContext context, CacheVaryByRules rules) =>
        rules.QueryKeys = StringValues.Concat(rules.QueryKeys, Paging.QueryKey);
}
