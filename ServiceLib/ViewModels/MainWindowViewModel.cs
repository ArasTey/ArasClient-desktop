namespace ServiceLib.ViewModels;

public partial class MainWindowViewModel : MyReactiveObject
{
    public Interaction<RxVoid, string?> ReadTextFromClipboardInteraction { get; } = new();
    public Interaction<RxVoid, byte[]?> ScanScreenInteraction { get; } = new();
    public Interaction<RxVoid, string?> BrowseImageFileInteraction { get; } = new();
    public Interaction<bool?, RxVoid> ShowHideWindowInteraction { get; } = new();

    public bool DesignMode { get; set; }

    public ProfilesViewModel ProfilesViewModel { get; }
    public MsgViewModel MsgViewModel { get; } = new();
    public ClashProxiesViewModel ClashProxiesViewModel { get; } = new();
    public ClashConnectionsViewModel ClashConnectionsViewModel { get; } = new();
    public CheckUpdateViewModel CheckUpdateViewModel { get; } = new();
    public BackupAndRestoreViewModel BackupAndRestoreViewModel { get; } = new();
    public SubscriptionWorkflowViewModel SubscriptionWorkflowViewModel { get; }
    public StatusBarViewModel StatusBarViewModel { get; } = StatusBarViewModel.Instance;

    #region Menu

    //servers
    public ReactiveCommand<RxVoid, RxVoid> AddVmessServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> AddVlessServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddShadowsocksServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddSocksServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddHttpServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddTrojanServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddHysteria2ServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddTuicServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddWireguardServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddAnytlsServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddNaiveServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddMasqueServerCmd { get; }

    // PattN: "Add Aether config manually" (design 3.5)
    public ReactiveCommand<RxVoid, RxVoid> AddAetherServerCmd { get; }

    // PattN: the WARP keys window, beside "Add Aether config manually" (design 3.4)
    public ReactiveCommand<RxVoid, RxVoid> AetherKeysCmd { get; }

    public ReactiveCommand<EConfigType, RxVoid> AddServerCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> AddCustomServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddCustomOutboundServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddPolicyGroupServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddProxyChainServerCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaClipboardCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaScanCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> AddServerViaImageCmd { get; }

    //Subscription
    public ReactiveCommand<RxVoid, RxVoid> AddSubCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubSettingCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> SubUpdateCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubUpdateViaProxyCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubGroupUpdateCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> SubGroupUpdateViaProxyCmd { get; }

    //Setting
    public ReactiveCommand<RxVoid, RxVoid> OptionSettingCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> RoutingSettingCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> DNSSettingCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> FullConfigTemplateCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> GlobalHotkeySettingCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RebootAsAdminCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> ClearServerStatisticsCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> OpenTheFileLocationCmd { get; }

    //Presets
    public ReactiveCommand<RxVoid, RxVoid> RegionalPresetDefaultCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> RegionalPresetRussiaCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> RegionalPresetIranCmd { get; }
    public ReactiveCommand<RxVoid, RxVoid> RegionalPresetChinaCmd { get; }

    public ReactiveCommand<RxVoid, RxVoid> ReloadCmd { get; }

    [Reactive]
    public partial bool BlReloadEnabled { get; set; }

    [Reactive]
    public partial bool ShowClashUI { get; set; }

    [Reactive]
    public partial int TabMainSelectedIndex { get; set; }

    [Reactive] public partial bool BlIsWindows { get; set; }

    [Reactive] public partial bool BlNewUpdate { get; set; }

    [Reactive] public partial EGirdOrientation MainGirdOrientation { get; set; }

    #endregion Menu

    #region Init

