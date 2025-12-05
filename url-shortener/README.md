# URL Shortener Service

A URL shortener service built with .NET 8 Minimal API and PostgreSQL. This service allows users to convert long URLs into short, shareable links that redirect to the original URLs.

## Architecture Overview

The URL shortener follows a simple, efficient architecture:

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
│  │   API Endpoints               │  │
│  │  • POST /api/shorten          │  │
│  │  • GET /{shortCode}           │  │
│  │  • GET /api/{shortCode}       │  │
│  └───────────┬───────────────────┘  │
│              │                       │
│  ┌───────────▼───────────────────┐  │
│  │   UrlShortenerService         │  │
│  │   • GenerateShortCode()       │  │
│  │   • ShortenUrlAsync()         │  │
│  │   • GetOriginalUrlAsync()     │  │
│  └───────────┬───────────────────┘  │
└──────────────┼──────────────────────┘
               │
               │ Entity Framework Core
               ▼
┌─────────────────────────────────────┐
│         PostgreSQL Database         │
│  ┌───────────────────────────────┐  │
│  │      ShortUrls Table          │  │
│  │  • Id (Primary Key)           │  │
│  │  • OriginalUrl                │  │
│  │  • ShortCode (Unique Index)   │  │
│  │  • CreatedAt                  │  │
│  └───────────────────────────────┘  │
└─────────────────────────────────────┘
```

## How URL Shortening Works

### Base62 Encoding

The service uses **base62 encoding** to convert database IDs into short, URL-friendly codes. Base62 uses 62 characters:
- Numbers: `0-9` (10 characters)
- Uppercase letters: `A-Z` (26 characters)
- Lowercase letters: `a-z` (26 characters)

This provides:
- **Short codes**: A 7-character base62 code can represent over 3.5 trillion URLs (62^7)
- **URL-safe**: No special characters that need encoding
- **Case-sensitive**: More combinations per character length

### Short Code Generation Process

1. **URL Submission**: User submits a long URL via `POST /api/shorten`
2. **Duplicate Check**: Service checks if the URL has already been shortened
3. **Database Insert**: If new, the URL is saved to the database with an auto-incrementing ID
4. **Code Generation**: The database ID is converted to base62 (e.g., ID `1` → `"1"`, ID `62` → `"10"`, ID `100` → `"1C"`)
5. **Collision Handling**: The service checks for code collisions (extremely rare) and handles them
6. **Response**: Returns the short code and full short URL

### Example Flow

```
1. User submits: "https://example.com/very/long/url/with/many/segments"
   
2. Service generates short code: "abc123"
   
3. Service returns: "http://localhost:5000/abc123"
   
4. User visits: "http://localhost:5000/abc123"
   
5. Service looks up "abc123" in database
   
6. Service redirects (302) to: "https://example.com/very/long/url/with/many/segments"
```

## Database Schema

### ShortUrls Table

| Column      | Type      | Constraints              | Description                          |
|-------------|-----------|--------------------------|--------------------------------------|
| Id          | bigint    | Primary Key, Auto-increment | Unique identifier for each URL      |
| OriginalUrl | varchar(2048) | Required              | The original long URL               |
| ShortCode   | varchar(10)   | Required, Unique Index  | The generated short code            |
| CreatedAt   | timestamp | Required, Default: UtcNow | When the URL was shortened          |

### Entity Framework Configuration

- **Unique Index** on `ShortCode` ensures no duplicate codes
- **Maximum Length** constraints prevent excessive storage
- **Auto-generated IDs** ensure sequential numbering for base62 encoding

## API Endpoints

### 1. Create Short URL

**POST** `/api/shorten`

Creates a shortened URL from a long URL.

**Request:**
```json
{
  "originalUrl": "https://example.com/very/long/url"
}
```

**Response (200 OK):**
```json
{
  "shortCode": "abc123",
  "shortUrl": "http://localhost:5000/abc123",
  "originalUrl": "https://example.com/very/long/url"
}
```

**Error Response (400 Bad Request):**
```json
{
  "error": "Invalid URL format"
}
```

**Example using cURL:**
```bash
curl -X POST http://localhost:5000/api/shorten \
  -H "Content-Type: application/json" \
  -d '{"originalUrl": "https://example.com/very/long/url"}'
```

### 2. Redirect to Original URL

**GET** `/{shortCode}`

Redirects to the original URL (302 redirect).

**Example:**
```
GET http://localhost:5000/abc123
→ Redirects to: https://example.com/very/long/url
```

**Error Response (404 Not Found):**
```json
{
  "error": "Short code not found"
}
```

### 3. Get URL Information

**GET** `/api/{shortCode}`

Returns JSON information about a shortened URL without redirecting.

**Response (200 OK):**
```json
{
  "shortCode": "abc123",
  "shortUrl": "http://localhost:5000/abc123",
  "originalUrl": "https://example.com/very/long/url"
}
```

**Error Response (404 Not Found):**
```json
{
  "error": "Short code not found"
}
```

## Setup and Installation

### Prerequisites

- .NET 8 SDK or later
- PostgreSQL 12 or later
- (Optional) Docker for running PostgreSQL in a container

### Step 1: Install .NET 8 SDK

Download and install from [Microsoft's website](https://dotnet.microsoft.com/download/dotnet/8.0).

### Step 2: Set Up PostgreSQL Database

**Option A: Local PostgreSQL Installation**

1. Install PostgreSQL on your machine
2. Create a database:
   ```sql
   CREATE DATABASE urlshortener;
   ```

**Option B: Using Docker**

```bash
docker run --name urlshortener-postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=urlshortener \
  -p 5432:5432 \
  -d postgres:15
```

### Step 3: Configure Connection String

Update `appsettings.json` or `appsettings.Development.json` with your PostgreSQL connection details:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=urlshortener;Username=postgres;Password=postgres"
  }
}
```

