using System.ComponentModel.DataAnnotations;

namespace UrlShortener.DTOs;

public class ShortenUrlRequest
{
    [Required]
    [Url]
    public string OriginalUrl { get; set; } = string.Empty;
}

