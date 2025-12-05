using System.ComponentModel.DataAnnotations;

namespace GlobalCacheSystem.DTOs;

public class SetCacheRequest
{
    [Required]
    public string Key { get; set; } = string.Empty;

    [Required]
    public object Value { get; set; } = string.Empty;

    public int? TtlSeconds { get; set; }
}