### Step 4: Restore Dependencies

Navigate to the project directory:

```bash
cd url-shortener
dotnet restore
```

### Step 5: Create Database

The application uses `Database.EnsureCreated()` which will automatically create the database schema on first run. For production, you should use migrations instead:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### Step 6: Run the Application

```bash
dotnet run
```

The application will start on:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:5001` (if configured)

Swagger UI is available in development mode at: `http://localhost:5000/swagger`

## How Redirects Work

When a user visits a short URL like `http://localhost:5000/abc123`:

1. **Route Matching**: The Minimal API matches the `/{shortCode}` route
2. **Database Lookup**: The service queries the database for the short code
3. **URL Retrieval**: If found, the original URL is retrieved
4. **HTTP Redirect**: The server responds with a `302 Found` status code and a `Location` header pointing to the original URL
5. **Browser Redirect**: The browser automatically follows the redirect and loads the original URL

### Redirect Type: 302 vs 301

The service uses **302 (Temporary Redirect)** by default. This allows:
- Analytics tracking (each redirect is logged)
- URL updates (change destination without breaking links)
- Better caching control

For permanent redirects, change `permanent: false` to `permanent: true` in `Program.cs`.

## Features

### Current Features

- ✅ URL shortening with base62 encoding
- ✅ Automatic redirect to original URLs
- ✅ Duplicate URL detection (returns existing short code)
- ✅ URL validation
- ✅ JSON API for programmatic access
- ✅ Swagger/OpenAPI documentation (development mode)
- ✅ PostgreSQL persistence
- ✅ Error handling

### Potential Enhancements

- Click analytics (track how many times URLs are accessed)
- Custom short codes
- URL expiration dates
- User authentication and private URLs
- Rate limiting
- QR code generation
- Bulk URL shortening
- URL preview/metadata extraction

## Project Structure

```
url-shortener/
├── Program.cs                    # Minimal API endpoints and configuration
├── UrlShortener.csproj          # Project file with dependencies
├── Models/
│   └── ShortUrl.cs              # Database entity model
├── Data/
│   └── ApplicationDbContext.cs  # Entity Framework DbContext
├── Services/
│   └── UrlShortenerService.cs   # Business logic for URL shortening
├── DTOs/
│   ├── ShortenUrlRequest.cs     # Request data transfer object
│   └── ShortenUrlResponse.cs    # Response data transfer object
├── appsettings.json             # Production configuration
├── appsettings.Development.json # Development configuration
└── README.md                    # This file
```

## Technical Decisions

### Why Base62 Encoding?

- **Efficient**: Converts numeric IDs into short, readable strings
- **URL-safe**: No special characters requiring encoding
- **Scalable**: 7 characters = 3.5+ trillion possible URLs
- **Deterministic**: Same ID always produces the same code

### Why Minimal API?

- **Lightweight**: Less boilerplate than traditional MVC
- **Modern**: Built for .NET 6+ with async/await support
- **Performance**: Minimal overhead, faster startup
- **Simplicity**: Perfect for microservices and simple APIs

### Why PostgreSQL?

- **Robust**: Production-ready, ACID-compliant database
- **Scalable**: Handles high traffic and large datasets
- **Features**: Rich feature set (JSON support, full-text search, etc.)
- **Open Source**: No licensing costs

## Performance Considerations

### Scalability

- **Horizontal Scaling**: Stateless design allows multiple instances
- **Database Indexing**: Unique index on `ShortCode` ensures fast lookups
- **Connection Pooling**: Entity Framework manages database connections efficiently

### Optimization Opportunities

- **Caching**: Add Redis cache for frequently accessed URLs
- **CDN**: Use CDN for static redirects (if serving many redirects)
- **Read Replicas**: Separate read/write databases for high traffic
- **Database Sharding**: Partition by short code prefix for massive scale

## Security Considerations

### Current Implementation

- ✅ URL validation (prevents invalid URLs)
- ✅ SQL injection protection (via Entity Framework parameterized queries)
- ✅ Input length limits (prevents buffer overflow)

### Recommended Enhancements

- **Rate Limiting**: Prevent abuse and DDoS attacks
- **URL Validation**: Block malicious URLs (phishing, malware)
- **Authentication**: Require login for URL creation (prevent abuse)
- **HTTPS**: Always use HTTPS in production
- **CORS**: Configure Cross-Origin Resource Sharing appropriately

## Troubleshooting

### Database Connection Issues

**Error**: "Unable to connect to database"

**Solutions**:
1. Verify PostgreSQL is running: `pg_isready` or `docker ps`
2. Check connection string in `appsettings.json`
3. Verify database exists: `psql -U postgres -l`
4. Check firewall settings

### Port Already in Use

**Error**: "Address already in use"

**Solution**: Change the port in `Properties/launchSettings.json` or use:
```bash
dotnet run --urls "http://localhost:5001"
```

### Database Schema Not Created

**Solution**: Ensure `Database.EnsureCreated()` runs or create migrations:
```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Testing

### Manual Testing with cURL

**Create a short URL:**
```bash
curl -X POST http://localhost:5000/api/shorten \
  -H "Content-Type: application/json" \
  -d '{"originalUrl": "https://www.google.com"}'
```

**Get URL info:**
```bash
curl http://localhost:5000/api/abc123
```

**Test redirect (follow redirects):**
```bash
curl -L http://localhost:5000/abc123
```

### Testing with Swagger UI

1. Navigate to `http://localhost:5000/swagger` in your browser
2. Use the interactive API documentation to test endpoints
3. Click "Try it out" on any endpoint to test

## License

[Specify your license here]

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

---

*Built with .NET 8 and PostgreSQL*

