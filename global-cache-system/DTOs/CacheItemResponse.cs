namespace GlobalCacheSystem.DTOs;

public class CacheItemResponse
{
    public string Key { get; set; } = string.Empty;
    public object Value { get; set; } = string.Empty;
    public DateTime? ExpiresAt { get; set; }
    public bool Exists { get; set; }
}

