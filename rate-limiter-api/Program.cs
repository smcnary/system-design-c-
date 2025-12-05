using RateLimiterApi.Configuration;
using RateLimiterApi.DTOs;
using RateLimiterApi.Middleware;
using RateLimiterApi.Models;
using RateLimiterApi.Services;
using RateLimiterApi.Services.Algorithms;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Configure RateLimit options
builder.Services.Configure<RateLimitOptions>(
    builder.Configuration.GetSection(RateLimitOptions.SectionName));

var rateLimitOptions = builder.Configuration.GetSection(RateLimitOptions.SectionName).Get<RateLimitOptions>() 
    ?? new RateLimitOptions();

// Add Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var connectionString = rateLimitOptions.RedisConnectionString;
    return ConnectionMultiplexer.Connect(connectionString);
});

// Add services
builder.Services.AddSingleton<RedisRateLimitStore>(sp =>
{
    var redis = sp.GetRequiredService<IConnectionMultiplexer>();
    var logger = sp.GetRequiredService<ILogger<RedisRateLimitStore>>();
    return new RedisRateLimitStore(redis, logger, rateLimitOptions.KeyPrefix);
});

// Register algorithms
builder.Services.AddSingleton<IRateLimitAlgorithm, FixedWindowAlgorithm>();
builder.Services.AddSingleton<IRateLimitAlgorithm, SlidingWindowAlgorithm>();
builder.Services.AddSingleton<IRateLimitAlgorithm, TokenBucketAlgorithm>();

// Register rate limiter service
builder.Services.AddSingleton<IRateLimiterService, RateLimiterService>();

var app = builder.Build();

// Add middleware
app.UseMiddleware<RateLimitMiddleware>();

// API endpoints

// POST /api/rules - Create a new rate limit rule
app.MapPost("/api/rules", async (CreateRateLimitRequest request, IRateLimiterService service) =>
{
    var rule = new RateLimitRule
    {
        Identifier = request.Identifier,
        AlgorithmType = request.AlgorithmType,
        Limit = request.Limit,
        WindowSeconds = request.WindowSeconds,
        KeyTemplate = request.KeyTemplate
    };

    var createdRule = await service.CreateRuleAsync(rule);
    return Results.Created($"/api/rules/{createdRule.Id}", MapToResponse(createdRule));
})
.WithName("CreateRateLimitRule");

// GET /api/rules - List all rate limit rules
app.MapGet("/api/rules", async (IRateLimiterService service) =>
{
    var rules = await service.GetAllRulesAsync();
    var responses = rules.Select(MapToResponse);
    return Results.Ok(responses);
})
.WithName("GetAllRateLimitRules");

// GET /api/rules/{id} - Get specific rule
app.MapGet("/api/rules/{id}", async (string id, IRateLimiterService service) =>
{
    var rule = await service.GetRuleAsync(id);
    if (rule == null)
    {
        return Results.NotFound(new { error = "Rule not found" });
    }
    return Results.Ok(MapToResponse(rule));
})
.WithName("GetRateLimitRule");

// PUT /api/rules/{id} - Update a rule
app.MapPut("/api/rules/{id}", async (string id, UpdateRateLimitRequest request, IRateLimiterService service) =>
{
    var existingRule = await service.GetRuleAsync(id);
    if (existingRule == null)
    {
        return Results.NotFound(new { error = "Rule not found" });
    }

    var updatedRule = new RateLimitRule
    {
        Identifier = existingRule.Identifier,
        AlgorithmType = request.AlgorithmType,
        Limit = request.Limit,
        WindowSeconds = request.WindowSeconds,
        KeyTemplate = request.KeyTemplate
    };

    var result = await service.UpdateRuleAsync(id, updatedRule);
    if (result == null)
    {
        return Results.NotFound(new { error = "Rule not found" });
    }

    return Results.Ok(MapToResponse(result));
})
.WithName("UpdateRateLimitRule");

// DELETE /api/rules/{id} - Delete a rule
app.MapDelete("/api/rules/{id}", async (string id, IRateLimiterService service) =>
{
    var deleted = await service.DeleteRuleAsync(id);
    if (!deleted)
    {
        return Results.NotFound(new { error = "Rule not found" });
    }
    return Results.NoContent();
})
.WithName("DeleteRateLimitRule");

// GET /api/status/{identifier} - Get current rate limit status
app.MapGet("/api/status/{identifier}", async (string identifier, HttpContext context, IRateLimiterService service) =>
{
    var clientKey = service.GetClientKey(context, "{ip}");
    var status = await service.GetStatusAsync(identifier, clientKey);
    
    if (status == null)
    {
        return Results.NotFound(new { error = "No rate limit rule found for identifier" });
    }

    var response = new RateLimitStatusResponse
    {
        IsAllowed = status.IsAllowed,
        RemainingRequests = status.RemainingRequests,
        Limit = status.Limit,
        ResetAt = status.ResetAt,
        RetryAfterSeconds = status.RetryAfterSeconds,
        Identifier = identifier
    };

    return Results.Ok(response);
})
.WithName("GetRateLimitStatus");

// Example protected endpoints to test rate limiting
app.MapGet("/", () => Results.Ok(new { message = "Rate Limiter API", version = "1.0" }))
.WithName("Root");

app.MapGet("/api/test", () => Results.Ok(new { message = "This endpoint can be rate limited" }))
.WithName("TestEndpoint");

app.Run();

// Helper method to map RateLimitRule to response DTO
static RateLimitRuleResponse MapToResponse(RateLimitRule rule)
{
    return new RateLimitRuleResponse
    {
        Id = rule.Id,
        Identifier = rule.Identifier,
        AlgorithmType = rule.AlgorithmType,
        Limit = rule.Limit,
        WindowSeconds = rule.WindowSeconds,
        KeyTemplate = rule.KeyTemplate,
        CreatedAt = rule.CreatedAt,
        UpdatedAt = rule.UpdatedAt
    };
}

