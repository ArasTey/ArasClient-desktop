namespace ServiceLib.Models.Dto;

public class SpeedTestResult
{
    public long Generation { get; set; }
    public ProfileLatency? Latency { get; set; }

    public string? IndexId { get; set; }

    public string? Delay { get; set; }

    public string? Speed { get; set; }

    public string? IpInfo { get; set; }
}
