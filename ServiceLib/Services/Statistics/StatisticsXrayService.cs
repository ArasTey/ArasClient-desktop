using System.Text.Json;

namespace ServiceLib.Services.Statistics;

public class StatisticsXrayService
{
    private const long linkBase = 1024;
    private long _lastProxyUpBytes;
    private long _lastProxyDownBytes;
    private long _lastDirectUpBytes;
    private long _lastDirectDownBytes;
    private bool _hasBaseline;
    private readonly Config _config;
    private CancellationTokenSource? _cts;
    private readonly Func<ServerSpeedItem, Task>? _updateFunc;
    private static readonly HttpClient _directHttp = new(new HttpClientHandler { UseProxy = false })
    {
        Timeout = TimeSpan.FromSeconds(2)
    };
    private string Url => $"{Global.HttpProtocol}{Global.Loopback}:{AppManager.Instance.StatePort}/debug/vars";
    private static readonly string _tag = "StatisticsXrayService";

    public StatisticsXrayService(Config config, Func<ServerSpeedItem, Task> updateFunc)
    {
        _config = config;
        _updateFunc = updateFunc;

        Task.Run(Run);
    }

    public void Close()
    {
        try
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private async Task Run()
    {
        Close();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
        {
            try
            {
                if (!CoreManager.Instance.IsCoreRunning || AppManager.Instance.RunningCoreType != ECoreType.Xray)
                {
                    if (_hasBaseline)
                    {
                        _hasBaseline = false;
                        _lastProxyUpBytes = _lastProxyDownBytes = _lastDirectUpBytes = _lastDirectDownBytes = 0;
                        if (_updateFunc != null)
                        {
                            await _updateFunc.Invoke(new ServerSpeedItem()).ConfigureAwait(false);
                        }
                    }
                    continue;
                }

                var result = await _directHttp.GetStringAsync(Url, token).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(result))
                {
                    var server = ParseOutput(result);
                    if (server != null && _updateFunc != null)
                    {
                        await _updateFunc.Invoke(server).ConfigureAwait(false);
                    }
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                await Task.Delay(1500, token).ConfigureAwait(false);
            }
        }
    }

    public ServerSpeedItem? ParseOutput(string result)
    {
        try
        {
            using var doc = JsonDocument.Parse(result);
            if (!doc.RootElement.TryGetProperty("stats", out var statsEl))
            {
                return null;
            }

            long totalProxyUp = 0;
            long totalProxyDown = 0;
            long totalDirectUp = 0;
            long totalDirectDown = 0;

            if (statsEl.TryGetProperty("outbound", out var outboundEl) && outboundEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in outboundEl.EnumerateObject())
                {
                    var key = prop.Name;
                    if (key.Equals(Global.BlockTag, StringComparison.OrdinalIgnoreCase)
                        || key.Equals("api", StringComparison.OrdinalIgnoreCase)
                        || key.Equals("metrics", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    long up = 0, down = 0;
                    if (prop.Value.TryGetProperty("uplink", out var upEl) && upEl.TryGetInt64(out var u)) up = u;
                    if (prop.Value.TryGetProperty("downlink", out var dnEl) && dnEl.TryGetInt64(out var d)) down = d;

                    if (key.Equals(Global.DirectTag, StringComparison.OrdinalIgnoreCase))
                    {
                        totalDirectUp += up;
                        totalDirectDown += down;
                    }
                    else
                    {
                        totalProxyUp += up;
                        totalProxyDown += down;
                    }
                }
            }

            // First sample after core start: establish baseline cleanly
            if (!_hasBaseline
                || totalDirectDown < _lastDirectDownBytes
                || totalProxyDown < _lastProxyDownBytes
                || totalDirectUp < _lastDirectUpBytes
                || totalProxyUp < _lastProxyUpBytes)
            {
                _hasBaseline = true;
                _lastProxyUpBytes = totalProxyUp;
                _lastProxyDownBytes = totalProxyDown;
                _lastDirectUpBytes = totalDirectUp;
                _lastDirectDownBytes = totalDirectDown;
                return new ServerSpeedItem();
            }

            var deltaProxyUp = totalProxyUp - _lastProxyUpBytes;
            var deltaProxyDown = totalProxyDown - _lastProxyDownBytes;
            var deltaDirectUp = totalDirectUp - _lastDirectUpBytes;
            var deltaDirectDown = totalDirectDown - _lastDirectDownBytes;

            _lastProxyUpBytes = totalProxyUp;
            _lastProxyDownBytes = totalProxyDown;
            _lastDirectUpBytes = totalDirectUp;
            _lastDirectDownBytes = totalDirectDown;

            return new ServerSpeedItem
            {
                ProxyUpBytes = deltaProxyUp,
                ProxyDownBytes = deltaProxyDown,
                DirectUpBytes = deltaDirectUp,
                DirectDownBytes = deltaDirectDown,
                ProxyUp = deltaProxyUp / linkBase,
                ProxyDown = deltaProxyDown / linkBase,
                DirectUp = deltaDirectUp / linkBase,
                DirectDown = deltaDirectDown / linkBase,
            };
        }
        catch
        {
            // ignored
        }

        return null;
    }
}
