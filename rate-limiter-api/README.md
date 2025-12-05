# Rate Limiter API

A production-ready rate limiting API service built with .NET 8 Minimal API and Redis. This service provides flexible, distributed rate limiting with support for multiple algorithms and dynamic rule management.

## Architecture Overview

The rate limiter API follows a modular, extensible architecture:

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
│  │  RateLimitMiddleware          │  │
│  │  • Extracts client identifier │  │
│  │  • Checks rate limits         │  │
│  │  • Returns 429 if exceeded    │  │
│  └───────────┬───────────────────┘  │
│              │                       │
│  ┌───────────▼───────────────────┐  │
│  │   RateLimiterService          │  │
│  │   • Rule management           │  │
│  │   • Algorithm selection       │  │
│  └───────────┬───────────────────┘  │
│              │                       │
│  ┌───────────▼───────────────────┐  │
│  │   Algorithm (selected)        │  │
│  │   • Fixed Window              │  │
│  │   • Sliding Window            │  │
│  │   • Token Bucket              │  │
│  └───────────┬───────────────────┘  │
└──────────────┼──────────────────────┘
               │
               │ Redis Operations
               ▼
┌─────────────────────────────────────┐
│         Redis Database              │
│  • Distributed counters             │
│  • Sorted sets (sliding window)     │
│  • Token bucket state               │
└─────────────────────────────────────┘
```

## Rate Limiting Algorithms

### 1. Fixed Window

**How it works:**
- Divides time into fixed windows (e.g., every 60 seconds)
- Counts requests within each window
- Resets counter at window boundary

**Pros:**
- Simple implementation
- Low memory usage
- Fast performance

**Cons:**
- Allows bursts at window boundaries
- Less accurate for smooth rate limiting

**Example:**
- Limit: 100 requests per minute
- Window: 60 seconds
- At 00:00-00:59: Count requests
- At 01:00: Counter resets to 0

### 2. Sliding Window

**How it works:**
- Tracks individual requests with timestamps
- Counts requests within a sliding time window
- Removes old requests outside the window

**Pros:**
- More accurate rate limiting
- Smooth distribution of requests
- No burst issues

**Cons:**
- Higher memory usage
- More complex implementation
- Requires sorted sets in Redis

**Example:**
- Limit: 100 requests per minute
- Window: 60 seconds (sliding)
- At any point, counts requests in the last 60 seconds

### 3. Token Bucket

**How it works:**
- Maintains a bucket of tokens
- Tokens are consumed for each request
- Tokens refill at a constant rate over time
- Allows bursts up to bucket capacity

**Pros:**
- Natural burst handling
- Smooth rate limiting
- Good for APIs with variable load

**Cons:**
- More complex implementation
- Requires tracking refill state

**Example:**
- Capacity: 100 tokens
- Refill rate: 10 tokens/second
- Can handle bursts of up to 100 requests
- After burst, refills at 10 tokens/second

## API Endpoints

### Rule Management

#### Create Rate Limit Rule

**POST** `/api/rules`

Create a new rate limit rule.

**Request:**
```json
{
  "identifier": "GET:/api/test",
  "algorithmType": "SlidingWindow",
  "limit": 100,
  "windowSeconds": 60,
  "keyTemplate": "{ip}"
}
```

**Response (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "identifier": "GET:/api/test",
  "algorithmType": "SlidingWindow",
  "limit": 100,
  "windowSeconds": 60,
  "keyTemplate": "{ip}",
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": null
}
```

#### List All Rules

**GET** `/api/rules`

Get all rate limit rules.

**Response (200 OK):**
```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "identifier": "GET:/api/test",
    "algorithmType": "SlidingWindow",
    "limit": 100,
    "windowSeconds": 60,
    "keyTemplate": "{ip}",
    "createdAt": "2024-01-15T10:30:00Z",
    "updatedAt": null
  }
]
```

#### Get Specific Rule

**GET** `/api/rules/{id}`

