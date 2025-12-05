using GlobalCacheSystem.Configuration;
using GlobalCacheSystem.DTOs;
using GlobalCacheSystem.Services;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Configure Cache options
builder.Services.Configure<CacheOptions>(
    builder.Configuration.GetSection(CacheOptions.SectionName));

var cacheOptions = builder.Configuration.GetSection(CacheOptions.SectionName).Get<CacheOptions>()
    ?? new CacheOptions();

// Add Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var connectionString = cacheOptions.RedisConnectionString;
    return ConnectionMultiplexer.Connect(connectionString);
});

// Add services
builder.Services.AddSingleton<RedisCacheStore>(sp =>
{
    var redis = sp.GetRequiredService<IConnectionMultiplexer>();
    var logger = sp.GetRequiredService<ILogger<RedisCacheStore>>();
    return new RedisCacheStore(redis, logger, cacheOptions.KeyPrefix);
});

builder.Services.AddSingleton<ICacheService, CacheService>();

var app = builder.Build();

// Cache Operations Endpoints

// GET /api/cache/{key} - Get cache item
app.MapGet("/api/cache/{key}", async (string key, ICacheService cacheService) =>
{
    var value = await cacheService.GetAsync<object>(key);
    
    if (value == null)
    {
        return Results.NotFound(new { error = "Key not found", key });
    }

    return Results.Ok(new CacheItemResponse
    {
        Key = key,
        Value = value,
        ExpiresAt = null, // TTL retrieval would require additional Redis operations
        Exists = true
    });
})
.WithName("GetCacheItem");

// POST /api/cache - Set cache item
app.MapPost("/api/cache", async (SetCacheRequest request, ICacheService cacheService) =>
{
    TimeSpan? ttl = request.TtlSeconds.HasValue 
        ? TimeSpan.FromSeconds(request.TtlSeconds.Value) 
        : null;

    var success = await cacheService.SetAsync(request.Key, request.Value, ttl);

    if (!success)
    {
        return Results.Problem("Failed to set cache item");
    }

    var response = new CacheItemResponse
    {
        Key = request.Key,
        Value = request.Value,
        ExpiresAt = ttl.HasValue ? DateTime.UtcNow.Add(ttl.Value) : null,
        Exists = true
    };

    return Results.Created($"/api/cache/{request.Key}", response);
})
.WithName("SetCacheItem");

// DELETE /api/cache/{key} - Delete cache item
app.MapDelete("/api/cache/{key}", async (string key, ICacheService cacheService) =>
{
    var exists = await cacheService.ExistsAsync(key);
    
    if (!exists)
    {
        return Results.NotFound(new { error = "Key not found", key });
    }

    var deleted = await cacheService.DeleteAsync(key);
    
    if (!deleted)
    {
        return Results.Problem("Failed to delete cache item");
    }

    return Results.NoContent();
})
.WithName("DeleteCacheItem");

// HEAD /api/cache/{key} - Check if key exists
app.MapMethods("/api/cache/{key}", new[] { "HEAD" }, async (string key, ICacheService cacheService, HttpContext context) =>
{
    var exists = await cacheService.ExistsAsync(key);
    
    if (exists)
    {
        context.Response.StatusCode = 200;
    }
    else
    {
        context.Response.StatusCode = 404;
    }
    
    return Task.CompletedTask;
})
.WithName("ExistsCacheItem");

