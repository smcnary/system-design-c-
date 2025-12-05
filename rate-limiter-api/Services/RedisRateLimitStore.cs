using StackExchange.Redis;
using System.Text.Json;

namespace RateLimiterApi.Services;

public class RedisRateLimitStore
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisRateLimitStore> _logger;
    private readonly string _keyPrefix;

    public RedisRateLimitStore(IConnectionMultiplexer redis, ILogger<RedisRateLimitStore> logger, string keyPrefix = "ratelimit")
    {
        _database = redis.GetDatabase();
        _logger = logger;
        _keyPrefix = keyPrefix;
    }

    public async Task<bool> IncrementCounterAsync(string key, int windowSeconds)
    {
        var fullKey = GetFullKey(key);
        try
        {
            var current = await _database.StringIncrementAsync(fullKey);
            if (current == 1)
            {
                // Set expiration on first increment
                await _database.KeyExpireAsync(fullKey, TimeSpan.FromSeconds(windowSeconds));
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error incrementing counter for key: {Key}", fullKey);
            return false;
        }
    }

    public async Task<long> GetCounterAsync(string key)
    {
        var fullKey = GetFullKey(key);
        try
        {
            var value = await _database.StringGetAsync(fullKey);
            return value.HasValue ? (long)value : 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting counter for key: {Key}", fullKey);
            return 0;
        }
    }

    public async Task<TimeSpan?> GetTimeToLiveAsync(string key)
    {
        var fullKey = GetFullKey(key);
        try
        {
            return await _database.KeyTimeToLiveAsync(fullKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting TTL for key: {Key}", fullKey);
            return null;
        }
    }

    public async Task<bool> AddToSortedSetAsync(string key, double score, int windowSeconds)
    {
        var fullKey = GetFullKey(key, "sorted");
        try
        {
            await _database.SortedSetAddAsync(fullKey, Guid.NewGuid().ToString(), score);
            await _database.KeyExpireAsync(fullKey, TimeSpan.FromSeconds(windowSeconds));
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding to sorted set for key: {Key}", fullKey);
            return false;
        }
    }

    public async Task<long> CountInRangeAsync(string key, double min, double max)
    {
        var fullKey = GetFullKey(key, "sorted");
        try
        {
            return await _database.SortedSetCountAsync(fullKey, min, max);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error counting in range for key: {Key}", fullKey);
            return 0;
        }
    }

    public async Task<bool> RemoveRangeByScoreAsync(string key, double min, double max)
    {
        var fullKey = GetFullKey(key, "sorted");
        try
        {
            await _database.SortedSetRemoveRangeByScoreAsync(fullKey, min, max);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing range for key: {Key}", fullKey);
            return false;
        }
    }

    public async Task<bool> SetTokenBucketAsync(string key, double tokens, double capacity, int refillRate, int windowSeconds)
    {
        var fullKey = GetFullKey(key, "tokenbucket");
        try
        {
            var bucket = new
            {
                Tokens = tokens,
                Capacity = capacity,
                RefillRate = refillRate,
                LastRefill = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            var json = JsonSerializer.Serialize(bucket);
            await _database.StringSetAsync(fullKey, json, TimeSpan.FromSeconds(windowSeconds * 2));
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting token bucket for key: {Key}", fullKey);
            return false;
        }
    }

    public async Task<TokenBucketData?> GetTokenBucketAsync(string key)
    {
        var fullKey = GetFullKey(key, "tokenbucket");
        try
        {
            var value = await _database.StringGetAsync(fullKey);
            if (!value.HasValue)
                return null;

            return JsonSerializer.Deserialize<TokenBucketData>(value!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting token bucket for key: {Key}", fullKey);
            return null;
        }
    }

    public async Task<bool> DeleteKeyAsync(string key)
    {
        var fullKey = GetFullKey(key);
        try
        {
            return await _database.KeyDeleteAsync(fullKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting key: {Key}", fullKey);
            return false;
        }
    }

    private string GetFullKey(string key, string? suffix = null)
    {
        var fullKey = $"{_keyPrefix}:{key}";
        if (!string.IsNullOrEmpty(suffix))
        {
            fullKey += $":{suffix}";
        }
        return fullKey;
    }
}

public class TokenBucketData
{
    public double Tokens { get; set; }
    public double Capacity { get; set; }
    public int RefillRate { get; set; }
    public long LastRefill { get; set; }
}

