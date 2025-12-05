namespace GlobalCacheSystem.Models;

public class CacheStatistics
{
    public long TotalKeys { get; set; }
    public long MemoryUsage { get; set; }
    public double HitRate { get; set; }
    public double MissRate { get; set; }
    public long OperationsCount { get; set; }
    public long GetOperations { get; set; }
    public long SetOperations { get; set; }
    public long DeleteOperations { get; set; }
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}