// POST /api/cache/bulk - Bulk operations
app.MapPost("/api/cache/bulk", async (BulkOperationRequest request, ICacheService cacheService) =>
{
    TimeSpan? ttl = request.TtlSeconds.HasValue 
        ? TimeSpan.FromSeconds(request.TtlSeconds.Value) 
        : null;

    switch (request.Operation.ToLower())
    {
        case "get":
            if (request.Keys == null || !request.Keys.Any())
            {
                return Results.BadRequest(new { error = "Keys are required for get operation" });
            }

            var values = await cacheService.GetMultipleAsync<object>(request.Keys);
            var getResults = values.Select(kvp => new CacheItemResponse
            {
                Key = kvp.Key,
                Value = kvp.Value,
                Exists = kvp.Value != null
            }).ToList();

            return Results.Ok(new { operation = "get", results = getResults });

        case "set":
            if (request.Items == null || !request.Items.Any())
            {
                return Results.BadRequest(new { error = "Items are required for set operation" });
            }

            var setSuccess = await cacheService.SetMultipleAsync(request.Items, ttl);
            
            if (!setSuccess)
            {
                return Results.Problem("Failed to set multiple cache items");
            }

            var setResults = request.Items.Select(kvp => new CacheItemResponse
            {
                Key = kvp.Key,
                Value = kvp.Value,
                Exists = true
            }).ToList();

            return Results.Ok(new { operation = "set", results = setResults });

        case "delete":
            if (request.Keys == null || !request.Keys.Any())
            {
                return Results.BadRequest(new { error = "Keys are required for delete operation" });
            }

            var deletedCount = await cacheService.DeleteMultipleAsync(request.Keys);
            
            return Results.Ok(new { operation = "delete", deletedCount });

        default:
            return Results.BadRequest(new { error = "Invalid operation. Use 'get', 'set', or 'delete'" });
    }
})
.WithName("BulkCacheOperations");

// Management API Endpoints

// GET /api/cache/statistics - Get cache statistics
app.MapGet("/api/cache/statistics", async (ICacheService cacheService) =>
{
    var stats = await cacheService.GetStatisticsAsync();
    
    var response = new CacheStatisticsResponse
    {
        TotalKeys = stats.TotalKeys,
        MemoryUsage = stats.MemoryUsage,
        HitRate = stats.HitRate,
        MissRate = stats.MissRate,
        OperationsCount = stats.OperationsCount,
        GetOperations = stats.GetOperations,
        SetOperations = stats.SetOperations,
        DeleteOperations = stats.DeleteOperations,
        CalculatedAt = stats.CalculatedAt
    };

    return Results.Ok(response);
})
.WithName("GetCacheStatistics");

// GET /api/cache/keys - List keys matching pattern
app.MapGet("/api/cache/keys", async (string? pattern, ICacheService cacheService) =>
{
    var searchPattern = pattern ?? "*";
    var keys = await cacheService.GetKeysAsync(searchPattern);
    
    return Results.Ok(new
    {
        pattern = searchPattern,
        count = keys.Count,
        keys = keys
    });
})
.WithName("ListCacheKeys");

// DELETE /api/cache - Clear all cache
app.MapDelete("/api/cache", async (ICacheService cacheService) =>
{
    var cleared = await cacheService.ClearAsync();
    
    if (!cleared)
    {
        return Results.Problem("Failed to clear cache");
    }

    return Results.Ok(new { message = "Cache cleared successfully" });
})
.WithName("ClearCache");

// GET /api/cache/info - Get cache system information
app.MapGet("/api/cache/info", async (ICacheService cacheService, IOptions<CacheOptions> options) =>
{
    var stats = await cacheService.GetStatisticsAsync();
    
    return Results.Ok(new
    {
        system = "Global Cache System",
        version = "1.0",
        keyPrefix = options.Value.KeyPrefix,
        defaultTtl = options.Value.DefaultTtl?.TotalSeconds,
        statisticsEnabled = options.Value.EnableStatistics,
        statistics = new
        {
            totalKeys = stats.TotalKeys,
            operationsCount = stats.OperationsCount
        }
    });
})
.WithName("GetCacheInfo");

// Root endpoint
app.MapGet("/", () => Results.Ok(new 
{ 
    message = "Global Cache System API", 
    version = "1.0",
    endpoints = new[]
    {
        "GET /api/cache/{key} - Get cache item",
        "POST /api/cache - Set cache item",
        "DELETE /api/cache/{key} - Delete cache item",
        "HEAD /api/cache/{key} - Check if key exists",
        "POST /api/cache/bulk - Bulk operations",
        "GET /api/cache/statistics - Get cache statistics",
        "GET /api/cache/keys?pattern=* - List keys",
        "DELETE /api/cache - Clear all cache",
        "GET /api/cache/info - Get system information"
    }
}))
.WithName("Root");

app.Run();

