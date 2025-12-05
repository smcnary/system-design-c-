namespace RateLimiterApi.Models;

public class RateLimitResult
{
    public bool IsAllowed { get; set; }
    public int RemainingRequests { get; set; }
    public int Limit { get; set; }
    public DateTime? ResetAt { get; set; }
    public int RetryAfterSeconds { get; set; }
}

