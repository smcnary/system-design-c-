# Global Cache System

A production-ready global cache system built with .NET 8 Minimal API and Redis. This service provides distributed caching capabilities with TTL support, batch operations, and comprehensive monitoring.

## Architecture Overview

The global cache system provides a distributed caching layer using Redis:

```
┌─────────────┐
│   Client    │
└──────┬──────┘
       │
       │ HTTP Requests
       ▼
┌─────────────────────────────────────┐
│      .NET 8 Minimal API             │
│  ┌───────────────────────────────┐  │
│  │   Cache Operation Endpoints   │  │
│  │  • GET /api/cache/{key}       │  │
│  │  • POST /api/cache            │  │
│  │  • DELETE /api/cache/{key}    │  │
│  └───────────┬───────────────────┘  │
│              │                       │
│  ┌───────────▼───────────────────┐  │
│  │   CacheService                │  │
│  │   • Serialization             │  │
│  │   • Statistics tracking       │  │
│  └───────────┬───────────────────┘  │
│              │                       │
│  ┌───────────▼───────────────────┐  │
│  │   RedisCacheStore             │  │
│  │   • Redis operations          │  │
│  │   • Key management            │  │
│  └───────────┬───────────────────┘  │
└──────────────┼──────────────────────┘
               │
               │ Redis Protocol
               ▼
┌─────────────────────────────────────┐
│         Redis Database              │
│  • Distributed key-value store      │
│  • TTL support                      │
│  • High performance                 │
└─────────────────────────────────────┘
```

## Features

- ✅ **Distributed Caching**: Works across multiple API instances using Redis
- ✅ **TTL Support**: Automatic expiration of cache items
- ✅ **Batch Operations**: Efficient bulk get/set/delete operations
- ✅ **Key Pattern Matching**: List keys using wildcards
- ✅ **Statistics**: Real-time cache metrics and monitoring
- ✅ **JSON Serialization**: Flexible storage for various data types
- ✅ **Type-Safe Operations**: Generic methods for type-safe caching

## API Endpoints

### Cache Operations

#### Get Cache Item

**GET** `/api/cache/{key}`

Retrieve a cached item by key.

**Response (200 OK):**
```json
{
  "key": "user:123",
  "value": {
    "id": 123,
    "name": "John Doe",
    "email": "john@example.com"
  },
  "expiresAt": null,
  "exists": true
}
```

**Response (404 Not Found):**
```json
{
  "error": "Key not found",
  "key": "user:123"
}
```

**Example:**
```bash
curl http://localhost:5000/api/cache/user:123
```

#### Set Cache Item

**POST** `/api/cache`

Store a value in the cache with optional TTL.

**Request:**
```json
{
  "key": "user:123",
  "value": {
    "id": 123,
    "name": "John Doe",
    "email": "john@example.com"
  },
  "ttlSeconds": 3600
}
```

**Response (201 Created):**
```json
{
  "key": "user:123",
  "value": {
    "id": 123,
    "name": "John Doe",
    "email": "john@example.com"
  },
  "expiresAt": "2024-01-15T11:30:00Z",
  "exists": true
}
```

**Example:**
```bash
curl -X POST http://localhost:5000/api/cache \
  -H "Content-Type: application/json" \
  -d '{
    "key": "user:123",
    "value": {"id": 123, "name": "John Doe"},
    "ttlSeconds": 3600
  }'
```

#### Delete Cache Item

**DELETE** `/api/cache/{key}`

Remove a cached item.

**Response (204 No Content)**

**Response (404 Not Found):**
```json
{
  "error": "Key not found",
  "key": "user:123"
}
```

**Example:**
```bash
curl -X DELETE http://localhost:5000/api/cache/user:123
```

#### Check if Key Exists

**HEAD** `/api/cache/{key}`

Check if a cache key exists without retrieving the value.

**Response:**
- `200 OK` - Key exists
- `404 Not Found` - Key does not exist

**Example:**
```bash
curl -I http://localhost:5000/api/cache/user:123
```

#### Bulk Operations

**POST** `/api/cache/bulk`

Perform multiple cache operations in a single request.

**Get Multiple Items:**
```json
{
  "operation": "get",
  "keys": ["user:123", "user:456", "user:789"]
}
```

