using RateLimiterApi.Models;
using RateLimiterApi.Services;

namespace RateLimiterApi.Services.Algorithms;

public class FixedWindowAlgorithm : IRateLimitAlgorithm
{
    private readonly RedisRateLimitStore _store;
    private readonly ILogger<FixedWindowAlgorithm> _logger;

    public RateLimitAlgorithmType AlgorithmType => RateLimitAlgorithmType.FixedWindow;

    public FixedWindowAlgorithm(RedisRateLimitStore store, ILogger<FixedWindowAlgorithm> logger)
    {
        _store = store;
        _logger = logger;
    }

    public async Task<RateLimitResult> CheckLimitAsync(string key, int limit, int windowSeconds)
    {
        var currentCount = await _store.GetCounterAsync(key);
        var ttl = await _store.GetTimeToLiveAsync(key);

        // If key doesn't exist or expired, start new window
        if (currentCount == 0 || !ttl.HasValue)
        {
            await _store.IncrementCounterAsync(key, windowSeconds);
            var newTtl = await _store.GetTimeToLiveAsync(key);

            return new RateLimitResult
            {
                IsAllowed = true,
                RemainingRequests = limit - 1,
                Limit = limit,
                ResetAt = DateTime.UtcNow.AddSeconds(newTtl?.TotalSeconds ?? windowSeconds),
                RetryAfterSeconds = 0
            };
        }

        if (currentCount >= limit)
        {
            var resetAt = DateTime.UtcNow.AddSeconds(ttl.Value.TotalSeconds);
            return new RateLimitResult
            {
                IsAllowed = false,
                RemainingRequests = 0,
                Limit = limit,
                ResetAt = resetAt,
                RetryAfterSeconds = (int)ttl.Value.TotalSeconds
            };
        }

        await _store.IncrementCounterAsync(key, windowSeconds);
        var updatedTtl = await _store.GetTimeToLiveAsync(key);

        return new RateLimitResult
        {
            IsAllowed = true,
            RemainingRequests = limit - (int)currentCount - 1,
            Limit = limit,
            ResetAt = DateTime.UtcNow.AddSeconds(updatedTtl?.TotalSeconds ?? windowSeconds),
            RetryAfterSeconds = 0
        };
    }

    public async Task<int> GetRemainingAsync(string key, int limit, int windowSeconds)
    {
        var currentCount = await _store.GetCounterAsync(key);
        return Math.Max(0, limit - (int)currentCount);
    }
}

