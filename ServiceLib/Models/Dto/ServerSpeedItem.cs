namespace ServiceLib.Models.Dto;

public class ServerSpeedItem : ServerStatItem
{
    // Legacy columns below retain KiB/s; desktop rendering consumes precise, source-tagged bytes/s.
    public long CoreEpoch { get; set; }
    public long SampleTimestamp { get; set; }
    public long UploadBytesPerSecond { get; set; }
    public long DownloadBytesPerSecond { get; set; }
    public long DirectUploadBytesPerSecond { get; set; }
    public long DirectDownloadBytesPerSecond { get; set; }
    internal long MeasuredUploadBytes { get; set; }
    internal long MeasuredDownloadBytes { get; set; }

    public long ProxyUp { get; set; }

    public long ProxyDown { get; set; }

    public long DirectUp { get; set; }

    public long DirectDown { get; set; }
}

public class TrafficItem
{
    public ulong Up { get; set; }

    public ulong Down { get; set; }
}