**Response:**
```json
{
  "operation": "get",
  "results": [
    {
      "key": "user:123",
      "value": {"id": 123, "name": "John"},
      "exists": true
    },
    {
      "key": "user:456",
      "value": null,
      "exists": false
    }
  ]
}
```

**Set Multiple Items:**
```json
{
  "operation": "set",
  "items": {
    "user:123": {"id": 123, "name": "John"},
    "user:456": {"id": 456, "name": "Jane"}
  },
  "ttlSeconds": 3600
}
```

**Delete Multiple Items:**
```json
{
  "operation": "delete",
  "keys": ["user:123", "user:456"]
}
```

**Response:**
```json
{
  "operation": "delete",
  "deletedCount": 2
}
```

### Management API

#### Get Cache Statistics

**GET** `/api/cache/statistics`

Get real-time cache statistics and metrics.

**Response (200 OK):**
```json
{
  "totalKeys": 1250,
  "memoryUsage": 0,
  "hitRate": 85.5,
  "missRate": 14.5,
  "operationsCount": 10000,
  "getOperations": 8000,
  "setOperations": 1500,
  "deleteOperations": 500,
  "calculatedAt": "2024-01-15T10:30:00Z"
}
```

**Example:**
```bash
curl http://localhost:5000/api/cache/statistics
```

#### List Cache Keys

**GET** `/api/cache/keys?pattern={pattern}`

List all keys matching a pattern. Supports wildcards (`*`, `?`).

**Query Parameters:**
- `pattern` (optional): Pattern to match. Default: `*`

**Response (200 OK):**
```json
{
  "pattern": "user:*",
  "count": 125,
  "keys": [
    "user:123",
    "user:456",
    "user:789"
  ]
}
```

**Examples:**
```bash
# List all keys
curl http://localhost:5000/api/cache/keys

# List keys matching pattern
curl http://localhost:5000/api/cache/keys?pattern=user:*
```

#### Clear All Cache

**DELETE** `/api/cache`

Remove all cached items. **Use with caution!**

**Response (200 OK):**
```json
{
  "message": "Cache cleared successfully"
}
```

**Example:**
```bash
curl -X DELETE http://localhost:5000/api/cache
```

#### Get Cache System Information

**GET** `/api/cache/info`

Get cache system information and configuration.

**Response (200 OK):**
```json
{
  "system": "Global Cache System",
  "version": "1.0",
  "keyPrefix": "cache",
  "defaultTtl": null,
  "statisticsEnabled": true,
  "statistics": {
    "totalKeys": 1250,
    "operationsCount": 10000
  }
}
```

**Example:**
```bash
curl http://localhost:5000/api/cache/info
```

## Configuration

### appsettings.json

```json
{
  "Cache": {
    "RedisConnectionString": "localhost:6379",
    "KeyPrefix": "cache",
    "DefaultTtl": null,
    "EnableStatistics": true
  }
}
```

### Configuration Options

- **RedisConnectionString**: Redis server connection string
  - Format: `host:port` or `host:port,password=xxx`
  - Example: `localhost:6379` or `redis.example.com:6379,password=mypassword`
- **KeyPrefix**: Prefix for all cache keys (default: `"cache"`)
- **DefaultTtl**: Default time-to-live for cache items (null = no expiration)
- **EnableStatistics**: Enable statistics tracking (default: `true`)

## Setup and Installation

### Prerequisites

- .NET 8 SDK or later
- Redis 6.0 or later

### Step 1: Install .NET 8 SDK

