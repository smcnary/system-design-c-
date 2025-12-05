using System.ComponentModel.DataAnnotations;
using RateLimiterApi.Models;

namespace RateLimiterApi.DTOs;

public class CreateRateLimitRequest
{
    [Required]
    public string Identifier { get; set; } = string.Empty;

    [Required]
    public RateLimitAlgorithmType AlgorithmType { get; set; }

    [Range(1, int.MaxValue)]
    public int Limit { get; set; }

    [Range(1, int.MaxValue)]
    public int WindowSeconds { get; set; }

    public string KeyTemplate { get; set; } = "{ip}";
}

