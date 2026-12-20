namespace ServiceLib.Manager;

public class StatisticsManager
{
    private static readonly Lazy<StatisticsManager> instance = new(() => new());
    public static StatisticsManager Instance => instance.Value;

    private readonly SemaphoreSlim _sampleGate = new(1, 1);
    private readonly Lock _collectorGate = new();
    private bool _desktopCollectors;
    private TrafficOwner? _desktopCollectorOwner;
    private (string? Id, long Epoch, long Up, long Down) _fraction;
    private Config _config;
    private ServerStatItem? _serverStatItem;
    private List<ServerStatItem> _lstServerStat;
    private Func<ServerSpeedItem, Task>? _updateFunc;

    private StatisticsXrayService? _statisticsXray;
    private StatisticsSingboxService? _statisticsSingbox;
    private static readonly string _tag = "StatisticsHandler";
    public List<ServerStatItem> ServerStat => _lstServerStat;

    public async Task Init(Config config, Func<ServerSpeedItem, Task> updateFunc)
    {
        _config = config;
        _updateFunc = updateFunc;
        if (config.GuiItem.EnableStatistics || _config.GuiItem.DisplayRealTimeSpeed)
        {
            if (_config.GuiItem.EnableStatistics) await InitData();
            else _lstServerStat = [];

            if (DesktopConnectionPolicy.UseExplicitConnect)
            {
                lock (_collectorGate)
                {
                    _desktopCollectors = true;
                    CoreManager.Instance.DesktopCoreChanged -= ReconcileDesktopCollector;
                    CoreManager.Instance.DesktopCoreChanged += ReconcileDesktopCollector;
                }
                ReconcileDesktopCollector();
            }
            else
            {
                // Legacy frontends can run without desktop lifecycle notifications.
                _statisticsXray = new StatisticsXrayService(config, UpdateServerStatHandler);
                _statisticsSingbox = new StatisticsSingboxService(config, UpdateServerStatHandler);
            }
        }
    }

