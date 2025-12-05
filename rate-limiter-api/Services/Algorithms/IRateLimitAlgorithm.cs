using RateLimiterApi.Models;

namespace RateLimiterApi.Services.Algorithms;

public interface IRateLimitAlgorithm
{
    RateLimitAlgorithmType AlgorithmType { get; }
    Task<RateLimitResult> CheckLimitAsync(string key, int limit, int windowSeconds);
    Task<int> GetRemainingAsync(string key, int limit, int windowSeconds);
}

