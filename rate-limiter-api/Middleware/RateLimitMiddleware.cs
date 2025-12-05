using Microsoft.Extensions.Options;
using RateLimiterApi.Configuration;
using RateLimiterApi.Services;

namespace RateLimiterApi.Middleware;

public class RateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitMiddleware> _logger;
    private readonly RateLimitOptions _options;

    public RateLimitMiddleware(RequestDelegate next, ILogger<RateLimitMiddleware> logger, IOptions<RateLimitOptions> options)
    {
        _next = next;
        _logger = logger;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context, IRateLimiterService rateLimiterService)
    {
        // Skip rate limiting for management endpoints
        if (context.Request.Path.StartsWithSegments("/api/rules") || 
            context.Request.Path.StartsWithSegments("/api/status"))
        {
            await _next(context);
            return;
        }

        var identifier = GetRouteIdentifier(context);
        var clientKey = rateLimiterService.GetClientKey(context, "{ip}");

        var result = await rateLimiterService.CheckLimitAsync(identifier, clientKey);

        if (_options.EnableRateLimitHeaders)
        {
            context.Response.Headers.Append("X-RateLimit-Limit", result.Limit.ToString());
            context.Response.Headers.Append("X-RateLimit-Remaining", result.RemainingRequests.ToString());
            
            if (result.ResetAt.HasValue)
            {
                context.Response.Headers.Append("X-RateLimit-Reset", 
                    ((DateTimeOffset)result.ResetAt.Value).ToUnixTimeSeconds().ToString());
            }
        }

        if (!result.IsAllowed)
        {
            _logger.LogWarning(
                "Rate limit exceeded for {Identifier} from {ClientKey}. Limit: {Limit}, RetryAfter: {RetryAfter}s",
                identifier, clientKey, result.Limit, result.RetryAfterSeconds);

            context.Response.StatusCode = 429; // Too Many Requests
            context.Response.Headers.Append("Retry-After", result.RetryAfterSeconds.ToString());

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Rate limit exceeded",
                limit = result.Limit,
                remaining = result.RemainingRequests,
                retryAfter = result.RetryAfterSeconds,
                resetAt = result.ResetAt
            });

            return;
        }

        await _next(context);
    }

    private string GetRouteIdentifier(HttpContext context)
    {
        // Use path as identifier, or can be configured per route
        var path = context.Request.Path.Value ?? "/";
        var method = context.Request.Method;

        // Normalize path (remove trailing slashes, etc.)
        path = path.TrimEnd('/');
        if (string.IsNullOrEmpty(path))
        {
            path = "/";
        }

        return $"{method}:{path}";
    }
}

