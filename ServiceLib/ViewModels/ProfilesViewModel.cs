namespace ServiceLib.ViewModels;

public partial class ProfilesViewModel : MyReactiveObject
{
    public Interaction<string, bool> ShowYesNoInteraction { get; } = new();
    public Interaction<ProfileItem, bool> SaveFileDialogInteraction { get; } = new();
    public Interaction<string, RxVoid> SetClipboardDataInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> ProfilesFocusInteraction { get; } = new();
    public Interaction<string, RxVoid> ShareServerInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> DispatcherRefreshServersBizInteraction { get; } = new();
    public Interaction<RxVoid, RxVoid> AdjustMainLvColWidthInteraction { get; } = new();

    public EventChannel<RxVoid> ReloadRequested { get; } = new();
    public Interaction<string, RxVoid> ConnectDesktopProfileInteraction { get; } = new();
    public EventChannel<RxVoid> RefreshServersRequested { get; } = new();

    #region private prop

    private string _serverFilter = string.Empty;
    private int _filterVersion, _refreshVersion;
    private string _order = "manual", _loadedGroup = "";
    private bool _reachableOnly, _applyingProjection;
    private string? _presentedGroup;
    private (int Revision, string Group, List<ProfileItemModel> Rows, bool HasSnapshot)? _pendingLibraryPublication;
    private LocalFetchState _libraryLoad;
    public LocalFetchState LibraryLoad
    {
        get => _libraryLoad;
        private set => this.RaiseAndSetIfChanged(ref _libraryLoad, value);
    }
    private List<ProfileItemModel> _source = [];
    private Dictionary<string, ProfileItemModel> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _selectionByGroup = new(StringComparer.Ordinal);

    public int LibraryCount => _source.Count;
    public string LibraryOrder => _order;
    public bool ApplyingLibraryProjection => _applyingProjection;
    public event Action<IReadOnlyList<ProfileItemModel>>? RestoreLibraryMultiselection;

    public bool ReachableOnly
    {
        get => _reachableOnly;
        set
        {
            if (_reachableOnly == value) return;
            _reachableOnly = value;
            this.RaisePropertyChanged(nameof(ReachableOnly));
            ApplyProjection();
        }
    }

    public Task ApplyLibraryOrderAsync(string key)
    {
        if (key is "manual" or "latencyAsc" or "latencyDesc" or "nameAsc" or "nameDesc")
        {
            _order = key;
            this.RaisePropertyChanged(nameof(LibraryOrder));
            return ApplyProjectionAsync();
        }
        return Task.CompletedTask;
    }

    private readonly Dictionary<string, bool> _dicHeaderSort = new();
    private SpeedtestService? _speedtestService;
    private string? _pendingSelectIndexId;

    #endregion private prop

    #region ObservableCollection

    public BulkObservableCollection<ProfileItemModel> ProfileItems { get; } = [];

    public BulkObservableCollection<SubItem> SubItems { get; } = [];

    [Reactive]
    public partial ProfileItemModel SelectedProfile { get; set; }

    public IList<ProfileItemModel> SelectedProfiles { get; set; }

    [Reactive]
    public partial SubItem SelectedSub { get; set; }

    [Reactive]
    public partial SubItem SelectedMoveToGroup { get; set; }

    [Reactive]
    public partial string ServerFilter { get; set; }

    #endregion ObservableCollection

    #region Menu

    //servers delete
    public ReactiveCommand<RxVoid, RxVoid> EditServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> RemoveServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RemoveDuplicateServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RemoveInsecureServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> CopyServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SetDefaultServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ConnectDesktopProfileCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ShareServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> GenGroupAllServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> GenGroupRegionServerCmd { get; }

    //servers move
    public ReactiveCommand<RxVoid, RxVoid> MoveTopCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> MoveUpCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> MoveDownCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> MoveBottomCmd { get; }
    public ReactiveCommand<SubItem, RxVoid> MoveToGroupCmd { get; }

    //servers ping
    public ReactiveCommand<RxVoid, RxVoid> MixedTestServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> TcpingServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RealPingServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> UdpTestServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SpeedServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SortServerResultCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RemoveInvalidServerResultCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> FastRealPingCmd { get; }

    //servers export
    public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> Export2ClientConfigClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2ShareUrlBase64Cmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> Export2InnerUriCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> AddSubCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> EditSubCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> DeleteSubCmd { get; }

    //server add (routed to MainWindowViewModel through AppEvents)
    public ReactiveCommand<EConfigType, RxVoid> AddServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AetherKeysCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaScanCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaImageCmd { get; }

    #endregion Menu

    #region Init

    public ProfilesViewModel() : this(null) { }

    internal ProfilesViewModel(Func<bool>? desktopReloadIdle)
    {
        _desktopReloadIdle = desktopReloadIdle;
        _config = ConfigTextHandler.Config;

        #region WhenAnyValue && ReactiveCommand

        var canEditRemove = this.WhenAnyValue(
           x => x.SelectedProfile,
           selectedSource => selectedSource != null && !selectedSource.IndexId.IsNullOrEmpty());

        this.WhenAnyValue(x => x.SelectedProfile).Subscribe(row =>
        {
            if (!_applyingProjection && row?.IndexId is { Length: > 0 } id && _byId.ContainsKey(id))
                _selectionByGroup[_loadedGroup] = id;
        });

        this.WhenAnyValue(x => x.SelectedSub)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty() && _config.SubIndexId != y.Id)
            .SubscribeAsync(async _ => await SubSelectedChangedAsync());
        this.WhenAnyValue(x => x.SelectedMoveToGroup)
            .Where(y => y != null && !y.Remarks.IsNullOrEmpty())
            .SubscribeAsync(async _ => await MoveToGroup());