    public MainWindowViewModel()
    {
        _config = ConfigTextHandler.Config;
        BlIsWindows = Utils.IsWindows();
        MainGirdOrientation = _config.UiItem.MainGirdOrientation;
        // The reload gate is acquired before validation, when the engine is still stopped.
        // Its actual state closes the passive profile selection race during a home connect.
        ProfilesViewModel = new(() => _reloadSemaphore.CurrentCount != 0 && Volatile.Read(ref _desktopStopPending) == 0);
        SubscriptionWorkflowViewModel = new SubscriptionWorkflowViewModel(ProfilesViewModel);

        #region WhenAnyValue && ReactiveCommand

        //servers
        AddVmessServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.VMess);
        });
        AddVlessServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.VLESS);
        });
        AddShadowsocksServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Shadowsocks);
        });
        AddSocksServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.SOCKS);
        });
        AddHttpServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.HTTP);
        });
        AddTrojanServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Trojan);
        });
        AddHysteria2ServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Hysteria2);
        });
        AddTuicServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.TUIC);
        });
        AddWireguardServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.WireGuard);
        });
        AddAnytlsServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Anytls);
        });
        AddNaiveServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Naive);
        });
        AddMasqueServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.MASQUE);
        });
        // PattN: "Add Aether config manually" (design 3.5)
        AddAetherServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Aether);
        });
        // PattN: the WARP keys window, which preselects nothing (design 3.4)
        AetherKeysCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AppManager.Instance.WindowDialog.ShowDialogAsync(new AetherKeysViewModel());
        });
        AddServerCmd = ReactiveCommand.CreateFromTask<EConfigType>(async configType =>
        {
            await AddServerAsync(configType);
        });
        AddCustomServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Custom);
        });
        AddCustomOutboundServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.Outbound);
        });
        AddPolicyGroupServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.PolicyGroup);
        });
        AddProxyChainServerCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerAsync(EConfigType.ProxyChain);
        });
        AddServerViaClipboardCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerViaClipboardAsync(null);
        });
        AddServerViaScanCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerViaScanAsync();
        });
        AddServerViaImageCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AddServerViaImageAsync();
        });

        //Subscription
        AddSubCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ProfilesViewModel.AddSubAsync();
        });
        SubSettingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SubSettingAsync();
        });

        SubUpdateCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess("", false);
        });
        SubUpdateViaProxyCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess("", true);
        });
        SubGroupUpdateCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess(_config.SubIndexId, false);
        });
        SubGroupUpdateViaProxyCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await UpdateSubscriptionProcess(_config.SubIndexId, true);
        });

        //Setting
        OptionSettingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await OptionSettingAsync();
        });
        RoutingSettingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await RoutingSettingAsync();
        });
        DNSSettingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await DNSSettingAsync();
        });
        FullConfigTemplateCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await FullConfigTemplateAsync();
        });
        GlobalHotkeySettingCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            var globalHotkeySettingViewModel = new GlobalHotkeySettingViewModel();
            if (await AppManager.Instance.WindowDialog.ShowDialogAsync(globalHotkeySettingViewModel) == true)
            {
                NoticeManager.Instance.Enqueue(ResUI.OperationSuccess, NoticeKind.Success);
            }
        });
        RebootAsAdminCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await AppManager.Instance.RebootAsAdmin();
        });
        ClearServerStatisticsCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ClearServerStatistics();
        });
        OpenTheFileLocationCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await OpenTheFileLocation();
        });

        ReloadCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await Reload();
        });

        RegionalPresetDefaultCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ApplyRegionalPreset(EPresetType.Default);
        });

        RegionalPresetRussiaCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ApplyRegionalPreset(EPresetType.Russia);
        });

        RegionalPresetIranCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ApplyRegionalPreset(EPresetType.Iran);
        });

        RegionalPresetChinaCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await ApplyRegionalPreset(EPresetType.China);
        });

        #endregion WhenAnyValue && ReactiveCommand

        #region AppEvents

        AppEvents.AddServerViaClipboardRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ => await AddServerViaClipboardAsync(null));

        AppEvents.AddServerRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async configType => await AddServerAsync(configType));

        AppEvents.AetherKeysRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ => await AppManager.Instance.WindowDialog.ShowDialogAsync(new AetherKeysViewModel()));

        AppEvents.AddServerViaScanRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ => await AddServerViaScanAsync());

        AppEvents.AddServerViaImageRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ => await AddServerViaImageAsync());

        AppEvents.HasUpdateNotified
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(bl => BlNewUpdate = bl);

        #endregion AppEvents

        ProfilesViewModel.RefreshServersRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ => await RefreshServersDispatcherAsync());

        ProfilesViewModel.ConnectDesktopProfileInteraction.RegisterHandler(async interaction =>
        {
            await ReloadAsync(queueWhenBusy: false, requestedProfileId: interaction.Input);
            interaction.SetOutput(RxVoid.Default);
        });

        var vmReloadRequestedList = new List<IObservable<RxVoid>>
        {
            ProfilesViewModel.ReloadRequested.AsObservable(),
            StatusBarViewModel.ReloadRequested.AsObservable(),
            CheckUpdateViewModel.ReloadRequested.AsObservable(),
        };

        foreach (var reloadRequested in vmReloadRequestedList)
        {
            reloadRequested
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .SubscribeAsync(async _ => await Reload());
        }

        StatusBarViewModel.AddServerViaScanRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ => await AddServerViaScanAsync());

        StatusBarViewModel.AddServerViaClipboardRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async _ => await AddServerViaClipboardAsync(null));

        StatusBarViewModel.ShowHideWindowRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async blShow =>
            {
                await ShowHideWindowInteraction.HandleSafe(blShow);
            });

        StatusBarViewModel.SubscriptionsUpdateRequested
            .AsObservable()
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .SubscribeAsync(async blProxy => await UpdateSubscriptionProcess("", blProxy));

        _ = Init();
    }

    private async Task Init()
    {
        AppManager.Instance.ShowInTaskbar = true;

        if (DesignMode)
        {
            return;
        }

        //await ConfigDbHandler.InitBuiltinRouting();
        await ConfigDbHandler.InitBuiltinDNS();
        await ConfigDbHandler.InitBuiltinFullConfigTemplate();
        await ProfileExManager.Instance.Init();
        await CoreManager.Instance.Init(_config, UpdateHandler);
        await CertPemManager.Instance.Init(_config);
        TaskManager.Instance.RegUpdateTask(_config, UpdateTaskHandler);

        if (_config.GuiItem.EnableStatistics || _config.GuiItem.DisplayRealTimeSpeed)
        {
            await StatisticsManager.Instance.Init(_config, UpdateStatisticsHandler);
        }
        await RefreshServersDispatcherAsync();
        // Loading a selected profile (including on restart) isn't an instruction to connect.
        if (DesktopConnectionPolicy.UseExplicitConnect) SetReloadEnabled(true);
        else await Reload();
    }

    #endregion Init

    #region Actions

    private async Task UpdateHandler(bool notify, string msg)
    {
        NoticeManager.Instance.SendMessage(msg);
        if (notify)
        {
            NoticeManager.Instance.Enqueue(msg);
        }
        await Task.CompletedTask;
    }

    private async Task UpdateTaskHandler(bool success, string msg)
    {
        NoticeManager.Instance.SendMessageEx(msg);
        if (success)
        {
            await RefreshServersDispatcherAsync();

            if (_config.IndexId != _config.PreIndexId)
            {
                await Reload();
            }

            if (_config.UiItem.EnableAutoAdjustMainLvColWidth)
            {
                await ProfilesViewModel.AdjustMainLvColWidth();
            }
        }
    }

    private async Task UpdateStatisticsHandler(ServerSpeedItem update)
    {
        if (!AppManager.Instance.ShowInTaskbar)
        {
            return;
        }
        AppEvents.DispatcherStatisticsRequested.Publish(update);
        await Task.CompletedTask;
    }

    #endregion Actions

    #region Servers && Groups

    private readonly SemaphoreSlim _refreshServersSemaphore = new(1, 1);

    private async Task RefreshServers()
    {
        await ProfilesViewModel.RefreshServersBiz();
        await StatusBarViewModel.RefreshServersBiz();

        // await Task.Delay(200);
    }

    private async Task RefreshServersDispatcherAsync()
    {
        //await Observable.Start(async () => await RefreshServers(), RxSchedulers.MainThreadScheduler);
        await _refreshServersSemaphore.WaitAsync();
        try
        {
            await Signal.FromAsync(async () =>
            {
                await RefreshServers();
                return RxVoid.Default;
            })
                .SubscribeOn(RxSchedulers.MainThreadScheduler)
                .ToTask();
        }
        finally
        {
            _refreshServersSemaphore.Release();
        }
    }

    private async Task RefreshSubscriptions()
    {
        //await Observable.Start(async () => await ProfilesViewModel.RefreshSubscriptions(), RxSchedulers.MainThreadScheduler);
        await Signal.FromAsync(async () =>
            {
                await ProfilesViewModel.RefreshSubscriptions();
                return RxVoid.Default;
            })
            .SubscribeOn(RxSchedulers.MainThreadScheduler)
            .ToTask();
    }

    #endregion Servers && Groups

    #region Add Servers

    public async Task AddServerAsync(EConfigType eConfigType)
    {
        ProfileItem item = new()
        {
            Subid = _config.SubIndexId,
            ConfigType = eConfigType,
            IsSub = false,
        };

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
        // PattN: an Aether profile has an editor of its own (design 3.1)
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
            await RefreshServersDispatcherAsync();
            if (item.IndexId == _config.IndexId)
            {
                await Reload();
            }
        }
    }

    public async Task AddServerViaClipboardAsync(string? clipboardData)
    {
        var stringData = clipboardData;
        if (clipboardData == null)
        {
            var result = await ReadTextFromClipboardInteraction.HandleSafe(RxVoid.Default);
            if (result.IsNullOrEmpty())
            {
                NoticeManager.Instance.Enqueue(ResUI.OperationFailed, NoticeKind.Error);
                return;
            }
            stringData = result;
        }
        var ret = await ConfigDbHandler.AddBatchServers(stringData, _config.SubIndexId, false);
        if (ret > 0)
        {
            await RefreshSubscriptions();
            await RefreshServersDispatcherAsync();
            NoticeManager.Instance.Enqueue(string.Format(ResUI.SuccessfullyImportedServerViaClipboard, ret), NoticeKind.Success);
        }
        else
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed, NoticeKind.Error);
        }
    }

    public async Task AddServerViaScanAsync()
    {
        var result = await ScanScreenInteraction.HandleSafe(RxVoid.Default);
        await ScanScreenResult(result);
    }

    public Task ScanScreenResult(byte[]? bytes) => DecodeAndImportQrAsync(() => QRCodeUtils.ParseBarcode(bytes));

    public async Task AddServerViaImageAsync()
    {
        var imageFileName = await BrowseImageFileInteraction.HandleSafe(RxVoid.Default);
        await ScanImageResult(imageFileName);
    }

    public async Task ScanImageResult(string fileName)
    {
        if (fileName.IsNullOrEmpty())
        {
            return;
        }

        await DecodeAndImportQrAsync(() => QRCodeUtils.ParseBarcode(fileName));
    }

    private int _qrInFlight;

    private async Task DecodeAndImportQrAsync(Func<string?> decode)
    {
        // Both entry points share one decode/import slot. Repeated clicks do not
        // queue more full-size bitmap work or retain pending screenshot buffers.
        if (Interlocked.CompareExchange(ref _qrInFlight, 1, 0) != 0) return;

        try
        {
            var group = _config.SubIndexId;
            var closing = 0;
            using var onExit = AppEvents.AppExitRequested.AsObservable().Subscribe(_ => Interlocked.Exchange(ref closing, 1));
            // The UI captures the image before this method. Worker owns only isolated
            // CPU decoding and bitmaps; its continuation imports on the calling context.
            var result = await Task.Run(decode);
            if (Volatile.Read(ref closing) != 0) return;
            if (!string.Equals(group, _config.SubIndexId, StringComparison.Ordinal))
            {
                NoticeManager.Instance.Enqueue(ResUI.OperationFailed, NoticeKind.Warning);
                return;
            }
            await AddScanResultAsync(result, group);
        }
        finally
        {
            Volatile.Write(ref _qrInFlight, 0);
        }
    }

    private async Task AddScanResultAsync(string? result, string? group)
    {
        if (result.IsNullOrEmpty())
        {
            NoticeManager.Instance.Enqueue(ResUI.NoValidQRcodeFound, NoticeKind.Warning);
        }
        else
        {
            var ret = await ConfigDbHandler.AddBatchServers(result, group ?? string.Empty, false);
            if (ret > 0)
            {
                await RefreshSubscriptions();
                await RefreshServersDispatcherAsync();
                NoticeManager.Instance.Enqueue(ResUI.SuccessfullyImportedServerViaScan, NoticeKind.Success);
            }
            else
            {
                NoticeManager.Instance.Enqueue(ResUI.OperationFailed, NoticeKind.Error);
            }
        }
    }

    #endregion Add Servers

    #region Subscription

    private async Task SubSettingAsync()
    {
        var subSettingViewModel = new SubSettingViewModel();
        if (await AppManager.Instance.WindowDialog.ShowDialogAsync(subSettingViewModel) == true)
        {
            await RefreshSubscriptions();
        }
    }

    public async Task UpdateSubscriptionProcess(string subId, bool blProxy)
    {
        await Task.Run(async () =>
        {
            var handler = new SubscriptionHandler(_config, blProxy, UpdateTaskHandler);
            await handler.UpdateProcess(subId);
        });
    }

    #endregion Subscription

    #region Setting

    private async Task OptionSettingAsync()
    {
        var settingViewModel = new OptionSettingViewModel();
        var ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(settingViewModel);
        if (ret == true)
        {
            MainGirdOrientation = _config.UiItem.MainGirdOrientation;
            RxSchedulers.MainThreadScheduler.Schedule(async () =>
            {
                await StatusBarViewModel.InboundDisplayStatus();
            });
            await Reload();
        }
    }

    private async Task RoutingSettingAsync()
    {
        var routingSettingViewModel = new RoutingSettingViewModel();
        var ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(routingSettingViewModel);
        if (ret == true)
        {
            await ConfigDbHandler.InitBuiltinRouting();
            RxSchedulers.MainThreadScheduler.Schedule(async () =>
            {
                await StatusBarViewModel.RefreshRoutingsMenu();
            });
            await Reload();
        }
    }

    private async Task DNSSettingAsync()
    {
        var dnsSettingViewModel = new DNSSettingViewModel();
        var ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(dnsSettingViewModel);
        if (ret == true)
        {
            await Reload();
        }
    }

    private async Task FullConfigTemplateAsync()
    {
        var fullConfigTemplateViewModel = new FullConfigTemplateViewModel();
        var ret = await AppManager.Instance.WindowDialog.ShowDialogAsync(fullConfigTemplateViewModel);
        if (ret == true)
        {
            await Reload();
        }
    }

    private async Task ClearServerStatistics()
    {
        await StatisticsManager.Instance.ClearAllServerStatistics();
        await RefreshServersDispatcherAsync();
    }

    private async Task OpenTheFileLocation()
    {
        var path = Utils.StartupPath();
        if (Utils.IsWindows())
        {
            ProcUtils.ProcessStart(path);
        }
        else if (Utils.IsLinux())
        {
            ProcUtils.ProcessStart("xdg-open", path);
        }
        else if (Utils.IsMacOS())
        {
            ProcUtils.ProcessStart("open", path);
        }
        await Task.CompletedTask;
    }

    #endregion Setting

    #region core job

    private int _hasNextReloadJob;
    private int _desktopStopPending;
    private readonly SemaphoreSlim _reloadSemaphore = new(1, 1);

    public Task Reload() => DesktopConnectionPolicy.CanRefresh(DesktopConnectionPolicy.UseExplicitConnect,
        CoreManager.Instance.ReadDesktopCore().IsRunning, Volatile.Read(ref _desktopStopPending) != 0)
        ? ReloadAsync(queueWhenBusy: true) : Task.CompletedTask;

    /// <summary>One user gesture requests at most one start; automatic PattN reloads retain their existing queue.</summary>
    public Task ReloadDesktopCoreAsync() => ReloadAsync(queueWhenBusy: false);

    /// <summary>Stop through the same ViewModel gate as the app's native reload commands.</summary>
    public async Task StopDesktopCoreAsync()
    {
        if (Interlocked.Exchange(ref _desktopStopPending, 1) != 0) return;
        try
        {
            await _reloadSemaphore.WaitAsync();
            try
            {
                // Explicit stop wins over the coalesced reloads accumulated while a start
                // was in flight. A fresh action after stop is free to request another reload.
                Interlocked.Exchange(ref _hasNextReloadJob, 0);
                DesktopSessionTrace.Mark("stop-cleanup-begin");
                if (DesktopConnectionPolicy.UseExplicitConnect)
                {
                    // If the helper cannot release our OS proxy, keep serving it. The next
                    // explicit Stop retries cleanup instead of stranding traffic on a dead port.
                    await StatusBarViewModel.ReleaseDesktopProxyAsync();
                    await CoreManager.Instance.CoreStop();
                }
                else
                {
                    try
                    {
                        if (_config.SystemProxyItem.SysProxyType is ESysProxyType.ForcedChange or ESysProxyType.Pac)
                            await StatusBarViewModel.SetListenerType(ESysProxyType.ForcedClear);
                    }
                    finally { await CoreManager.Instance.CoreStop(); }
                }
                DesktopSessionTrace.Mark("stop-cleanup-complete");
            }
            finally { _reloadSemaphore.Release(); }
        }
        finally { Volatile.Write(ref _desktopStopPending, 0); }
    }

    private async Task ReloadAsync(bool queueWhenBusy, string? requestedProfileId = null)
    {
        if (Volatile.Read(ref _desktopStopPending) != 0) return;
        //If there are unfinished reload job, marked with next job.
        if (!await _reloadSemaphore.WaitAsync(0))
        {
            if (queueWhenBusy && Volatile.Read(ref _desktopStopPending) == 0)
                Interlocked.Exchange(ref _hasNextReloadJob, 1);
            return;
        }

        if (DesignMode)
        {
            _reloadSemaphore.Release();
            return;
        }

        try
        {
            if (Volatile.Read(ref _desktopStopPending) != 0) return;
            if (queueWhenBusy && DesktopConnectionPolicy.UseExplicitConnect && !CoreManager.Instance.ReadDesktopCore().IsRunning) return;
            SetReloadEnabled(false);

            RxSchedulers.MainThreadScheduler.Schedule(() =>
            {
                if (TabMainSelectedIndex < 0)
                {
                    TabMainSelectedIndex = 0;
                }
            });
            var profileItem = requestedProfileId is { Length: > 0 }
                ? await ConfigDbQuery.GetProfileItem(requestedProfileId)
                : await ConfigTextHandler.GetDefaultServer();
            if (profileItem == null)
            {
                NoticeManager.Instance.Enqueue(ResUI.CheckServerSettings, NoticeKind.Warning);
                return;
            }
            DesktopSessionTrace.Mark("validation-begin");
            var allResult = await CoreConfigContextBuilder.BuildAll(_config, profileItem);
            if (NoticeManager.Instance.NotifyValidatorResult(allResult.CombinedValidatorResult) && !allResult.Success)
            {
                return;
            }

            await Task.Run(async () =>
            {
                DesktopSessionTrace.Mark("validated-load-requested");
                await LoadCore(allResult.MainResult.Context, allResult.PreSocksResult?.Context);
                if (DesktopConnectionPolicy.UseExplicitConnect)
                {
                    var owned = CoreManager.Instance.ReadDesktopCore();
                    if (owned.IsRunning) DesktopSessionTrace.Mark("owned-core-running");
                    if (owned.IsRunning && owned.ProfileId == profileItem.IndexId)
                    {
                        if (!await StatusBarViewModel.ApplyDesktopProxyAsync())
                        {
                            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
                            await StatusBarViewModel.ReleaseDesktopProxyAsync();
                            await CoreManager.Instance.CoreStop();
                        }
                        else DesktopSessionTrace.Mark("selected-mode-applied");
                    }
                    else if (!owned.IsRunning)
                        await StatusBarViewModel.ReleaseDesktopProxyAsync();
                }
                else
                {
                    await SysProxyHandler.UpdateSysProxy(_config, false);
                    await Task.Delay(1000);
                }
            });
            // PattN: the Aether core of the configuration is tested once it carries traffic (design 2.6.4)
            var aetherSession = AetherCoreManager.Instance.Session;
            var expectedProbeCore = CoreManager.Instance.ReadDesktopCore();
            bool IsCurrentProbeSession()
            {
                var current = CoreManager.Instance.ReadDesktopCore();
                return expectedProbeCore.IsRunning && current.IsRunning && expectedProbeCore.Epoch == current.Epoch &&
                    string.Equals(current.ProfileId, profileItem.IndexId, StringComparison.Ordinal) &&
                    string.Equals(_config.IndexId, profileItem.IndexId, StringComparison.Ordinal);
            }
            RxSchedulers.MainThreadScheduler.Schedule(async () =>
            {
                if (!IsCurrentProbeSession()) return;
                // PattN
                if (aetherSession != null && !await AwaitAetherSessionAsync(aetherSession))
                {
                    return;
                }

                var result = await StatusBarViewModel.TestServerAvailability();
                if (result == null || profileItem.IndexId.IsNullOrEmpty() || !IsCurrentProbeSession())
                {
                    return;
                }

                await ProfilesViewModel.SetSpeedTestResult(new()
                {
                    IndexId = profileItem.IndexId,
                    Generation = result.ProbeGeneration,
                    IpInfo = result.Ip,
                    Delay = result.Time > 0 ? result.Time.ToString() : null
                });
            });

            var showClashUI = AppManager.Instance.IsRunningCore(ECoreType.sing_box);
            if (showClashUI)
            {
                //await Observable.Start(async () =>
                //{
                //    await ClashProxiesViewModel.ProxiesReload();
                //}, RxSchedulers.MainThreadScheduler);
                await Signal.FromAsync(async () =>
                    {
                        await ClashProxiesViewModel.ProxiesReload();
                        return RxVoid.Default;
                    }).SubscribeOn(RxSchedulers.MainThreadScheduler)
                    .ToTask();
            }

            ReloadResult(showClashUI);
        }
        finally
        {
            SetReloadEnabled(true);
            var haveNext = Interlocked.Exchange(ref _hasNextReloadJob, 0) != 0;
            _reloadSemaphore.Release();
            //If there is a next reload job, execute it.
            if (haveNext && Volatile.Read(ref _desktopStopPending) == 0)
            {
                await Reload();
            }
        }
    }

    private void ReloadResult(bool showClashUI)
    {
        RxSchedulers.MainThreadScheduler.Schedule(() =>
        {
            ShowClashUI = showClashUI;
            if (!showClashUI || TabMainSelectedIndex < 0)
            {
                TabMainSelectedIndex = 0;
            }
        });
    }

    private void SetReloadEnabled(bool enabled)
    {
        RxSchedulers.MainThreadScheduler.Schedule(() => BlReloadEnabled = enabled);
    }

    private async Task LoadCore(CoreConfigContext? mainContext, CoreConfigContext? preContext)
    {
        await CoreManager.Instance.LoadCore(mainContext, preContext);
    }

    /// <summary>
    /// PattN: waits for the Aether session to carry traffic, round after round while it lives, since a scan may take
    /// minutes (design 2.6.4, PattNG announceAetherWarmUp); false when it ended or was replaced meanwhile. A core that
    /// exits on its own is reported by CoreManager, which stops the cores then; the status bar, which said the core was
    /// connecting, says in the core's words that it stopped (PattNG MSG_STATE_START_FAILURE). A session replaced or
    /// stopped leaves the status bar to the load or the stop that did it.
    /// </summary>
    private async Task<bool> AwaitAetherSessionAsync(AetherSession session)
    {
        NoticeManager.Instance.SendMessageEx(ResUI.MsgAetherConnecting);
        await StatusBarViewModel.TestServerAvailabilityResult(ResUI.MsgAetherConnecting);
        var outcome = await AetherCoreManager.Instance.AwaitWarmUpAsync(session);
        if (outcome != AetherWarmUpOutcome.Listening)
        {
            if (outcome == AetherWarmUpOutcome.CoreExited)
            {
                await StatusBarViewModel.TestServerAvailabilityResult(AetherCoreManager.Instance.StoppedMessage());
            }
            return false;
        }
        NoticeManager.Instance.SendMessageEx(ResUI.MsgAetherConnected);
        return true;
    }

    #endregion core job

    #region Presets

    public async Task ApplyRegionalPreset(EPresetType type)
    {
        await ConfigDbHandler.ApplyRegionalPreset(type);
        await ConfigDbHandler.InitRouting();
        RxSchedulers.MainThreadScheduler.Schedule(async () =>
        {
            await StatusBarViewModel.RefreshRoutingsMenu();
        });

        await ConfigTextHandler.SaveConfig();
        using var downloadService = await DownloadService.CreateDownloadServiceWithCheck();
        await new UpdateService(downloadService, _config, UpdateTaskHandler).UpdateGeoFileAll();
        await Reload();
    }

    #endregion Presets
}
