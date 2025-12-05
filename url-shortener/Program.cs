using Microsoft.EntityFrameworkCore;
using UrlShortener.Data;
using UrlShortener.DTOs;
using UrlShortener.Services;

var builder = WebApplication.CreateBuilder(args);

// Add DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add services
builder.Services.AddScoped<UrlShortenerService>();

var app = builder.Build();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.EnsureCreated();
}

// Minimal API endpoints

// POST /api/shorten - Create a short URL
app.MapPost("/api/shorten", async (ShortenUrlRequest request, UrlShortenerService service, HttpContext httpContext) =>
{
    if (!Uri.TryCreate(request.OriginalUrl, UriKind.Absolute, out var uri))
    {
        return Results.BadRequest(new { error = "Invalid URL format" });
    }

    try
    {
        var shortUrl = await service.ShortenUrlAsync(request.OriginalUrl);
        
        var baseUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
        var shortUrlFull = $"{baseUrl}/{shortUrl.ShortCode}";

        var response = new ShortenUrlResponse
        {
            ShortCode = shortUrl.ShortCode,
            ShortUrl = shortUrlFull,
            OriginalUrl = shortUrl.OriginalUrl
        };

        return Results.Ok(response);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Error shortening URL: {OriginalUrl}", request.OriginalUrl);
        return Results.Problem("An error occurred while shortening the URL");
    }
})
.WithName("ShortenUrl");

// GET /api/{shortCode} - Get URL info (returns JSON)
app.MapGet("/api/{shortCode}", async (string shortCode, UrlShortenerService service, HttpContext httpContext) =>
{
    var originalUrl = await service.GetOriginalUrlAsync(shortCode);

    if (originalUrl == null)
    {
        return Results.NotFound(new { error = "Short code not found" });
    }

    var baseUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
    var shortUrlFull = $"{baseUrl}/{shortCode}";

    return Results.Ok(new
    {
        shortCode = shortCode,
        shortUrl = shortUrlFull,
        originalUrl = originalUrl
    });
})
.WithName("GetUrlInfo");

// GET /{shortCode} - Redirect to original URL
app.MapGet("/{shortCode}", async (string shortCode, UrlShortenerService service) =>
{
    var originalUrl = await service.GetOriginalUrlAsync(shortCode);

    if (originalUrl == null)
    {
        return Results.NotFound(new { error = "Short code not found" });
    }

    return Results.Redirect(originalUrl, permanent: false);
})
.WithName("RedirectToOriginalUrl");

app.Run();

