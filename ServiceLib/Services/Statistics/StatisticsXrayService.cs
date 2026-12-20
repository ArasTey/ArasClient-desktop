namespace ServiceLib.Services.Statistics;

public class StatisticsXrayService
{
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _worker;
    private readonly Config _config;
    private readonly TrafficOwner? _owner;
    private readonly Func<ServerSpeedItem, Task> _update;
    public StatisticsXrayService(Config config, Func<ServerSpeedItem, Task> updateFunc) : this(config, updateFunc, null) { }

    internal StatisticsXrayService(Config config, Func<ServerSpeedItem, Task> updateFunc, TrafficOwner? owner)
    {
        _config = config; _update = updateFunc; _owner = owner;
        var token = _cts.Token;
        _worker = Task.Run(() => Run(token));
    }

    private int _closed;
    public void Close()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        _cts.Cancel();
        _ = _worker.ContinueWith(_ => _cts.Dispose(), TaskScheduler.Default);
    }

    private async Task Run(CancellationToken token)
    {
        var sampler = new TrafficMeasurement();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        HttpClient? client = null;
        try
        {
            // The first read anchors the counters; it cannot publish a rate by itself.
            // Sample immediately on owned startup so the first rate needs only one tick.
            var firstOwnedRead = _owner.HasValue;
            while (!token.IsCancellationRequested &&
                   (firstOwnedRead || await timer.WaitForNextTickAsync(token).ConfigureAwait(false)))
            {
                firstOwnedRead = false;
                var session = TrafficSession.Capture(_config);
                if (_owner is { } expected && session != expected) return;
                if (AppManager.Instance.RunningCoreType != ECoreType.Xray || session is not { } owner)
                {
                    sampler.Reset(); continue;
                }
                try
                {
                    if (client is null)
                    {
                        client = HttpClientHelper.Instance.GetHttpClient(false);
                        client.Timeout = TimeSpan.FromSeconds(4);
                        // The local stats endpoint can report many tagged outbounds. Bound accidental
                        // oversized responses without holding a second UTF-16 copy of each JSON document.
                        client.MaxResponseContentBufferSize = 4 * 1024 * 1024;
                    }
                    var result = await client.GetByteArrayAsync($"{Global.HttpProtocol}{Global.Loopback}:{AppManager.Instance.StatePort}/debug/vars", token).ConfigureAwait(false);
                    var stamp = Stopwatch.GetTimestamp();
                    if (owner != TrafficSession.Capture(_config) || TrafficMeasurement.Xray(result) is not { } counters) continue;
                    var value = sampler.Observe(owner, counters, stamp, Stopwatch.Frequency);
                    if (value is { } m) await _update(TrafficSession.ToDto(owner, m, stamp)).ConfigureAwait(false);
                }
                catch (Exception e) when (e is HttpRequestException or IOException || e is OperationCanceledException && !token.IsCancellationRequested) { }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { client?.Dispose(); }
    }
}
