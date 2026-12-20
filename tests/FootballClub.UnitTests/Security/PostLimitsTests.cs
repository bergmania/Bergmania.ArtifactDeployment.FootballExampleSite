using System.Net;
using System.Threading.RateLimiting;
using FootballClub.Features.Security;
using Microsoft.AspNetCore.Http;

namespace FootballClub.UnitTests.Security;

public sealed class PostLimitsTests
{
    private static HttpContext Request(string method, string path, string ip = "203.0.113.7")
    {
        DefaultHttpContext context = new();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        return context;
    }

    private static bool Acquire(PartitionedRateLimiter<HttpContext> limiter, HttpContext context)
    {
        using RateLimitLease lease = limiter.AttemptAcquire(context);
        return lease.IsAcquired;
    }

    [Test]
    public async Task CreatePostLimiter_PostsOverTheLimit_AreRejected()
    {
        using PartitionedRateLimiter<HttpContext> limiter = PostLimits.CreatePostLimiter(new SpamProtectionOptions { PostsPerMinute = 3 });

        bool[] results = [.. Enumerable.Range(0, 4).Select(_ => Acquire(limiter, Request("POST", "/log-ind/")))];

        await Assert.That(results).IsEquivalentTo([true, true, true, false], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task CreatePostLimiter_OtherAddress_HasItsOwnCount()
    {
        using PartitionedRateLimiter<HttpContext> limiter = PostLimits.CreatePostLimiter(new SpamProtectionOptions { PostsPerMinute = 1 });

        Acquire(limiter, Request("POST", "/log-ind/"));

        await Assert.That(Acquire(limiter, Request("POST", "/log-ind/"))).IsFalse();
        await Assert.That(Acquire(limiter, Request("POST", "/log-ind/", "198.51.100.2"))).IsTrue();
    }

    [Test]
    public async Task CreatePostLimiter_Ipv4MappedAddress_CountsAsTheIpv4Address()
    {
        using PartitionedRateLimiter<HttpContext> limiter = PostLimits.CreatePostLimiter(new SpamProtectionOptions { PostsPerMinute = 1 });

        Acquire(limiter, Request("POST", "/log-ind/", "203.0.113.7"));

        await Assert.That(Acquire(limiter, Request("POST", "/log-ind/", "::ffff:203.0.113.7"))).IsFalse();
    }

    [Test]
    [Arguments("GET", "/log-ind/")]
    [Arguments("HEAD", "/")]
    [Arguments("POST", "/umbraco/management/api/v1/security/back-office/login")]
    [Arguments("POST", "/UMBRACO/Management/api/v1/document")]
    [Arguments("POST", "/umbraco/forms/management/api/v1/form")]
    [Arguments("POST", "/umbraco/usync/management/api/v1/import")]
    public async Task CreatePostLimiter_ReadsAndBackoffice_AreNeverLimited(string method, string path)
    {
        using PartitionedRateLimiter<HttpContext> limiter = PostLimits.CreatePostLimiter(new SpamProtectionOptions { PostsPerMinute = 1 });

        bool[] results = [.. Enumerable.Range(0, 5).Select(_ => Acquire(limiter, Request(method, path)))];

        await Assert.That(results.All(acquired => acquired)).IsTrue();
    }

    [Test]
    [Arguments("/umbraco/surface/UmbLogin/HandleLogin")]
    [Arguments("/umbraco/forms/api/v1/entries/00000000-0000-0000-0000-000000000000")]
    [Arguments("/umbraco/api/anything")]
    public async Task CreatePostLimiter_PostsUnderUmbracoOutsideTheBackoffice_AreLimited(string path)
    {
        using PartitionedRateLimiter<HttpContext> limiter = PostLimits.CreatePostLimiter(new SpamProtectionOptions { PostsPerMinute = 1 });

        Acquire(limiter, Request("POST", path));

        await Assert.That(Acquire(limiter, Request("POST", path))).IsFalse();
    }

    [Test]
    public async Task CreatePostLimiter_NoClientAddress_IsNotLimited()
    {
        using PartitionedRateLimiter<HttpContext> limiter = PostLimits.CreatePostLimiter(new SpamProtectionOptions { PostsPerMinute = 1 });
        HttpContext context = Request("POST", "/log-ind/");
        context.Connection.RemoteIpAddress = null;

        Acquire(limiter, context);

        await Assert.That(Acquire(limiter, context)).IsTrue();
    }

    [Test]
    public async Task CreateSignUpLimiter_SignUpsOverTheLimit_AreRejected()
    {
        using PartitionedRateLimiter<HttpContext> limiter = PostLimits.CreateSignUpLimiter(new SpamProtectionOptions { SignUpsPerHour = 2 });

        bool[] results = [.. Enumerable.Range(0, 3).Select(_ => Acquire(limiter, Request("POST", "/bliv-medlem/")))];

        await Assert.That(results).IsEquivalentTo([true, true, false], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}
