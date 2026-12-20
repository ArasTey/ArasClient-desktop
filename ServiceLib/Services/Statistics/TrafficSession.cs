namespace ServiceLib.Services.Statistics;

internal static class TrafficSession
{
    internal static TrafficOwner? Capture(Config config)
    {
        var live = CoreManager.Instance.ReadDesktopCore();
        if (live.IsInitialized || live.Epoch > 0)
            return live.IsRunning && live.ProfileId is { Length: > 0 } id ? new(live.Epoch, id) : null;
        // Legacy (non-desktop) hosts may not supply a process generation.
        return config.IndexId is { Length: > 0 } selected ? new(0, selected) : null;
    }

    internal static ServerSpeedItem ToDto(TrafficOwner owner, MeasuredTraffic m, long stamp) => new()
    {
        IndexId = owner.Profile, CoreEpoch = owner.Epoch, SampleTimestamp = stamp,
        UploadBytesPerSecond = m.Rate.Up, DownloadBytesPerSecond = m.Rate.Down,
        DirectUploadBytesPerSecond = m.Rate.DirectUp, DirectDownloadBytesPerSecond = m.Rate.DirectDown,
        ProxyUp = m.Rate.Up / 1024, ProxyDown = m.Rate.Down / 1024,
        DirectUp = m.Rate.DirectUp / 1024, DirectDown = m.Rate.DirectDown / 1024,
        MeasuredUploadBytes = m.Delta.Up, MeasuredDownloadBytes = m.Delta.Down
    };
}
