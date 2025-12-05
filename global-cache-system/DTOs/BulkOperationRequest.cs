namespace GlobalCacheSystem.DTOs;

public class BulkOperationRequest
{
    public List<string>? Keys { get; set; }
    public Dictionary<string, object>? Items { get; set; }
    public int? TtlSeconds { get; set; }
    public string Operation { get; set; } = "get"; // get, set, delete
}

