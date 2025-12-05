using RateLimiterApi.Models;
using RateLimiterApi.Services;

namespace RateLimiterApi.Services.Algorithms;

public class TokenBucketAlgorithm : IRateLimitAlgorithm
{
    private readonly RedisRateLimitStore _store;
    private readonly ILogger<TokenBucketAlgorithm> _logger;

    public RateLimitAlgorithmType AlgorithmType => RateLimitAlgorithmType.TokenBucket;

    public TokenBucketAlgorithm(RedisRateLimitStore store, ILogger<TokenBucketAlgorithm> logger)
    {
        _store = store;
        _logger = logger;
    }

    public async Task<RateLimitResult> CheckLimitAsync(string key, int limit, int windowSeconds)
    {
        var bucket = await _store.GetTokenBucketAsync(key);
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Initialize bucket if it doesn't exist
        if (bucket == null)
        {
            bucket = new TokenBucketData
            {
                Tokens = limit,
                Capacity = limit,
                RefillRate = limit / windowSeconds, // Tokens per second
                LastRefill = now
            };
            await _store.SetTokenBucketAsync(key, bucket.Tokens, bucket.Capacity, bucket.RefillRate, windowSeconds);
        }
        else
        {
            // Refill tokens based on time elapsed
            var timeElapsed = now - bucket.LastRefill;
            var tokensToAdd = timeElapsed * bucket.RefillRate;
            bucket.Tokens = Math.Min(bucket.Capacity, bucket.Tokens + tokensToAdd);
            bucket.LastRefill = now;

            await _store.SetTokenBucketAsync(key, bucket.Tokens, bucket.Capacity, bucket.RefillRate, windowSeconds);
        }

        // Check if we have tokens available
        if (bucket.Tokens >= 1)
        {
            // Consume one token
            bucket.Tokens -= 1;
            await _store.SetTokenBucketAsync(key, bucket.Tokens, bucket.Capacity, bucket.RefillRate, windowSeconds);

            // Calculate when bucket will be full again (reset time)
            var tokensNeeded = bucket.Capacity - bucket.Tokens;
            var secondsUntilFull = tokensNeeded / bucket.RefillRate;
            var resetAt = DateTime.UtcNow.AddSeconds(Math.Ceiling(secondsUntilFull));

            return new RateLimitResult
            {
                IsAllowed = true,
                RemainingRequests = (int)Math.Floor(bucket.Tokens),
                Limit = (int)bucket.Capacity,
                ResetAt = resetAt,
                RetryAfterSeconds = 0
            };
        }

        // No tokens available
        var tokensNeededForOne = 1.0;
        var secondsUntilToken = tokensNeededForOne / bucket.RefillRate;
        var retryAfter = (int)Math.Ceiling(secondsUntilToken);

        return new RateLimitResult
        {
            IsAllowed = false,
            RemainingRequests = 0,
            Limit = (int)bucket.Capacity,
            ResetAt = DateTime.UtcNow.AddSeconds(retryAfter),
            RetryAfterSeconds = retryAfter
        };
    }

    public async Task<int> GetRemainingAsync(string key, int limit, int windowSeconds)
    {
        var bucket = await _store.GetTokenBucketAsync(key);
        
        if (bucket == null)
        {
            return limit;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var timeElapsed = now - bucket.LastRefill;
        var tokensToAdd = timeElapsed * bucket.RefillRate;
        var currentTokens = Math.Min(bucket.Capacity, bucket.Tokens + tokensToAdd);

        return Math.Max(0, (int)Math.Floor(currentTokens));
    }
}

