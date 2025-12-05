using RateLimiterApi.Models;
using RateLimiterApi.Services.Algorithms;
using System.Net;

namespace RateLimiterApi.Services;

public class RateLimiterService : IRateLimiterService
{
    private readonly Dictionary<string, RateLimitRule> _rules = new();
    private readonly Dictionary<RateLimitAlgorithmType, IRateLimitAlgorithm> _algorithms;
    private readonly ILogger<RateLimiterService> _logger;
    private readonly object _lock = new();

    public RateLimiterService(
        IEnumerable<IRateLimitAlgorithm> algorithms,
        ILogger<RateLimiterService> logger)
    {
        _logger = logger;
        _algorithms = algorithms.ToDictionary(a => a.AlgorithmType, a => a);
    }

    public Task<RateLimitRule> CreateRuleAsync(RateLimitRule rule)
    {
        lock (_lock)
        {
            rule.Id = Guid.NewGuid().ToString();
            rule.CreatedAt = DateTime.UtcNow;
            _rules[rule.Id] = rule;
            _logger.LogInformation("Created rate limit rule: {Id} for {Identifier}", rule.Id, rule.Identifier);
        }
        return Task.FromResult(rule);
    }

    public Task<RateLimitRule?> GetRuleAsync(string id)
    {
        lock (_lock)
        {
            _rules.TryGetValue(id, out var rule);
            return Task.FromResult(rule);
        }
    }

    public Task<List<RateLimitRule>> GetAllRulesAsync()
    {
        lock (_lock)
        {
            return Task.FromResult(_rules.Values.ToList());
        }
    }

    public Task<RateLimitRule?> UpdateRuleAsync(string id, RateLimitRule updatedRule)
    {
        lock (_lock)
        {
            if (!_rules.TryGetValue(id, out var existingRule))
            {
                return Task.FromResult<RateLimitRule?>(null);
            }

            updatedRule.Id = id;
            updatedRule.CreatedAt = existingRule.CreatedAt;
            updatedRule.UpdatedAt = DateTime.UtcNow;
            _rules[id] = updatedRule;
            _logger.LogInformation("Updated rate limit rule: {Id}", id);
            return Task.FromResult<RateLimitRule?>(updatedRule);
        }
    }

    public Task<bool> DeleteRuleAsync(string id)
    {
        lock (_lock)
        {
            var removed = _rules.Remove(id);
            if (removed)
            {
                _logger.LogInformation("Deleted rate limit rule: {Id}", id);
            }
            return Task.FromResult(removed);
        }
    }

    public async Task<RateLimitResult> CheckLimitAsync(string identifier, string clientKey)
    {
        var rule = FindRuleByIdentifier(identifier);
        if (rule == null)
        {
            // No rule found, allow the request
            return new RateLimitResult
            {
                IsAllowed = true,
                RemainingRequests = int.MaxValue,
                Limit = int.MaxValue,
                ResetAt = null,
                RetryAfterSeconds = 0
            };
        }

        if (!_algorithms.TryGetValue(rule.AlgorithmType, out var algorithm))
        {
            _logger.LogWarning("Algorithm {AlgorithmType} not found for rule {RuleId}", rule.AlgorithmType, rule.Id);
            return new RateLimitResult { IsAllowed = true };
        }

        var rateLimitKey = $"{rule.Identifier}:{clientKey}";
        return await algorithm.CheckLimitAsync(rateLimitKey, rule.Limit, rule.WindowSeconds);
    }

    public async Task<RateLimitResult?> GetStatusAsync(string identifier, string clientKey)
    {
        var rule = FindRuleByIdentifier(identifier);
        if (rule == null)
        {
            return null;
        }

        if (!_algorithms.TryGetValue(rule.AlgorithmType, out var algorithm))
        {
            return null;
        }

        var rateLimitKey = $"{rule.Identifier}:{clientKey}";
        var remaining = await algorithm.GetRemainingAsync(rateLimitKey, rule.Limit, rule.WindowSeconds);

        return new RateLimitResult
        {
            IsAllowed = remaining > 0,
            RemainingRequests = remaining,
            Limit = rule.Limit,
            ResetAt = null, // Would need to calculate based on algorithm
            RetryAfterSeconds = 0
        };
    }

    public string GetClientKey(HttpContext context, string keyTemplate)
    {
        var key = keyTemplate;

        // Replace template variables
        key = key.Replace("{ip}", GetClientIpAddress(context));
        key = key.Replace("{user}", context.User?.Identity?.Name ?? "anonymous");
        
        // Handle API key from header
        if (context.Request.Headers.TryGetValue("X-API-Key", out var apiKey))
        {
            key = key.Replace("{apikey}", apiKey.ToString());
        }

        return key;
    }

    private string GetClientIpAddress(HttpContext context)
    {
        // Check for forwarded IP (when behind proxy/load balancer)
        if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor))
        {
            var ip = forwardedFor.ToString().Split(',')[0].Trim();
            if (IPAddress.TryParse(ip, out _))
            {
                return ip;
            }
        }

        if (context.Request.Headers.TryGetValue("X-Real-IP", out var realIp))
        {
            var ip = realIp.ToString().Trim();
            if (IPAddress.TryParse(ip, out _))
            {
                return ip;
            }
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private RateLimitRule? FindRuleByIdentifier(string identifier)
    {
        lock (_lock)
        {
            // Exact match first
            var exactMatch = _rules.Values.FirstOrDefault(r => r.Identifier == identifier);
            if (exactMatch != null)
            {
                return exactMatch;
            }

            // Pattern matching (simple wildcard support)
            var patternMatch = _rules.Values.FirstOrDefault(r =>
                r.Identifier.Contains("*") && MatchesPattern(identifier, r.Identifier));

            return patternMatch;
        }
    }

    private bool MatchesPattern(string input, string pattern)
    {
        // Simple wildcard matching - convert pattern to regex
        var regexPattern = "^" + pattern.Replace("*", ".*") + "$";
        return System.Text.RegularExpressions.Regex.IsMatch(input, regexPattern);
    }
}

