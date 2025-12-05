using RateLimiterApi.Models;

namespace RateLimiterApi.Services;

public interface IRateLimiterService
{
    Task<RateLimitRule> CreateRuleAsync(RateLimitRule rule);
    Task<RateLimitRule?> GetRuleAsync(string id);
    Task<List<RateLimitRule>> GetAllRulesAsync();
    Task<RateLimitRule?> UpdateRuleAsync(string id, RateLimitRule rule);
    Task<bool> DeleteRuleAsync(string id);
    Task<RateLimitResult> CheckLimitAsync(string identifier, string clientKey);
    Task<RateLimitResult?> GetStatusAsync(string identifier, string clientKey);
    string GetClientKey(HttpContext context, string keyTemplate);
}

