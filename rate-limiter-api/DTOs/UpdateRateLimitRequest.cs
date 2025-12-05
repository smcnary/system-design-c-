using System.ComponentModel.DataAnnotations;
using RateLimiterApi.Models;

namespace RateLimiterApi.DTOs;

public class UpdateRateLimitRequest
{
    [Required]
    public RateLimitAlgorithmType AlgorithmType { get; set; }

    [Range(1, int.MaxValue)]
    public int Limit { get; set; }

    [Range(1, int.MaxValue)]
    public int WindowSeconds { get; set; }

    public string KeyTemplate { get; set; } = "{ip}";
}