        this.WhenAnyValue(x => x.ServerFilter)
            .Where(y => y != null && _serverFilter != y)
            .Subscribe(value => _ = ServerFilterChanged(value));

        //servers delete
        EditServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditServerAsync();
        }, canEditRemove);
        RemoveServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveServerAsync();
        }, canEditRemove);
        RemoveDuplicateServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveDuplicateServer();
        });
        RemoveInsecureServerCmd = ReactiveCommand.CreateFromTask(RemoveInsecureServers);
        CopyServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await CopyServer();
        }, canEditRemove);
        SetDefaultServerCmd = ReactiveCommand.CreateFromTask(SetDefaultServer, canEditRemove);
        ConnectDesktopProfileCmd = ReactiveCommand.CreateFromTask(
            () => ConnectDesktopProfileAsync(SelectedProfile?.IndexId), canEditRemove);
        ShareServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ShareServerAsync();
        }, canEditRemove);
        GenGroupAllServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await GenGroupAllServer();
        }, canEditRemove);
        GenGroupRegionServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await GenGroupRegionServer();
        }, canEditRemove);

        //servers move
        MoveTopCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Top);
        }, canEditRemove);
        MoveUpCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Up);
        }, canEditRemove);
        MoveDownCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Down);
        }, canEditRemove);
        MoveBottomCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await MoveServer(EMove.Bottom);
        }, canEditRemove);
        MoveToGroupCmd = ReactiveCommand.CreateFromTask<SubItem>(async sub =>
        {
            SelectedMoveToGroup = sub;
        });

        //servers ping
        FastRealPingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.FastRealping);
        });
        MixedTestServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Mixedtest);
        });
        TcpingServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Tcping);
        }, canEditRemove);
        RealPingServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Realping);
        }, canEditRemove);
        UdpTestServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.UdpTest);
        }, canEditRemove);
        SpeedServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ServerSpeedtest(ESpeedActionType.Speedtest);
        }, canEditRemove);
        SortServerResultCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SortServer(nameof(EServerColName.DelayVal));
        });
        RemoveInvalidServerResultCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RemoveInvalidServerResult();
        });
        //servers export
        Export2ClientConfigCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ClientConfigAsync(false);
        }, canEditRemove);
        Export2ClientConfigClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ClientConfigAsync(true);
        }, canEditRemove);
        Export2ShareUrlCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ShareUrlAsync(false);
        }, canEditRemove);
        Export2ShareUrlBase64Cmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2ShareUrlAsync(true);
        }, canEditRemove);
        Export2InnerUriCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Export2InnerUrlAsync();
        }, canEditRemove);

        //Subscription
        AddSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditSubAsync(true);
        });
        EditSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await EditSubAsync(false);
        });
        DeleteSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await DeleteSubAsync();
        });

        //server add: the dialogs belong to MainWindowViewModel, so publish the request and let it own them
        AddServerCmd = ReactiveCommand.CreateFromTask<EConfigType>(async configType =>
        {
            AppEvents.AddServerRequested.Publish(configType);
            await Task.CompletedTask;
        });
        AetherKeysCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            AppEvents.AetherKeysRequested.Publish();
            await Task.CompletedTask;
        });
        AddServerViaClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            AppEvents.AddServerViaClipboardRequested.Publish();
            await Task.CompletedTask;
        });
        AddServerViaScanCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            AppEvents.AddServerViaScanRequested.Publish();
            await Task.CompletedTask;
        });
        AddServerViaImageCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            AppEvents.AddServerViaImageRequested.Publish();
            await Task.CompletedTask;
        });

        #endregion WhenAnyValue && ReactiveCommand

        #region AppEvents

        AppEvents.AppExitRequested.AsObservable().Subscribe(_ =>
        {
            Interlocked.Exchange(ref _libraryProjectionClosed, 1);
            _libraryProjectionWorker.CancelPending(close: true);
        });

        AppEvents.DispatcherStatisticsRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async result => await UpdateStatistics(result));

        #endregion AppEvents

        _ = Init();
    }

    private async Task Init()
    {
        SelectedProfile = new();
        SelectedSub = new();
        SelectedMoveToGroup = new();

        await RefreshSubscriptions();
        //await RefreshServers();
    }

    #endregion Init

    #region Actions

    private void Reload()
    {
        ReloadRequested.Publish();
    }

    public async Task SetSpeedTestResult(SpeedTestResult result)
    {
        if (result.IndexId.IsNullOrEmpty())
        {
            NoticeManager.Instance.SendMessageEx(result.Delay);
            NoticeManager.Instance.Enqueue(result.Delay);
            return;
        }
        if (!ProfileExManager.Instance.Probes.IsCurrent(result.IndexId!, result.Generation)
            || !_byId.TryGetValue(result.IndexId!, out var item))
        {
            return;
        }

        if (result.Delay.IsNotEmpty())
        {
            item.Latency = result.Latency ?? ProfileLatency.FromMeasurement(result.Delay.ToInt());
            item.Delay = item.Latency.StorageValue;
            item.DelayVal = item.Latency.State == LatencyState.Unknown ? string.Empty : result.Delay!;

        }
        if (result.Speed.IsNotEmpty())
        {
            item.SpeedVal = result.Speed ?? string.Empty;
        }
        if (result.IpInfo.IsNotEmpty())
        {
            item.IpInfo = result.IpInfo ?? string.Empty;
        }
        await Task.CompletedTask;
    }

    public async Task UpdateStatistics(ServerSpeedItem update)
    {
        if (!_config.GuiItem.EnableStatistics
            || (update.ProxyUp + update.ProxyDown) <= 0
            || DateTime.Now.Second % 3 != 0)
        {
            return;
        }

        try
        {
            if (_byId.TryGetValue(update.IndexId, out var item))
            {
                item.TodayDown = Utils.HumanFy(update.TodayDown);
                item.TodayUp = Utils.HumanFy(update.TodayUp);
                item.TotalDown = Utils.HumanFy(update.TotalDown);
                item.TotalUp = Utils.HumanFy(update.TotalUp);
            }
        }
        catch
        {
        }
        await Task.CompletedTask;
    }

    #endregion Actions

    #region Servers && Groups

    private async Task SubSelectedChangedAsync()
    {
        _config.SubIndexId = SelectedSub?.Id;
        _libraryProjectionWorker.CancelPending();
        if (_presentedGroup is not null && !string.Equals(_presentedGroup, _config.SubIndexId ?? string.Empty, StringComparison.Ordinal))
            LibraryLoad = default; // previous group's rows must never look like the destination's rows
        else if (_presentedGroup is not null && LibraryLoad.Stage == LocalFetchStage.Preparing)
            LibraryLoad = new(LocalFetchStage.Ready, true);

        await RefreshServers();

        await ProfilesFocusInteraction.HandleSafe(RxVoid.Default);
    }

    public void ApplySearchImmediately()
    {
        _filterVersion++;
        _serverFilter = ServerFilter ?? string.Empty;
        ApplyProjection();
    }

    private async Task ServerFilterChanged(string? value)
    {
        _serverFilter = value ?? string.Empty;
        _libraryProjectionWorker.CancelPending();
        var version = ++_filterVersion;
        await Task.Delay(140);
        if (version == _filterVersion) ApplyProjection();
    }

    public Task RefreshServers()
    {
        RefreshServersRequested.Publish();
        return Task.CompletedTask;
    }

    public async Task RefreshServersBiz()
    {
        var version = ++_refreshVersion;
        var group = _config.SubIndexId ?? string.Empty;
        bool Current() => version == _refreshVersion && group == (_config.SubIndexId ?? string.Empty);
        var hasSnapshot = group == _presentedGroup;
        _pendingLibraryPublication = null;
        LibraryLoad = LocalFetchState.Reading(hasSnapshot);

        try
        {
            var rows = await GetProfileItemsEx(group, string.Empty, Current);
            if (!Current()) return;
            if (rows is null) throw new InvalidOperationException("Unable to read the local configuration list.");

            _loadedGroup = group;
            _source = rows;
            this.RaisePropertyChanged(nameof(LibraryCount));
            _byId = rows.ToDictionary(r => r.IndexId, StringComparer.Ordinal);
            foreach (var row in rows)
            {
                row.SearchKey = ProfileSearchText.Fold($"{row.Remarks} {row.Address} {row.Port} {row.ConfigType} {row.SubRemarks} {row.Network}");
                // A probe may have completed while the projection awaited group metadata.
                row.Latency = ProfileExManager.Instance.Probes.Read(row.IndexId, row.Delay);
                row.Delay = row.Latency.StorageValue;
                row.DelayVal = DisplaySample(row.Latency);
            }
            if (_pendingSelectIndexId is { Length: > 0 } pending)
            {
                _selectionByGroup[group] = pending;
                _pendingSelectIndexId = null;
            }

            _pendingLibraryPublication = (version, group, rows, hasSnapshot);
            await ApplyProjectionAsync();
        }
        catch (OperationCanceledException)
        {
            if (Current())
            {
                _pendingLibraryPublication = null;
                LibraryLoad = new(LocalFetchStage.Cancelled, hasSnapshot);
            }
        }
        catch (Exception error)
        {
            if (!Current()) return;
            _pendingLibraryPublication = null;
            LibraryLoad = new(LocalFetchStage.Failed, hasSnapshot);
            Logging.SaveLog(nameof(RefreshServersBiz), error);
        }
    }

    partial void OnLibraryProjectionPublished(List<ProfileItemModel> source) => CompleteLibraryProjection(source);
    partial void OnLibraryProjectionFailed(List<ProfileItemModel> source, Exception error) => FailLibraryProjection(source, error);

    private void CompleteLibraryProjection(List<ProfileItemModel> published)
    {
        if (_pendingLibraryPublication is not { } expected ||
            expected.Revision != _refreshVersion ||
            expected.Group != (_config.SubIndexId ?? string.Empty) ||
            !ReferenceEquals(expected.Rows, published)) return;
        _pendingLibraryPublication = null;
        _presentedGroup = expected.Group;
        LibraryLoad = new(LocalFetchStage.Ready, true);
        _ = DispatcherRefreshServersBizInteraction.HandleSafe(RxVoid.Default);
    }

    private void FailLibraryProjection(List<ProfileItemModel> source, Exception error)
    {
        if (_pendingLibraryPublication is not { } expected ||
            expected.Revision != _refreshVersion ||
            expected.Group != (_config.SubIndexId ?? string.Empty) ||
            !ReferenceEquals(expected.Rows, source)) return;
        _pendingLibraryPublication = null;
        LibraryLoad = new(LocalFetchStage.Failed, expected.HasSnapshot);
        Logging.SaveLog(nameof(RefreshServersBiz), error);
    }

    private static string DisplaySample(ProfileLatency sample) => sample.State switch
    {
        LatencyState.Success or LatencyState.Timeout => sample.StorageValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
        LatencyState.Pending => ResUI.Speedtesting,
        LatencyState.Unavailable or LatencyState.Cancelled => ResUI.SpeedtestingSkip,
        LatencyState.Error => ResUI.OperationFailed,
        _ => string.Empty
    };

    private sealed record LibraryProjectionWork(long Version, string Group, List<ProfileItemModel> Source,
        LibraryProjectionItem<ProfileItemModel>[] Snapshot, string[] Tokens, bool Reachable, string Order,
        StringComparer NameComparer);

    private long _libraryProjectionVersion;
    private int _libraryProjectionClosed;
    private List<ProfileItemModel>? _lastProjectedLibrarySource;

    // Optional per-page loading handshake. The source identity is the one actually published on the UI owner.
    partial void OnLibraryProjectionPublished(List<ProfileItemModel> source);
    partial void OnLibraryProjectionFailed(List<ProfileItemModel> source, Exception error);

    private readonly LatestLibraryProjection<LibraryProjectionWork, List<ProfileItemModel>> _libraryProjectionWorker = new(
        (work, token) => LibraryProjection.Build(work.Snapshot, work.Tokens, work.Reachable, work.Order, work.NameComparer, token),
        action => RxSchedulers.MainThreadScheduler.Schedule(action),
        error => Logging.SaveLog(nameof(ApplyProjectionAsync), error));

    private void ApplyProjection() => _ = ApplyProjectionAsync();

    private Task ApplyProjectionAsync()
    {
        if (Volatile.Read(ref _libraryProjectionClosed) != 0) return Task.CompletedTask;
        var version = Interlocked.Increment(ref _libraryProjectionVersion);
        var tokens = ProfileSearchText.Tokens(_serverFilter);
        var source = _source;
        var group = _loadedGroup;
        if (!string.Equals(group, _config.SubIndexId ?? string.Empty, StringComparison.Ordinal))
        {
            _libraryProjectionWorker.CancelPending();
            return Task.CompletedTask;
        }
        var reachable = _reachableOnly;
        var order = _order;
        var filtered = tokens.Length > 0 || reachable;
        var manual = order is not ("latencyAsc" or "latencyDesc" or "nameAsc" or "nameDesc");

        if (!filtered && manual)
        {
            _libraryProjectionWorker.CancelPending();
            // Already in manual order; don't allocate a second full row list just to compare or publish.
            CommitLibraryProjection(source, filtered, source);
            return Task.CompletedTask;
        }

        var nameComparer = StringComparer.CurrentCultureIgnoreCase;
        if (source.Count < LibraryProjection.BackgroundThreshold || _desktopReloadIdle is null)
        {
            _libraryProjectionWorker.CancelPending();
            // Small projections complete immediately without a thread-pool hop.
            var visible = source.Where(r => (!reachable || r.Latency.Valid) && ProfileSearchText.Matches(r.SearchKey, tokens));
            visible = order switch
            {
                "latencyAsc" or "latencyDesc" => ProfileLatency.Order(visible, r => r.Latency, r => r.Sort, r => r.IndexId, order == "latencyAsc"),
                "nameAsc" => visible.OrderBy(r => r.Remarks, nameComparer).ThenBy(r => r.IndexId, StringComparer.Ordinal),
                "nameDesc" => visible.OrderByDescending(r => r.Remarks, nameComparer).ThenBy(r => r.IndexId, StringComparer.Ordinal),
                _ => visible
            };
            CommitLibraryProjection(visible.ToList(), filtered, source);
            return Task.CompletedTask;
        }

        // A short owner-thread copy locks a consistent set of latency/sort/search data. The expensive
        // filtering and comparisons run off thread; no worker property reads or per-row dispatch.
        var snapshot = new LibraryProjectionItem<ProfileItemModel>[source.Count];
        for (var i = 0; i < snapshot.Length; i++)
        {
            var row = source[i];
            snapshot[i] = new(row, row.IndexId, row.Remarks, row.SearchKey, row.Sort, row.Latency);
        }

        return _libraryProjectionWorker.Submit(new(version, group, source, snapshot, tokens, reachable, order, nameComparer),
            (work, rows) =>
            {
                if (IsCurrentLibraryProjection(work))
                    CommitLibraryProjection(rows, work.Tokens.Length > 0 || work.Reachable, work.Source);
            },
            (work, error) =>
            {
                if (IsCurrentLibraryProjection(work))
                    OnLibraryProjectionFailed(work.Source, error);
            });
    }

    private bool IsCurrentLibraryProjection(LibraryProjectionWork work)
        => Volatile.Read(ref _libraryProjectionClosed) == 0
            && work.Version == Volatile.Read(ref _libraryProjectionVersion) && ReferenceEquals(work.Source, _source)
            && string.Equals(work.Group, _loadedGroup, StringComparison.Ordinal)
            && string.Equals(work.Group, _config.SubIndexId ?? string.Empty, StringComparison.Ordinal)
            && string.Equals(work.Order, _order, StringComparison.Ordinal) && work.Reachable == _reachableOnly
            && work.Tokens.SequenceEqual(ProfileSearchText.Tokens(_serverFilter), StringComparer.Ordinal);

    private void CommitLibraryProjection(IReadOnlyList<ProfileItemModel> rows, bool filtered, List<ProfileItemModel> source)
    {
        var remembered = _selectionByGroup.GetValueOrDefault(_loadedGroup);
        var selected = ProfileSelectionIdentity.Select(rows, r => r.IndexId, remembered, _config.IndexId, filtered);
        if (!filtered && selected != null) _selectionByGroup[_loadedGroup] = selected.IndexId;

        _applyingProjection = true;
        try
        {
            // Preserve row objects over searches/sorts, and avoid an expensive Reset for unchanged order.
            var reset = !ProfileItems.SequenceEqual(rows);
            var previousIds = reset && SelectedProfiles is { Count: > 1 } ? SelectedProfiles.Select(r => r.IndexId).ToHashSet(StringComparer.Ordinal) : null;
            if (reset)
            {
                SelectedProfile = null!;
                ProfileItems.ReplaceRange(rows);
            }
            SelectedProfile = selected!;
            if (reset || selected == null)
            {
                var restored = previousIds == null ? new List<ProfileItemModel>() : rows.Where(r => previousIds.Contains(r.IndexId)).ToList();
                if (selected != null && !restored.Contains(selected)) restored.Insert(0, selected);
                SelectedProfiles = restored;
                RestoreLibraryMultiselection?.Invoke(restored);
            }
        }
        finally { _applyingProjection = false; }

        if (Volatile.Read(ref _libraryProjectionClosed) == 0 && ReferenceEquals(source, _source))
        {
            _lastProjectedLibrarySource = source;
            OnLibraryProjectionPublished(source);
        }
    }

    public async Task RefreshSubscriptions()
    {
        var subItems = await ConfigDbQuery.SubItems();
        subItems.Insert(0, new SubItem { Remarks = ResUI.AllGroupServers });

        SubItems.ReplaceRange(subItems);

        SelectedSub = (_config.SubIndexId.IsNotEmpty()
                        ? subItems.FirstOrDefault(t => t.Id == _config.SubIndexId)
                        : null) ?? subItems.FirstOrDefault();
    }

    public async Task AdjustMainLvColWidth()
    {
        await AdjustMainLvColWidthInteraction.HandleSafe(RxVoid.Default);
    }

    private async Task<List<ProfileItemModel>?> GetProfileItemsEx(string subid, string filter, Func<bool> stillCurrent)
    {
        var lstModel = DesktopConnectionPolicy.UseExplicitConnect
            ? await ConfigDbQuery.ProfileModelsForDesktop(subid, filter)
            : await ConfigDbQuery.ProfileModels(subid, filter);
        if (lstModel is null || !stillCurrent()) return null;

        await ConfigTextHandler.SetDefaultServer(lstModel);
        if (!stillCurrent()) return null;

        var lstServerStat = (_config.GuiItem.EnableStatistics ? StatisticsManager.Instance.ServerStat : null) ?? [];
        var lstProfileExs = await ProfileExManager.Instance.GetProfileExs();
        if (!stillCurrent()) return null;
        lstModel = (from t in lstModel
                    join t2 in lstServerStat on t.IndexId equals t2.IndexId into t2b
                    from t22 in t2b.DefaultIfEmpty()
                    join t3 in lstProfileExs on t.IndexId equals t3.IndexId into t3b
                    from t33 in t3b.DefaultIfEmpty()
                    select new ProfileItemModel
                    {
                        IndexId = t.IndexId,
                        ConfigType = t.ConfigType,
                        Remarks = t.Remarks,
                        Address = t.Address,
                        Port = t.Port,
                        //Security = t.Security,
                        Network = t.Network,
                        StreamSecurity = t.StreamSecurity,
                        Subid = t.Subid,
                        SubRemarks = t.SubRemarks,
                        IsActive = t.IndexId == _config.IndexId,
                        Sort = t33?.Sort ?? 0,
                        Delay = t33?.Delay ?? 0,
                        Speed = t33?.Speed ?? 0,
                        DelayVal = t33?.Delay != 0 ? $"{t33?.Delay}" : string.Empty,
                        SpeedVal = t33?.Speed > 0 ? $"{t33?.Speed}" : t33?.Message ?? string.Empty,
                        IpInfo = t33?.IpInfo ?? string.Empty,
                        TodayDown = t22 == null ? "" : Utils.HumanFy(t22.TodayDown),
                        TodayUp = t22 == null ? "" : Utils.HumanFy(t22.TodayUp),
                        TotalDown = t22 == null ? "" : Utils.HumanFy(t22.TotalDown),
                        TotalUp = t22 == null ? "" : Utils.HumanFy(t22.TotalUp)
                    }).OrderBy(t => t.Sort).ToList();

        // PattN: an Aether row names its tunnel from the outside in, with the WARP protocol as the editor names it, in
        // the Network column (design 3.8, PattNG serverProtocolDescription); its profiles are read in one batch.
        var aetherRows = lstModel.Where(t => t.ConfigType == EConfigType.Aether).ToList();
        if (aetherRows.Count > 0)
        {
            var aetherProfiles = await ConfigDbQuery.GetProfileItemsByIndexIdsAsMap(aetherRows.Select(t => t.IndexId));
            if (!stillCurrent()) return null;
            foreach (var row in aetherRows)
            {
                if (aetherProfiles.TryGetValue(row.IndexId, out var profile))
                {
                    row.Network = AetherCore.Of(profile, AetherPorts.DefaultListenPort).PathLabel(AetherLabels.ProtocolLabel);
                }
            }
        }

        return lstModel;
    }

    #endregion Servers && Groups

    #region Add Servers

    private async Task<List<ProfileItem>?> GetProfileItems()
    {
        if (SelectedProfiles == null || SelectedProfiles.Count == 0) return null;
        // A display row is intentionally a lossy projection. Never reconstruct an editable/exportable
        // configuration from it; retrieve the authoritative records, including protocol extras.
        return await ConfigDbQuery.GetProfileItemsOrderedByIndexIds(SelectedProfiles.OrderBy(r => r.Sort)
            .Select(r => r.IndexId).ToArray());
    }

    public async Task EditServerAsync()
    {
        if (string.IsNullOrEmpty(SelectedProfile?.IndexId))
        {
            return;
        }
        var item = await ConfigDbQuery.GetProfileItem(SelectedProfile.IndexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer, NoticeKind.Warning);
            return;
        }
        var eConfigType = item.ConfigType;

        bool? ret = false;
        if (eConfigType is EConfigType.Custom or EConfigType.Outbound)
        {
            var addServer2ViewModel = new AddServer2ViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addServer2ViewModel);
        }
        else if (eConfigType.IsGroupType())
        {
            var addGroupServerViewModel = new AddGroupServerViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addGroupServerViewModel);
        }
        // PattN: an Aether profile opens its own editor (design 3.1)
        else if (eConfigType == EConfigType.Aether)
        {
            var addServerAetherViewModel = new AddServerAetherViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addServerAetherViewModel);
        }
        else
        {
            var addServerViewModel = new AddServerViewModel(item);
            ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(addServerViewModel);
        }
        if (ret == true)
        {
            await RefreshServers();
            if (item.IndexId == _config.IndexId)
            {
                Reload();
            }
        }
    }

    public async Task RemoveServerAsync()
    {
        var lstSelected = await GetProfileItems();
        if (lstSelected == null)
        {
            return;
        }
        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }
        var exists = lstSelected.Exists(t => t.IndexId == _config.IndexId);

        await ConfigDbHandler.RemoveServers(lstSelected);
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess, NoticeKind.Success);
        if (lstSelected.Count == ProfileItems.Count)
        {
            ProfileItems.Clear();
        }
        await RefreshServers();
        if (exists)
        {
            Reload();
        }
    }

    private async Task RemoveDuplicateServer()
    {
        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }

        var tuple = await ConfigDbHandler.DedupServerList(_config.SubIndexId);
        if (tuple.Item1 > 0 || tuple.Item2 > 0)
        {
            await RefreshServers();
            Reload();
        }
        NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveDuplicateServerResult, tuple.Item1, tuple.Item2));
    }

    private async Task RemoveInsecureServers()
    {
        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }

        var count = await ConfigDbHandler.RemoveInsecureServers(_config.SubIndexId);

        if (count > 0)
        {
            await RefreshServers();
        }
        NoticeManager.Instance.SendMessageAndEnqueue(string.Format(ResUI.MsgRemoveInsecureServerResult, count));
    }

    private async Task CopyServer()
    {
        var lstSelected = await GetProfileItems();
        if (lstSelected == null)
        {
            return;
        }
        if (await ConfigDbHandler.CopyServer(lstSelected) == 0)
        {
            await RefreshServers();
            NoticeManager.Instance.Enqueue(ResUI.OperationSuccess, NoticeKind.Success);
        }
    }

    public async Task SetDefaultServer()
    {
        if (string.IsNullOrEmpty(SelectedProfile?.IndexId))
        {
            return;
        }
        await SetDefaultServer(SelectedProfile.IndexId);
    }

    private readonly SemaphoreSlim _desktopChoiceGate = new(1, 1);
    private readonly Func<bool>? _desktopReloadIdle;
    private int _desktopSelectionRevision;
    private int _explicitDesktopChoiceInFlight;

    private bool CanSetNextDesktopProfile()
        => Volatile.Read(ref _explicitDesktopChoiceInFlight) == 0 && _desktopReloadIdle?.Invoke() != false &&
            CoreManager.Instance.ReadDesktopCore() is { IsInitialized: true, IsRunning: false, Operation: DesktopCoreOperation.Idle };

    // Passive user selection (pointer, arrows, Enter, double-click, or Choose). Never starts a
    // core, enables a system proxy, or changes the profile of a running session.
    public async Task SelectDesktopProfileAsync(string? indexId)
    {
        if (string.IsNullOrWhiteSpace(indexId) || !CanSetNextDesktopProfile()) return;
        var revision = Interlocked.Increment(ref _desktopSelectionRevision);
        await _desktopChoiceGate.WaitAsync();
        try
        {
            if (revision != Volatile.Read(ref _desktopSelectionRevision) || !CanSetNextDesktopProfile() || indexId == _config.IndexId) return;
            if (await ConfigDbQuery.GetProfileItem(indexId) is null) return;
            if (revision != Volatile.Read(ref _desktopSelectionRevision) || !CanSetNextDesktopProfile()) return;
            if (await ConfigTextHandler.SetDefaultServerIndex(indexId) == 0) await RefreshServers();
        }
        finally { _desktopChoiceGate.Release(); }
    }

    // Only controls actually labelled Connect may call this path. Carry the exact requested
    // profile across the dispatcher hop; a later passive selection cannot redirect this request.
    public async Task ConnectDesktopProfileAsync(string? indexId)
    {
        if (!DesktopConnectionPolicy.UseExplicitConnect || string.IsNullOrWhiteSpace(indexId) ||
            _desktopReloadIdle?.Invoke() == false || Interlocked.Exchange(ref _explicitDesktopChoiceInFlight, 1) != 0) return;
        Interlocked.Increment(ref _desktopSelectionRevision);
        try
        {
            await _desktopChoiceGate.WaitAsync();
            try
            {
                var core = CoreManager.Instance.ReadDesktopCore();
                if (_desktopReloadIdle?.Invoke() == false || (core.IsRunning && core.ProfileId == indexId)) return;
                if (indexId != _config.IndexId && !await PersistProfileChoiceAsync(indexId, _desktopReloadIdle)) return;
                // Do not release the choice between the UI request and core validation; the
                // verified-running identity must still match the persisted selected profile.
                await ConnectDesktopProfileInteraction.HandleSafe(indexId);
            }
            finally { _desktopChoiceGate.Release(); }
        }
        finally { Volatile.Write(ref _explicitDesktopChoiceInFlight, 0); }
    }

    public async Task SetDefaultServer(string? indexId)
    {
        if (DesktopConnectionPolicy.UseExplicitConnect)
        {
            await SelectDesktopProfileAsync(indexId);
            return;
        }

        // Unchanged legacy WPF behavior: its "Set as active" command also reloads.
        if (string.IsNullOrEmpty(indexId) || indexId == _config.IndexId) return;
        if (await PersistProfileChoiceAsync(indexId)) Reload();
    }

    private async Task<bool> PersistProfileChoiceAsync(string indexId, Func<bool>? canPersist = null)
    {
        if (await ConfigDbQuery.GetProfileItem(indexId) is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer, NoticeKind.Warning);
            return false;
        }

        if (canPersist?.Invoke() == false || await ConfigTextHandler.SetDefaultServerIndex(indexId) != 0) return false;
        await RefreshServers();
        return true;
    }

    public async Task ShareServerAsync()
    {
        var item = await ConfigDbQuery.GetProfileItem(SelectedProfile.IndexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer, NoticeKind.Warning);
            return;
        }
        var url = FmtHandler.GetShareUri(item);
        if (url.IsNullOrEmpty())
        {
            return;
        }

        await ShareServerInteraction.HandleSafe(url);
    }

    private async Task GenGroupAllServer()
    {
        var ret = await ConfigDbHandler.AddGroupAllServer(SelectedSub);
        if (ret.Success != true)
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed, NoticeKind.Error);
            return;
        }
        _pendingSelectIndexId = ret.Data?.ToString();
        await RefreshServers();
    }

    private async Task GenGroupRegionServer()
    {
        var ret = await ConfigDbHandler.AddGroupRegionServer(SelectedSub);
        if (ret.Success != true)
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed, NoticeKind.Error);
            return;
        }
        var indexIdList = ret.Data as List<string>;
        _pendingSelectIndexId = indexIdList?.FirstOrDefault();
        await RefreshServers();
    }

    public async Task SortServer(string colName)
    {
        if (colName.IsNullOrEmpty())
        {
            return;
        }

        _dicHeaderSort.TryAdd(colName, true);
        _dicHeaderSort.TryGetValue(colName, out var asc);
        if (colName is nameof(EServerColName.DelayVal) or nameof(EServerColName.Remarks))
        {
            _dicHeaderSort[colName] = !asc;
            await ApplyLibraryOrderAsync((colName == nameof(EServerColName.DelayVal) ? "latency" : "name") + (asc ? "Asc" : "Desc"));
            return;
        }
        _order = "manual";
        this.RaisePropertyChanged(nameof(LibraryOrder));
        if (await ConfigDbHandler.SortServers(_config.SubIndexId, colName, asc) != 0)
        {
            return;
        }
        _dicHeaderSort[colName] = !asc;
        await RefreshServers();
    }

    public async Task RemoveInvalidServerResult()
    {
        var count = await ConfigDbHandler.RemoveInvalidServerResult(_config.SubIndexId);
        await RefreshServers();
        NoticeManager.Instance.Enqueue(string.Format(ResUI.RemoveInvalidServerResultTip, count));
    }

    //move server
    private async Task MoveToGroup()
    {
        var lstSelected = await GetProfileItems();
        if (lstSelected == null)
        {
            return;
        }

        await ConfigDbHandler.MoveToGroup(lstSelected, SelectedMoveToGroup.Id);
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess, NoticeKind.Success);

        await RefreshServers();
        SelectedMoveToGroup = null;
        SelectedMoveToGroup = new();
    }

    public async Task MoveServer(EMove eMove)
    {
        var lstProfile = ProfileItems?.Select(t => t.IndexId).ToList() ?? [];
        var index = lstProfile.IndexOf(SelectedProfile.IndexId);
        if (index < 0)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer, NoticeKind.Warning);
            return;
        }

        if (await ConfigDbHandler.MoveServer(lstProfile, index, eMove) == 0)
        {
            await RefreshServers();
        }
    }

    public async Task MoveServerTo(int startIndex, ProfileItemModel targetItem)
    {
        var targetIndex = ProfileItems.IndexOf(targetItem);
        if (startIndex >= 0 && targetIndex >= 0 && startIndex != targetIndex)
        {
            var lstProfile = ProfileItems?.Select(t => t.IndexId).ToList() ?? [];
            if (await ConfigDbHandler.MoveServer(lstProfile, startIndex, EMove.Position, targetIndex) == 0)
            {
                await RefreshServers();
            }
        }
    }

    public async Task MoveServersTo(
        IReadOnlyList<int> sourceIndices,
        int insertIndex)
    {
        if (sourceIndices.Count == 0 ||
            insertIndex < 0 ||
            insertIndex > ProfileItems.Count)
        {
            return;
        }

        var orderedProfileIds = ProfileItems
            .Select(item => item.IndexId)
            .ToList();

        var result = await ConfigDbHandler.MoveServersTo(
            orderedProfileIds,
            sourceIndices,
            insertIndex);

        if (result == 0)
        {
            await RefreshServers();
        }
    }

    public async Task ServerSpeedtest(ESpeedActionType actionType)
    {
        List<ProfileItem>? lstSelected;
        if (actionType is ESpeedActionType.Mixedtest or ESpeedActionType.FastRealping)
        {
            if (actionType == ESpeedActionType.FastRealping)
            {
                actionType = ESpeedActionType.Realping;
            }

            lstSelected = await ConfigDbQuery.GetProfileItemsOrderedByIndexIds(ProfileItems.Select(t => t.IndexId).ToArray());
        }
        else
        {
            lstSelected = await GetProfileItems();
        }

        if (lstSelected is null || lstSelected.Count <= 0)
        {
            return;
        }

        _speedtestService ??= new SpeedtestService(_config, async (SpeedTestResult result) =>
        {
            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                _ = SetSpeedTestResult(result);
            });
            await Task.CompletedTask;
        });
        await _speedtestService.RunLoop(actionType, lstSelected);
        if (_order.StartsWith("latency", StringComparison.Ordinal) || _reachableOnly)
        {
            // Reapply once per batch, never after every individual result.
            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                foreach (var row in _source)
                    row.Latency = ProfileExManager.Instance.Probes.Read(row.IndexId, row.Delay);
                ApplyProjection();
            });
        }
    }

    public void ServerSpeedtestStop()
    {
        _speedtestService?.ExitLoop();
    }

    private async Task Export2ClientConfigAsync(bool blClipboard)
    {
        var item = await ConfigDbQuery.GetProfileItem(SelectedProfile.IndexId);
        if (item is null)
        {
            NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer, NoticeKind.Warning);
            return;
        }

        var (context, validatorResult) = await CoreConfigContextBuilder.Build(_config, item);
        if (NoticeManager.Instance.NotifyValidatorResult(validatorResult) && !validatorResult.Success)
        {
            return;
        }

        if (blClipboard)
        {
            var result = await CoreConfigHandler.GenerateClientConfig(context, null);
            if (result.Success != true)
            {
                NoticeManager.Instance.Enqueue(result.Msg);
            }
            else
            {
                await SetClipboardDataInteraction.HandleSafe((string)result.Data);
                NoticeManager.Instance.SendMessage(ResUI.OperationSuccess);
            }
        }
        else
        {
            await SaveFileDialogInteraction.HandleSafe(item);
        }
    }

    public async Task Export2ClientConfigResult(string fileName, ProfileItem item)
    {
        if (fileName.IsNullOrEmpty())
        {
            return;
        }
        var (context, validatorResult) = await CoreConfigContextBuilder.Build(_config, item);
        if (NoticeManager.Instance.NotifyValidatorResult(validatorResult) && !validatorResult.Success)
        {
            return;
        }
        var result = await CoreConfigHandler.GenerateClientConfig(context, fileName);
        if (result.Success != true)
        {
            NoticeManager.Instance.Enqueue(result.Msg);
        }
        else
        {
            NoticeManager.Instance.SendMessageAndEnqueue(string.Format(ResUI.SaveClientConfigurationIn, fileName));
        }
    }

    public async Task Export2ShareUrlAsync(bool blEncode)
    {
        var lstSelected = await GetProfileItems();
        if (lstSelected == null)
        {
            return;
        }

        StringBuilder sb = new();
        foreach (var it in lstSelected)
        {
            var url = FmtHandler.GetShareUri(it);
            if (url.IsNullOrEmpty())
            {
                continue;
            }
            sb.Append(url);
            sb.AppendLine();
        }
        if (sb.Length > 0)
        {
            if (blEncode)
            {
                await SetClipboardDataInteraction.HandleSafe(Utils.Base64Encode(sb.ToString()));
            }
            else
            {
                await SetClipboardDataInteraction.HandleSafe(sb.ToString());
            }
            NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
        }
    }

    public async Task Export2InnerUrlAsync()
    {
        var lstSelected = await GetProfileItems();
        if (lstSelected == null)
        {
            return;
        }

        var result = string.Empty;

        await Task.Run(() =>
        {
            result = InnerFmt.ToUri(lstSelected);
        });

        if (!result.IsNullOrEmpty())
        {
            await SetClipboardDataInteraction.HandleSafe(result);
            NoticeManager.Instance.SendMessage(ResUI.BatchExportURLSuccessfully);
        }
        else
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed, NoticeKind.Error);
        }
    }

    #endregion Add Servers

    #region Subscription

    public async Task AddSubAsync()
    {
        await EditSubAsync(true);
    }

    private async Task EditSubAsync(bool blNew)
    {
        SubItem item;
        if (blNew)
        {
            item = new();
        }
        else
        {
            item = await ConfigDbQuery.GetSubItem(_config.SubIndexId);
            if (item is null)
            {
                return;
            }
        }
        var subEditViewModel = new SubEditViewModel(item);
        if (await AppManager.Instance.WindowDialog.ShowDialogAsync(subEditViewModel) == true)
        {
            await RefreshSubscriptions();
            await SubSelectedChangedAsync();
        }
    }

    private async Task DeleteSubAsync()
    {
        var item = await ConfigDbQuery.GetSubItem(_config.SubIndexId);
        if (item is null)
        {
            return;
        }

        if (await ShowYesNoInteraction.HandleSafe(ResUI.RemoveServer) == false)
        {
            return;
        }
        await ConfigDbHandler.DeleteSubItem(item.Id);

        await RefreshSubscriptions();
        await SubSelectedChangedAsync();
    }

    #endregion Subscription
}
