namespace GlobalCacheSystem.Configuration;

public class CacheOptions
{
    public const string SectionName = "Cache";
    
    public string RedisConnectionString { get; set; } = "localhost:6379";
    public string KeyPrefix { get; set; } = "cache";
    public TimeSpan? DefaultTtl { get; set; }
    public bool EnableStatistics { get; set; } = true;
}

