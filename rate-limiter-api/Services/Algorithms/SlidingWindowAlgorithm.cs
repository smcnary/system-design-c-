using RateLimiterApi.Models;
using RateLimiterApi.Services;

namespace RateLimiterApi.Services.Algorithms;

public class SlidingWindowAlgorithm : IRateLimitAlgorithm
{
    private readonly RedisRateLimitStore _store;
    private readonly ILogger<SlidingWindowAlgorithm> _logger;

    public RateLimitAlgorithmType AlgorithmType => RateLimitAlgorithmType.SlidingWindow;

    public SlidingWindowAlgorithm(RedisRateLimitStore store, ILogger<SlidingWindowAlgorithm> logger)
    {
        _store = store;
        _logger = logger;
    }

    public async Task<RateLimitResult> CheckLimitAsync(string key, int limit, int windowSeconds)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var windowStart = now - windowSeconds;

        // Remove old entries outside the window
        await _store.RemoveRangeByScoreAsync(key, 0, windowStart);

        // Count requests in current window
        var currentCount = await _store.CountInRangeAsync(key, windowStart, now);

        if (currentCount >= limit)
        {
            // Get oldest entry to calculate reset time
            var oldestEntryTime = await GetOldestEntryTimeAsync(key, windowStart);
            var resetAt = oldestEntryTime.HasValue
                ? DateTimeOffset.FromUnixTimeSeconds((long)oldestEntryTime.Value + windowSeconds).DateTime
                : DateTime.UtcNow.AddSeconds(windowSeconds);

            var retryAfter = resetAt > DateTime.UtcNow
                ? (int)(resetAt - DateTime.UtcNow).TotalSeconds
                : 1;

            return new RateLimitResult
            {
                IsAllowed = false,
                RemainingRequests = 0,
                Limit = limit,
                ResetAt = resetAt,
                RetryAfterSeconds = retryAfter
            };
        }

        // Add current request
        await _store.AddToSortedSetAsync(key, now, windowSeconds);

        // Calculate remaining requests
        var remaining = limit - (int)currentCount - 1;

        // Calculate reset time (when oldest entry in window expires)
        var oldestTime = await GetOldestEntryTimeAsync(key, windowStart);
        var reset = oldestTime.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds((long)oldestTime.Value + windowSeconds).DateTime
            : DateTime.UtcNow.AddSeconds(windowSeconds);

        return new RateLimitResult
        {
            IsAllowed = true,
            RemainingRequests = remaining,
            Limit = limit,
            ResetAt = reset,
            RetryAfterSeconds = 0
        };
    }

    public async Task<int> GetRemainingAsync(string key, int limit, int windowSeconds)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var windowStart = now - windowSeconds;

        await _store.RemoveRangeByScoreAsync(key, 0, windowStart);
        var currentCount = await _store.CountInRangeAsync(key, windowStart, now);

        return Math.Max(0, limit - (int)currentCount);
    }

    private async Task<double?> GetOldestEntryTimeAsync(string key, double windowStart)
    {
        // This is a simplified version - in production, you'd use Redis SortedSetRangeByScore
        // For now, we'll return null and use windowSeconds as fallback
        return null;
    }
}

