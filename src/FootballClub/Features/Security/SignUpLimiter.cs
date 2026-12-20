using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace FootballClub.Features.Security;

/// <summary>Caps how many member accounts one IP address can create per hour.</summary>
public sealed class SignUpLimiter(IOptions<SpamProtectionOptions> options) : IDisposable
{
    private readonly PartitionedRateLimiter<HttpContext> _limiter = PostLimits.CreateSignUpLimiter(options.Value);

    /// <summary>Counts a sign-up; false when this address has used up its sign-ups for now.</summary>
    public bool TryAcquire(HttpContext context)
    {
        using RateLimitLease lease = _limiter.AttemptAcquire(context);
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
