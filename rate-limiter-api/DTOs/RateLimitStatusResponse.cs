namespace RateLimiterApi.DTOs;

public class RateLimitStatusResponse
{
    public bool IsAllowed { get; set; }
    public int RemainingRequests { get; set; }
    public int Limit { get; set; }
    public DateTime? ResetAt { get; set; }
    public int RetryAfterSeconds { get; set; }
    public string Identifier { get; set; } = string.Empty;
}

