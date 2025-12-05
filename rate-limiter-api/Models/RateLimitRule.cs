namespace RateLimiterApi.Models;

public class RateLimitRule
{
    public string Id { get; set; } = string.Empty;
    public string Identifier { get; set; } = string.Empty; // Route/endpoint pattern
    public RateLimitAlgorithmType AlgorithmType { get; set; }
    public int Limit { get; set; } // Requests per window
    public int WindowSeconds { get; set; } // Time window in seconds
    public string KeyTemplate { get; set; } = "{ip}"; // Template for client identification
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum RateLimitAlgorithmType
{
    FixedWindow,
    SlidingWindow,
    TokenBucket
}

