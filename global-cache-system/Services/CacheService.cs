using GlobalCacheSystem.Models;
using System.Text.Json;
using System.Collections.Concurrent;

namespace GlobalCacheSystem.Services;

public class CacheService : ICacheService
{
    private readonly RedisCacheStore _store;
    private readonly ILogger<CacheService> _logger;
    private readonly ConcurrentDictionary<string, long> _operationCounters;
    private readonly ConcurrentDictionary<string, long> _hitCounters;
    private readonly ConcurrentDictionary<string, long> _missCounters;

    public CacheService(RedisCacheStore store, ILogger<CacheService> logger)
    {
        _store = store;
        _logger = logger;
        _operationCounters = new ConcurrentDictionary<string, long>();
        _hitCounters = new ConcurrentDictionary<string, long>();
        _missCounters = new ConcurrentDictionary<string, long>();
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        IncrementCounter("get");
        var json = await _store.GetAsync(key);
        
        if (json == null)
        {
            IncrementCounter("miss");
            return default(T);
        }

        IncrementCounter("hit");
        
        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deserializing value for key: {Key}", key);
            return default(T);
        }
    }

    public async Task<bool> SetAsync<T>(string key, T value, TimeSpan? ttl = null)
    {
        IncrementCounter("set");
        
        try
        {
            var json = JsonSerializer.Serialize(value);
            return await _store.SetAsync(key, json, ttl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error serializing value for key: {Key}", key);
            return false;
        }
    }

    public async Task<bool> DeleteAsync(string key)
    {
        IncrementCounter("delete");
        return await _store.DeleteAsync(key);
    }

    public async Task<bool> ExistsAsync(string key)
    {
        return await _store.ExistsAsync(key);
    }

    public async Task<Dictionary<string, T?>> GetMultipleAsync<T>(IEnumerable<string> keys)
    {
        IncrementCounter("get_multiple");
        var jsonValues = await _store.GetMultipleAsync(keys);
        var result = new Dictionary<string, T?>();

        foreach (var kvp in jsonValues)
        {
            if (kvp.Value == null)
            {
                IncrementCounter("miss");
                result[kvp.Key] = default(T);
            }
            else
            {
                IncrementCounter("hit");
                try
                {
                    result[kvp.Key] = JsonSerializer.Deserialize<T>(kvp.Value);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error deserializing value for key: {Key}", kvp.Key);
                    result[kvp.Key] = default(T);
                }
            }
        }

        return result;
    }

    public async Task<bool> SetMultipleAsync<T>(Dictionary<string, T> items, TimeSpan? ttl = null)
    {
        IncrementCounter("set_multiple");
        
        try
        {
            var jsonItems = items.ToDictionary(
                kvp => kvp.Key,
                kvp => JsonSerializer.Serialize(kvp.Value)
            );

            return await _store.SetMultipleAsync(jsonItems, ttl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error serializing multiple values");
            return false;
        }
    }

    public async Task<long> DeleteMultipleAsync(IEnumerable<string> keys)
    {
        IncrementCounter("delete_multiple");
        return await _store.DeleteMultipleAsync(keys);
    }

    public async Task<List<string>> GetKeysAsync(string pattern = "*")
    {
        return await _store.GetKeysAsync(pattern);
    }

    public async Task<CacheStatistics> GetStatisticsAsync()
    {
        var totalKeys = await _store.GetTotalKeysAsync();
        var getOps = GetCounter("get");
        var setOps = GetCounter("set");
        var deleteOps = GetCounter("delete");
        var hits = GetCounter("hit");
        var misses = GetCounter("miss");
        var totalOps = getOps + setOps + deleteOps;

        var hitRate = totalOps > 0 ? (double)hits / (getOps > 0 ? getOps : 1) : 0;
        var missRate = totalOps > 0 ? (double)misses / (getOps > 0 ? getOps : 1) : 0;

        return new CacheStatistics
        {
            TotalKeys = totalKeys,
            MemoryUsage = 0, // Redis memory info requires INFO command
            HitRate = Math.Round(hitRate * 100, 2),
            MissRate = Math.Round(missRate * 100, 2),
            OperationsCount = totalOps,
            GetOperations = getOps,
            SetOperations = setOps,
            DeleteOperations = deleteOps,
            CalculatedAt = DateTime.UtcNow
        };
    }

    public async Task<bool> ClearAsync()
    {
        IncrementCounter("clear");
        return await _store.ClearAsync();
    }

    private void IncrementCounter(string operation)
    {
        _operationCounters.AddOrUpdate(operation, 1, (key, value) => value + 1);
    }

    private long GetCounter(string operation)
    {
        return _operationCounters.TryGetValue(operation, out var value) ? value : 0;
    }
}

