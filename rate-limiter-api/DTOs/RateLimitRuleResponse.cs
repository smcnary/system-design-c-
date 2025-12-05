using RateLimiterApi.Models;

namespace RateLimiterApi.DTOs;

public class RateLimitRuleResponse
{
    public string Id { get; set; } = string.Empty;
    public string Identifier { get; set; } = string.Empty;
    public RateLimitAlgorithmType AlgorithmType { get; set; }
    public int Limit { get; set; }
    public int WindowSeconds { get; set; }
    public string KeyTemplate { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