Download and install from [Microsoft's website](https://dotnet.microsoft.com/download/dotnet/8.0).

### Step 2: Set Up Redis

**Option A: Local Redis Installation**

Install Redis on your machine:
- **macOS**: `brew install redis` then `brew services start redis`
- **Linux**: `sudo apt-get install redis-server`
- **Windows**: Download from [Redis website](https://redis.io/download)

**Option B: Using Docker**

```bash
docker run --name global-cache-redis \
  -p 6379:6379 \
  -d redis:7-alpine
```

**Option C: Redis Cloud**

Use a managed Redis service like Redis Cloud, AWS ElastiCache, or Azure Cache for Redis.

### Step 3: Configure Redis Connection

Update `appsettings.json` with your Redis connection string:

```json
{
  "Cache": {
    "RedisConnectionString": "localhost:6379"
  }
}
```

For password-protected Redis:
```json
{
  "Cache": {
    "RedisConnectionString": "localhost:6379,password=yourpassword"
  }
}
```

### Step 4: Restore Dependencies

```bash
cd global-cache-system
dotnet restore
```

### Step 5: Run the Application

```bash
dotnet run
```

The application will start on:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:5001` (if configured)

## Usage Examples

### Basic Caching

```bash
# Set a value
curl -X POST http://localhost:5000/api/cache \
  -H "Content-Type: application/json" \
  -d '{
    "key": "greeting",
    "value": "Hello, World!",
    "ttlSeconds": 300
  }'

# Get the value
curl http://localhost:5000/api/cache/greeting

# Delete the value
curl -X DELETE http://localhost:5000/api/cache/greeting
```

### Caching Complex Objects

```bash
# Store a user object
curl -X POST http://localhost:5000/api/cache \
  -H "Content-Type: application/json" \
  -d '{
    "key": "user:123",
    "value": {
      "id": 123,
      "name": "John Doe",
      "email": "john@example.com",
      "roles": ["admin", "user"]
    },
    "ttlSeconds": 3600
  }'

# Retrieve the user object
curl http://localhost:5000/api/cache/user:123
```

### Batch Operations

```bash
# Get multiple items at once
curl -X POST http://localhost:5000/api/cache/bulk \
  -H "Content-Type: application/json" \
  -d '{
    "operation": "get",
    "keys": ["user:123", "user:456", "user:789"]
  }'

# Set multiple items at once
curl -X POST http://localhost:5000/api/cache/bulk \
  -H "Content-Type: application/json" \
  -d '{
    "operation": "set",
    "items": {
      "user:123": {"id": 123, "name": "John"},
      "user:456": {"id": 456, "name": "Jane"}
    },
    "ttlSeconds": 1800
  }'
```

## Redis Key Structure

The service uses the following key pattern:

```
{cachePrefix}:{userKey}
```

**Example:**
- Prefix: `cache`
- User Key: `user:123`
- Full Redis Key: `cache:user:123`

This allows:
- Namespacing across different applications
- Easy key management
- Pattern-based operations

## TTL (Time To Live)

Cache items can have an expiration time set using TTL:

- **No TTL**: Item persists until manually deleted
- **TTL in seconds**: Item expires after specified seconds
- **Automatic cleanup**: Redis automatically removes expired items

### Setting TTL

```json
{
  "key": "session:abc123",
  "value": "session data",
  "ttlSeconds": 3600  // Expires in 1 hour
}
```

### Best Practices

- Use TTL for temporary data (sessions, tokens)
- Avoid TTL for permanent reference data
- Set appropriate TTL based on data freshness requirements

## Statistics and Monitoring

The cache system tracks various metrics:

- **Total Keys**: Number of keys in cache
- **Hit Rate**: Percentage of successful cache retrievals
- **Miss Rate**: Percentage of cache misses
- **Operations Count**: Total cache operations performed
- **Operation Breakdown**: Counts of get/set/delete operations

### Monitoring Endpoints

```bash
# Get current statistics
curl http://localhost:5000/api/cache/statistics