    public void Close()
    {
        try
        {
            lock (_collectorGate)
            {
                _desktopCollectors = false;
                CoreManager.Instance.DesktopCoreChanged -= ReconcileDesktopCollector;
                StopCollectors();
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void StopCollectors()
    {
        _statisticsXray?.Close();
        _statisticsSingbox?.Close();
        _statisticsXray = null;
        _statisticsSingbox = null;
        _desktopCollectorOwner = null;
    }

    private void ReconcileDesktopCollector()
    {
        lock (_collectorGate)
        {
            if (!_desktopCollectors) return; // may have raced a captured event during shutdown
            var core = CoreManager.Instance.ReadDesktopCore();
            var owner = core.IsRunning && core.ProfileId is { Length: > 0 } id
                && core.Operation != DesktopCoreOperation.Stopping
                ? new TrafficOwner(core.Epoch, id) : (TrafficOwner?)null;
            if (_desktopCollectorOwner == owner) return;
            StopCollectors();
            // Ownership may have been assigned before the core family or pre-core was set.
            // Wait for LoadCore's final notification to avoid polling the wrong endpoint.
            if (owner is not { } live || core.Operation != DesktopCoreOperation.Idle) return;
            if (AppManager.Instance.RunningCoreType == ECoreType.Xray)
                _statisticsXray = new StatisticsXrayService(_config, UpdateServerStatHandler, live);
            else if (AppManager.Instance.IsRunningCore(ECoreType.sing_box))
                _statisticsSingbox = new StatisticsSingboxService(_config, UpdateServerStatHandler, live);
            if (_statisticsXray is not null || _statisticsSingbox is not null)
                _desktopCollectorOwner = live;
        }
    }

    public async Task ClearAllServerStatistics()
    {
        await SQLiteHelper.Instance.ExecuteAsync($"delete from ServerStatItem ");
        _serverStatItem = null;
        _fraction = default;
        _lstServerStat = [];
    }

    public async Task SaveTo()
    {
        try
        {
            if (_lstServerStat != null)
            {
                await SQLiteHelper.Instance.UpdateAllAsync(_lstServerStat);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    public async Task CloneServerStatItem(string indexId, string toIndexId)
    {
        if (_lstServerStat == null)
        {
            return;
        }

        if (indexId == toIndexId)
        {
            return;
        }

        var stat = _lstServerStat.FirstOrDefault(t => t.IndexId == indexId);
        if (stat == null)
        {
            return;
        }

        var toStat = JsonUtils.DeepCopy(stat);
        toStat.IndexId = toIndexId;
        await SQLiteHelper.Instance.ReplaceAsync(toStat);
        _lstServerStat.Add(toStat);
    }

    private async Task InitData()
    {
        await SQLiteHelper.Instance.ExecuteAsync($"delete from ServerStatItem where indexId not in ( select indexId from ProfileItem )");

        var ticks = DateTime.Now.Date.Ticks;
        await SQLiteHelper.Instance.ExecuteAsync($"update ServerStatItem set todayUp = 0,todayDown=0,dateNow={ticks} where dateNow<>{ticks}");

        _lstServerStat = await SQLiteHelper.Instance.TableAsync<ServerStatItem>().ToListAsync();
    }

    private async Task UpdateServerStatHandler(ServerSpeedItem server)
    {
        await _sampleGate.WaitAsync();
        try { await UpdateServerStat(server); }
        finally { _sampleGate.Release(); }
    }

    private async Task UpdateServerStat(ServerSpeedItem server)
    {
        var owner = new TrafficOwner(server.CoreEpoch, server.IndexId);
        if (TrafficSession.Capture(_config) != owner) return;
        if (!_config.GuiItem.EnableStatistics)
        {
            // Live rates do not enable historical storage.
            if (_updateFunc is not null) await _updateFunc(server);
            return;
        }
        await GetServerStatItem(owner.Profile);
        if (_serverStatItem is null || TrafficSession.Capture(_config) != owner) return;

        // Existing on-disk totals are whole KiB. Carry the fractional bytes for this session;
        // do not count a rate as a quantity, or lose every packet on a slow connection.
        if (_fraction.Id != owner.Profile || _fraction.Epoch != owner.Epoch)
            _fraction = (owner.Profile, owner.Epoch, 0, 0);
        var up = server.MeasuredUploadBytes / 1024;
        var down = server.MeasuredDownloadBytes / 1024;
        _fraction.Up += server.MeasuredUploadBytes % 1024;
        _fraction.Down += server.MeasuredDownloadBytes % 1024;
        up += _fraction.Up / 1024; down += _fraction.Down / 1024;
        _fraction.Up %= 1024; _fraction.Down %= 1024;
        _serverStatItem.TodayUp += up; _serverStatItem.TodayDown += down;
        _serverStatItem.TotalUp += up; _serverStatItem.TotalDown += down;

        server.TodayUp = _serverStatItem.TodayUp;
        server.TodayDown = _serverStatItem.TodayDown;
        server.TotalUp = _serverStatItem.TotalUp;
        server.TotalDown = _serverStatItem.TotalDown;
        await _updateFunc?.Invoke(server);
    }

    private async Task GetServerStatItem(string indexId)
    {
        var ticks = DateTime.Now.Date.Ticks;
        if (_serverStatItem != null && _serverStatItem.IndexId != indexId)
        {
            _serverStatItem = null;
        }

        if (_serverStatItem == null)
        {
            _serverStatItem = _lstServerStat.FirstOrDefault(t => t.IndexId == indexId);
            if (_serverStatItem == null)
            {
                _serverStatItem = new ServerStatItem
                {
                    IndexId = indexId,
                    TotalUp = 0,
                    TotalDown = 0,
                    TodayUp = 0,
                    TodayDown = 0,
                    DateNow = ticks
                };
                await SQLiteHelper.Instance.ReplaceAsync(_serverStatItem);
                _lstServerStat.Add(_serverStatItem);
            }
        }

        if (_serverStatItem.DateNow != ticks)
        {
            _serverStatItem.TodayUp = 0;
            _serverStatItem.TodayDown = 0;
            _serverStatItem.DateNow = ticks;
        }
    }
}
