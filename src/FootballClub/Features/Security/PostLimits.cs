using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace FootballClub.Features.Security;

/// <summary>
/// Per-IP limits on front-end form posts and on new member accounts. On Umbraco Cloud the client address comes from
/// Cloudflare's CF-Connecting-IP header (Umbraco.Cloud.Cms sets up the forwarded headers), so each visitor gets their
/// own count. The counts live in memory on each server; behind a load balancer the limit applies per server.
/// </summary>
public static class PostLimits
{
    /// <summary>
    /// Every POST counts against its IP address, except the backoffice's management APIs (Umbraco's own under
    /// /umbraco/management, and packages' under /umbraco/{package}/management), which post a lot and sit behind the
    /// backoffice login. Surface controllers and Umbraco Forms post to the page's own URL, but can also be reached under
    /// /umbraco/surface and /umbraco/forms, so the limit isn't tied to an endpoint or to the site's own paths. Reads are
    /// never limited. A request without a client address (only in-process tests) isn't limited rather than sharing
    /// one count with every other such request.
    /// </summary>
    public static PartitionedRateLimiter<HttpContext> CreatePostLimiter(SpamProtectionOptions options) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            IsLimitedPost(context.Request) && ClientKey(context) is { } client
                ? RateLimitPartition.GetFixedWindowLimiter(client, _ => Window(options.PostsPerMinute, TimeSpan.FromMinutes(1)))
                : RateLimitPartition.GetNoLimiter(string.Empty));

    /// <summary>New member accounts per IP address.</summary>
    public static PartitionedRateLimiter<HttpContext> CreateSignUpLimiter(SpamProtectionOptions options) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            ClientKey(context) is { } client
                ? RateLimitPartition.GetFixedWindowLimiter(client, _ => Window(options.SignUpsPerHour, TimeSpan.FromHours(1)))
                : RateLimitPartition.GetNoLimiter(string.Empty));

    public static bool IsLimitedPost(HttpRequest request) =>
        HttpMethods.IsPost(request.Method) && !IsBackofficeApi(request.Path);

    private static bool IsBackofficeApi(PathString path)
    {
        if (!path.StartsWithSegments("/umbraco", StringComparison.OrdinalIgnoreCase, out PathString rest))
        {
            return false;
        }

        string[] segments = rest.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        return segments.Length > 0 && segments[0].Equals("management", StringComparison.OrdinalIgnoreCase)
            || segments.Length > 1 && segments[1].Equals("management", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address
            ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString()
            : null;

    private static FixedWindowRateLimiterOptions Window(int permits, TimeSpan window) =>
        new() { PermitLimit = Math.Max(1, permits), Window = window, QueueLimit = 0, AutoReplenishment = true };
}