Get a specific rate limit rule by ID.

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "identifier": "GET:/api/test",
  "algorithmType": "SlidingWindow",
  "limit": 100,
  "windowSeconds": 60,
  "keyTemplate": "{ip}",
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": null
}
```

#### Update Rule

**PUT** `/api/rules/{id}`

Update an existing rate limit rule.

**Request:**
```json
{
  "algorithmType": "FixedWindow",
  "limit": 200,
  "windowSeconds": 120,
  "keyTemplate": "{ip}"
}
```

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "identifier": "GET:/api/test",
  "algorithmType": "FixedWindow",
  "limit": 200,
  "windowSeconds": 120,
  "keyTemplate": "{ip}",
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": "2024-01-15T11:00:00Z"
}
```

#### Delete Rule

**DELETE** `/api/rules/{id}`

Delete a rate limit rule.

**Response (204 No Content)**

### Status Endpoints

#### Get Rate Limit Status

**GET** `/api/status/{identifier}`

Get the current rate limit status for a specific identifier.

**Response (200 OK):**
```json
{
  "isAllowed": true,
  "remainingRequests": 95,
  "limit": 100,
  "resetAt": "2024-01-15T10:31:00Z",
  "retryAfterSeconds": 0,
  "identifier": "GET:/api/test"
}
```

### Example Usage

#### Setting Up a Rate Limit

```bash
# Create a rule limiting GET /api/test to 10 requests per minute
curl -X POST http://localhost:5000/api/rules \
  -H "Content-Type: application/json" \
  -d '{
    "identifier": "GET:/api/test",
    "algorithmType": "SlidingWindow",
    "limit": 10,
    "windowSeconds": 60,
    "keyTemplate": "{ip}"
  }'
```

#### Testing Rate Limiting

```bash
# Make requests to the protected endpoint
for i in {1..15}; do
  curl http://localhost:5000/api/test
  echo "Request $i"
done

# After 10 requests, you'll receive:
# {
#   "error": "Rate limit exceeded",
#   "limit": 10,
#   "remaining": 0,
#   "retryAfter": 45,
#   "resetAt": "2024-01-15T10:31:00Z"
# }
```

## Rate Limit Headers

When rate limiting is enabled, the API includes the following headers in responses:

- **X-RateLimit-Limit**: Maximum number of requests allowed
- **X-RateLimit-Remaining**: Number of requests remaining in current window
- **X-RateLimit-Reset**: Unix timestamp when the limit resets
- **Retry-After**: Number of seconds to wait before retrying (only on 429 responses)

### Example Response Headers

```
HTTP/1.1 200 OK
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 95
X-RateLimit-Reset: 1705317060
```

```
HTTP/1.1 429 Too Many Requests
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 0
X-RateLimit-Reset: 1705317060
Retry-After: 45
```

## Configuration

### appsettings.json

```json
{
  "RateLimit": {
    "RedisConnectionString": "localhost:6379",
    "KeyPrefix": "ratelimit",
    "EnableRateLimitHeaders": true,
    "DefaultAlgorithm": "SlidingWindow"
  }
}
```

### Configuration Options

- **RedisConnectionString**: Redis server connection string
- **KeyPrefix**: Prefix for all Redis keys (default: "ratelimit")
- **EnableRateLimitHeaders**: Enable X-RateLimit-* headers (default: true)
- **DefaultAlgorithm**: Default algorithm if not specified (default: "SlidingWindow")

### Client Identification

The `keyTemplate` in rate limit rules supports the following variables:

- `{ip}`: Client IP address (with proxy support via X-Forwarded-For, X-Real-IP)
- `{user}`: Authenticated user name (if authentication is enabled)
- `{apikey}`: API key from X-API-Key header

**Examples:**
- `{ip}`: Rate limit per IP address
- `{user}`: Rate limit per authenticated user
- `{ip}:{user}`: Combined IP and user

## Setup and Installation

### Prerequisites

- .NET 8 SDK or later
- Redis 6.0 or later

### Step 1: Install .NET 8 SDK

