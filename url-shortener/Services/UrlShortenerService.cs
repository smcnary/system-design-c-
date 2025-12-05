using Microsoft.EntityFrameworkCore;
using UrlShortener.Data;
using UrlShortener.Models;

namespace UrlShortener.Services;

public class UrlShortenerService
{
    private const string Base62Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UrlShortenerService> _logger;

    public UrlShortenerService(ApplicationDbContext context, ILogger<UrlShortenerService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public string GenerateShortCode(long id)
    {
        if (id == 0)
            return Base62Chars[0].ToString();

        var result = new System.Text.StringBuilder();
        
        while (id > 0)
        {
            result.Insert(0, Base62Chars[(int)(id % 62)]);
            id /= 62;
        }

        return result.ToString();
    }

    public async Task<ShortUrl> ShortenUrlAsync(string originalUrl)
    {
        // Check if URL already exists
        var existingUrl = await _context.ShortUrls
            .FirstOrDefaultAsync(u => u.OriginalUrl == originalUrl);

        if (existingUrl != null)
        {
            _logger.LogInformation("URL already shortened: {OriginalUrl} -> {ShortCode}", originalUrl, existingUrl.ShortCode);
            return existingUrl;
        }

        // Create new short URL
        var shortUrl = new ShortUrl
        {
            OriginalUrl = originalUrl,
            CreatedAt = DateTime.UtcNow
        };

        _context.ShortUrls.Add(shortUrl);
        await _context.SaveChangesAsync();

        // Generate short code based on the ID
        shortUrl.ShortCode = GenerateShortCode(shortUrl.Id);

        // Handle potential collisions (very unlikely with base62, but safe)
        var existingCode = await _context.ShortUrls
            .FirstOrDefaultAsync(u => u.ShortCode == shortUrl.ShortCode && u.Id != shortUrl.Id);

        if (existingCode != null)
        {
            // If collision occurs, append characters (extremely rare)
            shortUrl.ShortCode += GenerateShortCode(DateTime.UtcNow.Ticks % 62);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("URL shortened: {OriginalUrl} -> {ShortCode}", originalUrl, shortUrl.ShortCode);

        return shortUrl;
    }

    public async Task<string?> GetOriginalUrlAsync(string shortCode)
    {
        var shortUrl = await _context.ShortUrls
            .FirstOrDefaultAsync(u => u.ShortCode == shortCode);

        if (shortUrl != null)
        {
            _logger.LogInformation("Redirecting: {ShortCode} -> {OriginalUrl}", shortCode, shortUrl.OriginalUrl);
            return shortUrl.OriginalUrl;
        }

        _logger.LogWarning("Short code not found: {ShortCode}", shortCode);
        return null;
    }
}

