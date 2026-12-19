using System.Net.WebSockets;

namespace ServiceLib.Services.Statistics;

public class StatisticsSingboxService
{
    private readonly Config _config;
    private readonly TrafficOwner? _owner;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _worker;
    private readonly Func<ServerSpeedItem, Task> _update;
    public StatisticsSingboxService(Config config, Func<ServerSpeedItem, Task> updateFunc) : this(config, updateFunc, null) { }

    internal StatisticsSingboxService(Config config, Func<ServerSpeedItem, Task> updateFunc, TrafficOwner? owner)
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
        var buffer = new byte[1024];
        try
        {
            while (!token.IsCancellationRequested)
            {
                var session = TrafficSession.Capture(_config);
                if (_owner is { } expected && session != expected) return;
                if (!AppManager.Instance.IsRunningCore(ECoreType.sing_box) || session is not { } owner)
                {
                    await Task.Delay(1000, token).ConfigureAwait(false); continue;
                }
                try
                {
                    using var ws = new ClientWebSocket();
                    await ws.ConnectAsync(new Uri($"ws://{Global.Loopback}:{AppManager.Instance.StatePort2}/traffic"), token).ConfigureAwait(false);
                    while (ws.State == WebSocketState.Open && !token.IsCancellationRequested)
                    {
                        int used = 0; ValueWebSocketReceiveResult res;
                        do
                        {
                            if (used == buffer.Length) throw new InvalidDataException("Oversized traffic frame.");
                            res = await ws.ReceiveAsync(buffer.AsMemory(used), token).ConfigureAwait(false);
                            used += res.Count;
                        } while (!res.EndOfMessage && res.MessageType != WebSocketMessageType.Close);
                        if (res.MessageType == WebSocketMessageType.Close || owner != TrafficSession.Capture(_config) || !AppManager.Instance.IsRunningCore(ECoreType.sing_box)) break;
                        if (res.MessageType != WebSocketMessageType.Text ||
                            TrafficMeasurement.Clash(buffer.AsMemory(0, used)) is not { } rate) continue;
                        // Clash /traffic publishes one second of traffic in bytes per direction, not cumulative counters.
                        await _update(TrafficSession.ToDto(owner, new MeasuredTraffic(rate, rate), Stopwatch.GetTimestamp())).ConfigureAwait(false);
                    }
                }
                catch (Exception e) when (e is WebSocketException or HttpRequestException or IOException or InvalidDataException) { }
                await Task.Delay(1000, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
}