Download and install from [Microsoft's website](https://dotnet.microsoft.com/download/dotnet/8.0).

### Step 2: Set Up Redis

**Option A: Local Redis Installation**

Install Redis on your machine:
- **macOS**: `brew install redis`
- **Linux**: `sudo apt-get install redis-server`
- **Windows**: Download from [Redis website](https://redis.io/download)

**Option B: Using Docker**

```bash
docker run --name rate-limiter-redis \
  -p 6379:6379 \
  -d redis:7-alpine
```

**Option C: Redis Cloud**

Use a managed Redis service like Redis Cloud, AWS ElastiCache, or Azure Cache for Redis.

### Step 3: Configure Redis Connection

Update `appsettings.json` with your Redis connection string:

```json
{
  "RateLimit": {
    "RedisConnectionString": "localhost:6379"
  }
}
```

For password-protected Redis:
```
"RedisConnectionString": "localhost:6379,password=yourpassword"
```

For Redis Cluster:
```
"RedisConnectionString": "server1:6379,server2:6379,server3:6379"
```

### Step 4: Restore Dependencies

```bash
cd rate-limiter-api
dotnet restore
```

### Step 5: Run the Application

```bash
dotnet run
```

The application will start on:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:5001` (if configured)

## Redis Key Structure

The service uses the following Redis key patterns:

### Fixed Window
- Pattern: `ratelimit:{identifier}:{clientKey}`
- Type: String (counter)
- TTL: Window duration

### Sliding Window
- Pattern: `ratelimit:{identifier}:{clientKey}:sorted`
- Type: Sorted Set (timestamp → request ID)
- TTL: Window duration

### Token Bucket
- Pattern: `ratelimit:{identifier}:{clientKey}:tokenbucket`
- Type: String (JSON bucket state)
- TTL: 2 × window duration

## How Rate Limiting Works

### Request Flow

1. **Request arrives** at the API
2. **Middleware intercepts** the request
3. **Client identifier extracted** (IP, API key, etc.)
4. **Route identifier determined** (method + path)
5. **Rate limit rule found** (by route identifier)
6. **Algorithm checks limit** (using Redis)
7. **Response:**
   - If allowed: Process request, add headers
   - If exceeded: Return 429, add Retry-After header

### Rule Matching

Rules are matched by identifier:
- **Exact match**: `GET:/api/test` matches exactly
- **Pattern match**: `GET:/api/*` matches any path under `/api/`

### Distributed Rate Limiting

Since Redis is shared across instances:
- Multiple API servers share the same rate limit counters
- Consistent rate limiting across all instances
- Horizontal scaling supported

## Project Structure

```
rate-limiter-api/
├── Program.cs                          # Minimal API endpoints and configuration
├── RateLimiterApi.csproj              # Project file with dependencies
├── Models/
│   ├── RateLimitRule.cs               # Rate limit rule model
│   └── RateLimitResult.cs             # Rate limit check result
├── Services/
│   ├── IRateLimiterService.cs         # Service interface
│   ├── RateLimiterService.cs          # Main service implementation
│   ├── RedisRateLimitStore.cs         # Redis storage operations
│   └── Algorithms/
│       ├── IRateLimitAlgorithm.cs     # Algorithm interface
│       ├── FixedWindowAlgorithm.cs    # Fixed window implementation
│       ├── SlidingWindowAlgorithm.cs  # Sliding window implementation
│       └── TokenBucketAlgorithm.cs    # Token bucket implementation
├── Middleware/
│   └── RateLimitMiddleware.cs         # HTTP middleware for rate limiting
├── DTOs/
│   ├── CreateRateLimitRequest.cs      # Create rule request
│   ├── UpdateRateLimitRequest.cs      # Update rule request
│   ├── RateLimitRuleResponse.cs       # Rule response
│   └── RateLimitStatusResponse.cs     # Status response
├── Configuration/
│   └── RateLimitOptions.cs            # Configuration options
├── appsettings.json                   # Production configuration
├── appsettings.Development.json       # Development configuration
└── README.md                          # This file
```

## Technical Decisions

### Why Redis?

- **Distributed**: Works across multiple API instances
- **Fast**: In-memory storage with sub-millisecond latency
- **Atomic Operations**: Lua scripts ensure consistency
- **TTL Support**: Automatic expiration of keys
- **Scalable**: Handles high throughput

### Why Multiple Algorithms?

Different use cases require different approaches:
- **Fixed Window**: Simple APIs, low traffic
- **Sliding Window**: APIs requiring smooth rate limiting
- **Token Bucket**: APIs that need burst handling

### Why Configuration API?

- **Dynamic Management**: Change limits without code deployment
- **Operational Flexibility**: Adjust limits based on traffic patterns
- **A/B Testing**: Easy to test different rate limit strategies

## Performance Considerations

### Redis Performance

- Use connection pooling (automatically handled by StackExchange.Redis)
- Consider Redis Cluster for high availability
- Monitor Redis memory usage
- Use Redis persistence (RDB/AOF) for durability

### Algorithm Performance

- **Fixed Window**: Fastest, single Redis operation
- **Sliding Window**: Moderate, sorted set operations
- **Token Bucket**: Moderate, JSON serialization/deserialization

### Scalability

- Horizontal scaling: Add more API instances
- Redis Cluster: Distribute load across Redis nodes
- Caching: Cache rule lookups (optional enhancement)

## Security Considerations

### Current Implementation

- ✅ IP-based rate limiting (prevents abuse)
- ✅ Configurable key templates
- ✅ Management endpoints excluded from rate limiting
- ✅ Input validation on rule creation

### Recommended Enhancements

- **Authentication**: Require authentication for rule management
- **Authorization**: Role-based access control
- **IP Whitelisting**: Allow certain IPs to bypass limits
- **Rate Limit Exemptions**: Configure exceptions
- **Monitoring**: Alert on rate limit violations
- **HTTPS**: Always use HTTPS in production

## Troubleshooting

### Redis Connection Issues

**Error**: "Unable to connect to Redis"

**Solutions**:
1. Verify Redis is running: `redis-cli ping` (should return "PONG")
2. Check connection string in `appsettings.json`
3. Verify firewall settings
4. Check Redis logs

### Rate Limits Not Working

**Check**:
1. Verify rule is created: `GET /api/rules`
2. Check rule identifier matches request path
3. Verify Redis is accessible
4. Check middleware is registered in `Program.cs`

### High Redis Memory Usage

**Solutions**:
1. Reduce TTL values (window durations)
2. Use Fixed Window algorithm (lower memory)
3. Consider Redis eviction policies
4. Monitor and clean up old keys

## Testing

### Manual Testing

```bash
# 1. Create a rate limit rule
curl -X POST http://localhost:5000/api/rules \
  -H "Content-Type: application/json" \
  -d '{
    "identifier": "GET:/api/test",
    "algorithmType": "SlidingWindow",
    "limit": 5,
    "windowSeconds": 60,
    "keyTemplate": "{ip}"
  }'

# 2. Make requests to test
for i in {1..10}; do
  echo "Request $i:"
  curl -v http://localhost:5000/api/test 2>&1 | grep -E "(HTTP|X-RateLimit)"
  sleep 1
done

# 3. Check status
curl http://localhost:5000/api/status/GET:/api/test
```

### Load Testing

Use tools like Apache Bench or k6:

```bash
# Test with 100 requests, 10 concurrent
ab -n 100 -c 10 http://localhost:5000/api/test
```

## Monitoring and Observability

### Metrics to Monitor

- Rate limit violations (429 responses)
- Redis connection pool usage
- Algorithm performance (latency)
- Rule creation/updates
- Client identification accuracy

### Logging

The service logs:
- Rate limit violations (Warning level)
- Rule management operations (Information level)
- Redis errors (Error level)

## License

[Specify your license here]

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

---

*Built with .NET 8, Redis, and minimal API architecture*

