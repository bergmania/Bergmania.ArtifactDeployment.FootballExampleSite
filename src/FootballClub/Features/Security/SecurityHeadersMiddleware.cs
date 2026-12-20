namespace FootballClub.Features.Security;

/// <summary>
/// Adds the baseline security headers to every response. A full Content-Security-Policy is left out on purpose:
/// output-cached pages can't carry per-request nonces, so it needs its own rollout in report-only mode first.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    // One year. No includeSubDomains: the parent domain has hosts this site doesn't control.
    private const string StrictTransportSecurity = "max-age=31536000";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            IHeaderDictionary headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";

            // Stops other sites from framing the login and register pages. The backoffice frames itself, so 'self'.
            if (!headers.ContainsKey("Content-Security-Policy"))
            {
                headers.ContentSecurityPolicy = "frame-ancestors 'self'";
            }

            headers.XFrameOptions = "SAMEORIGIN";

            if (context.Request.IsHttps && !IsLocal(context.Request.Host.Host))
            {
                headers.StrictTransportSecurity = StrictTransportSecurity;
            }

            return Task.CompletedTask;
        });

        return next(context);
    }

    private static bool IsLocal(string host) =>
        host is "localhost" or "127.0.0.1" or "[::1]" || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);
}
