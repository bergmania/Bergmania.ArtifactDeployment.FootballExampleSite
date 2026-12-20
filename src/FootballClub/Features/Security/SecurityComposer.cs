using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace FootballClub.Features.Security;

public sealed class SecurityComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.Configure<UmbracoPipelineOptions>(options =>
            options.AddFilter(new UmbracoPipelineFilter("SecurityHeaders") { PrePipeline = app => app.UseMiddleware<SecurityHeadersMiddleware>() }));

        // Per-IP limits on form posts: see PostLimits. A rejected post gets 429 with Retry-After.
        builder.Services.Configure<SpamProtectionOptions>(builder.Config.GetSection(SpamProtectionOptions.Section));
        builder.Services.AddSingleton<SignUpLimiter>();
        builder.Services.AddRateLimiter(_ => { });
        builder.Services.AddOptions<RateLimiterOptions>().Configure<IOptions<SpamProtectionOptions>>((options, spam) =>
        {
            options.GlobalLimiter = PostLimits.CreatePostLimiter(spam.Value);
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                return ValueTask.CompletedTask;
            };
        });
        builder.Services.Configure<UmbracoPipelineOptions>(options =>
            options.AddFilter(new UmbracoPipelineFilter("PostLimits") { PreRouting = app => app.UseRateLimiter() }));

        // Secure on https; the local club hosts run on plain http, so not "Always".
        builder.Services.Configure<AntiforgeryOptions>(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
        builder.Services.Configure<CookieTempDataProviderOptions>(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
    }
}
