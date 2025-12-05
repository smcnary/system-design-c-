namespace RateLimiterApi.Configuration;

public class RateLimitOptions
{
    public const string SectionName = "RateLimit";
    
    public string RedisConnectionString { get; set; } = "localhost:6379";
    public string KeyPrefix { get; set; } = "ratelimit";
    public bool EnableRateLimitHeaders { get; set; } = true;
    public string DefaultAlgorithm { get; set; } = "SlidingWindow";
}