# Get system information
curl http://localhost:5000/api/cache/info
```

## Performance Considerations

### Redis Performance

- **Connection Pooling**: Automatically handled by StackExchange.Redis
- **Pipelining**: Batch operations use Redis pipelining for efficiency
- **Serialization**: JSON serialization is optimized for common types

### Best Practices

1. **Use Batch Operations**: Retrieve multiple items at once when possible
2. **Set Appropriate TTL**: Balance freshness with cache hit rate
3. **Key Naming**: Use consistent, hierarchical key naming (e.g., `user:123:profile`)
4. **Monitor Statistics**: Regularly check hit rates and adjust caching strategy
5. **Avoid Large Values**: Keep cached values reasonably sized

### Scalability

- **Horizontal Scaling**: Add more API instances - they share the same Redis cache
- **Redis Cluster**: Use Redis Cluster for high availability
- **Read Replicas**: Use Redis replicas for read-heavy workloads

## Project Structure

```
global-cache-system/
├── Program.cs                          # Minimal API endpoints and configuration
├── GlobalCacheSystem.csproj           # Project file with dependencies
├── Models/
│   ├── CacheItem.cs                   # Cache item model
│   └── CacheStatistics.cs             # Cache statistics model
├── Services/
│   ├── ICacheService.cs               # Cache service interface
│   ├── CacheService.cs                # Main cache service
│   └── RedisCacheStore.cs             # Redis storage implementation
├── DTOs/
│   ├── SetCacheRequest.cs             # Set cache request
│   ├── CacheItemResponse.cs           # Cache item response
│   ├── CacheStatisticsResponse.cs     # Statistics response
│   └── BulkOperationRequest.cs        # Bulk operations request
├── Configuration/
│   └── CacheOptions.cs                # Configuration options
├── appsettings.json                   # Production configuration
├── appsettings.Development.json       # Development configuration
└── README.md                          # This file
```

## Technical Decisions

### Why Redis?

- **Distributed**: Works across multiple API instances
- **Fast**: In-memory storage with sub-millisecond latency
- **TTL Support**: Native expiration handling
- **Rich Data Types**: Supports various data structures
- **Scalable**: Handles high throughput

### Why JSON Serialization?

- **Flexibility**: Store any serializable object
- **Human-Readable**: Easy debugging and inspection
- **Language-Agnostic**: Can be consumed by any system
- **Type Safety**: Generic methods ensure type safety

### Why Minimal API?

- **Lightweight**: Less boilerplate than MVC
- **Performance**: Minimal overhead
- **Modern**: Built for .NET 8 with async/await
- **Simple**: Perfect for service APIs

## Security Considerations

### Current Implementation

- ✅ Input validation on requests
- ✅ Key sanitization
- ✅ Error handling without exposing internals

### Recommended Enhancements

- **Authentication**: Require authentication for cache operations
- **Authorization**: Role-based access control
- **Key Namespacing**: Isolate keys by tenant/user
- **Rate Limiting**: Prevent abuse
- **HTTPS**: Always use HTTPS in production
- **Redis Security**: Use password-protected Redis in production

## Troubleshooting

### Redis Connection Issues

**Error**: "Unable to connect to Redis"

**Solutions**:
1. Verify Redis is running: `redis-cli ping` (should return "PONG")
2. Check connection string in `appsettings.json`
3. Verify firewall settings
4. Check Redis logs

### Cache Operations Failing

**Check**:
1. Verify Redis connection is working
2. Check Redis memory limits
3. Verify key names are valid
4. Check Redis logs for errors

### High Memory Usage

**Solutions**:
1. Set TTL on cache items
2. Monitor cache statistics
3. Implement cache eviction policies
4. Use Redis maxmemory policy

## Testing

### Manual Testing

```bash
# 1. Set a cache item
curl -X POST http://localhost:5000/api/cache \
  -H "Content-Type: application/json" \
  -d '{"key": "test", "value": "Hello", "ttlSeconds": 60}'

# 2. Get the item
curl http://localhost:5000/api/cache/test

# 3. Check statistics
curl http://localhost:5000/api/cache/statistics

# 4. List keys
curl http://localhost:5000/api/cache/keys

# 5. Delete the item
curl -X DELETE http://localhost:5000/api/cache/test
```

### Load Testing

Use tools like Apache Bench or k6:

```bash
# Test cache performance
ab -n 1000 -c 10 http://localhost:5000/api/cache/test
```

## Use Cases

### Session Storage

Cache user session data with TTL matching session timeout:

```json
{
  "key": "session:abc123",
  "value": {"userId": 123, "permissions": ["read", "write"]},
  "ttlSeconds": 3600
}
```

### API Response Caching

Cache expensive API responses:

```json
{
  "key": "api:users:list:page:1",
  "value": {"users": [...], "total": 100},
  "ttlSeconds": 300
}
```

### Database Query Results

Cache frequently accessed database queries:

```json
{
  "key": "db:product:123",
  "value": {"id": 123, "name": "Product", "price": 29.99},
  "ttlSeconds": 600
}
```

### Rate Limiting State

Store rate limiting counters (works with rate-limiter-api):

```json
{
  "key": "ratelimit:ip:192.168.1.1",
  "value": {"count": 5, "windowStart": "2024-01-15T10:00:00Z"},
  "ttlSeconds": 60
}
```

## Integration with Other Services

This cache system can be integrated with:

- **URL Shortener**: Cache frequently accessed short URLs
- **Rate Limiter**: Store rate limit counters and state
- **Any API**: Cache responses, reduce database load

## License

[Specify your license here]

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

---

*Built with .NET 8, Redis, and minimal API architecture*

