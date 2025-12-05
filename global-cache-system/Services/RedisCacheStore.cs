using StackExchange.Redis;
using System.Text.Json;

namespace GlobalCacheSystem.Services;

public class RedisCacheStore
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisCacheStore> _logger;
    private readonly string _keyPrefix;

    public RedisCacheStore(IConnectionMultiplexer redis, ILogger<RedisCacheStore> logger, string keyPrefix = "cache")
    {
        _database = redis.GetDatabase();
        _logger = logger;
        _keyPrefix = keyPrefix;
    }

    public async Task<string?> GetAsync(string key)
    {
        var fullKey = GetFullKey(key);
        try
        {
            var value = await _database.StringGetAsync(fullKey);
            return value.HasValue ? value.ToString() : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting key: {Key}", fullKey);
            return null;
        }
    }

    public async Task<bool> SetAsync(string key, string value, TimeSpan? ttl = null)
    {
        var fullKey = GetFullKey(key);
        try
        {
            if (ttl.HasValue)
            {
                return await _database.StringSetAsync(fullKey, value, ttl.Value);
            }
            return await _database.StringSetAsync(fullKey, value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting key: {Key}", fullKey);
            return false;
        }
    }

    public async Task<bool> DeleteAsync(string key)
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

    public async Task<bool> ExistsAsync(string key)
    {
        var fullKey = GetFullKey(key);
        try
        {
            return await _database.KeyExistsAsync(fullKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking existence of key: {Key}", fullKey);
            return false;
        }
    }

    public async Task<Dictionary<string, string?>> GetMultipleAsync(IEnumerable<string> keys)
    {
        var result = new Dictionary<string, string?>();
        var fullKeys = keys.Select(k => (RedisKey)GetFullKey(k)).ToArray();

        try
        {
            var values = await _database.StringGetAsync(fullKeys);
            
            for (int i = 0; i < fullKeys.Length; i++)
            {
                var originalKey = keys.ElementAt(i);
                result[originalKey] = values[i].HasValue ? values[i].ToString() : null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting multiple keys");
        }

        return result;
    }

    public async Task<bool> SetMultipleAsync(Dictionary<string, string> items, TimeSpan? ttl = null)
    {
        try
        {
            var keyValuePairs = items.Select(kvp => new KeyValuePair<RedisKey, RedisValue>(
                GetFullKey(kvp.Key),
                kvp.Value
            )).ToArray();

            var success = await _database.StringSetAsync(keyValuePairs);

            if (success && ttl.HasValue)
            {
                var tasks = keyValuePairs.Select(kvp => _database.KeyExpireAsync(kvp.Key, ttl.Value));
                await Task.WhenAll(tasks);
            }

            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting multiple keys");
            return false;
        }
    }

    public async Task<long> DeleteMultipleAsync(IEnumerable<string> keys)
    {
        var fullKeys = keys.Select(k => (RedisKey)GetFullKey(k)).ToArray();
        try
        {
            return await _database.KeyDeleteAsync(fullKeys);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting multiple keys");
            return 0;
        }
    }

    public async Task<List<string>> GetKeysAsync(string pattern = "*")
    {
        var server = _database.Multiplexer.GetServer(_database.Multiplexer.GetEndPoints().First());
        var keys = new List<string>();

        try
        {
            var searchPattern = GetFullKey(pattern);
            await foreach (var key in server.KeysAsync(pattern: searchPattern))
            {
                var originalKey = key.ToString().Replace($"{_keyPrefix}:", "");
                keys.Add(originalKey);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting keys with pattern: {Pattern}", pattern);
        }

        return keys;
    }

    public async Task<long> GetTotalKeysAsync()
    {
        var server = _database.Multiplexer.GetServer(_database.Multiplexer.GetEndPoints().First());
        try
        {
            var pattern = GetFullKey("*");
            var count = 0L;
            await foreach (var _ in server.KeysAsync(pattern: pattern))
            {
                count++;
            }
            return count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error counting keys");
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

    public async Task<bool> ClearAsync()
    {
        try
        {
            var server = _database.Multiplexer.GetServer(_database.Multiplexer.GetEndPoints().First());
            var pattern = GetFullKey("*");
            var keys = new List<RedisKey>();

            await foreach (var key in server.KeysAsync(pattern: pattern))
            {
                keys.Add(key);
            }

            if (keys.Count > 0)
            {
                return await _database.KeyDeleteAsync(keys.ToArray()) > 0;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing cache");
            return false;
        }
    }

    private string GetFullKey(string key)
    {
        return $"{_keyPrefix}:{key}";
    }
}

