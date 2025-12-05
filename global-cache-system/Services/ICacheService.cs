using GlobalCacheSystem.Models;

namespace GlobalCacheSystem.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task<bool> SetAsync<T>(string key, T value, TimeSpan? ttl = null);
    Task<bool> DeleteAsync(string key);
    Task<bool> ExistsAsync(string key);
    Task<Dictionary<string, T?>> GetMultipleAsync<T>(IEnumerable<string> keys);
    Task<bool> SetMultipleAsync<T>(Dictionary<string, T> items, TimeSpan? ttl = null);
    Task<long> DeleteMultipleAsync(IEnumerable<string> keys);
    Task<List<string>> GetKeysAsync(string pattern = "*");
    Task<CacheStatistics> GetStatisticsAsync();
    Task<bool> ClearAsync();
}

