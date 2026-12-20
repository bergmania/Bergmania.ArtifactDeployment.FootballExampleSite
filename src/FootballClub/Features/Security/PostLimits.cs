using System.Net;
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
    /// Every front-end POST counts against its IP address. Surface controllers and Umbraco Forms post to the page's
    /// own URL, so the limit can't be tied to an endpoint. Reads are never limited, and neither is the backoffice.
    /// </summary>
    public static PartitionedRateLimiter<HttpContext> CreatePostLimiter(SpamProtectionOptions options) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            IsFrontEndPost(context.Request)
                ? RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => Window(options.PostsPerMinute, TimeSpan.FromMinutes(1)))
                : RateLimitPartition.GetNoLimiter(string.Empty));

    /// <summary>New member accounts per IP address.</summary>
    public static PartitionedRateLimiter<HttpContext> CreateSignUpLimiter(SpamProtectionOptions options) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => Window(options.SignUpsPerHour, TimeSpan.FromHours(1))));

    public static bool IsFrontEndPost(HttpRequest request) =>
        HttpMethods.IsPost(request.Method) && !request.Path.StartsWithSegments("/umbraco", StringComparison.OrdinalIgnoreCase);

    private static string ClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address
            ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString()
            : IPAddress.None.ToString();

    private static FixedWindowRateLimiterOptions Window(int permits, TimeSpan window) =>
        new() { PermitLimit = Math.Max(1, permits), Window = window, QueueLimit = 0, AutoReplenishment = true };
}
