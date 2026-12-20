using System.Text.RegularExpressions;
using Avalonia.Automation;
using Avalonia.VisualTree;
using DialogHostAvalonia;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Motion;

namespace ArasClient.Desktop.Views;

public partial class StatusBarView : ReactiveUserControl<StatusBarViewModel>
{
    private static Config _config;
    private readonly PattnConnectionPresentation _connection = PattnConnectionPresentation.Instance;
    private long? _trafficEpoch;
    private bool _hasTrafficSample;
    private long _lastTrafficTimestamp;
    private bool _materialProbeBusy;
    private (long Epoch, string Id, int Delay)? _lastMaterialProbe;
    private bool _attached;
    private Window? _owner;
    private readonly List<Visual> _visibilityAncestors = new();
    private DateTimeOffset? _connectedSinceUtc;
    private readonly DispatcherTimer _sessionTimer;
    private readonly Action<string> _onThemeChanged;
    private bool? _quickIconMaterial;

    public StatusBarView()
    {
        InitializeComponent();

        _config = ConfigTextHandler.Config;

        brdActiveNode.Tapped += TxtRunningServerDisplay_Tapped;
        btnMaterialServer.Click += (_, _) => (TopLevel.GetTopLevel(this) as MainWindow)?.ShowServerConfigurations();
        materialLogAction.Click += (_, _) => (TopLevel.GetTopLevel(this) as MainWindow)?.ShowConnectionLogs();
        materialTestLatency.Click += async (_, _) => await TestMaterialLatencyAsync();
        SizeChanged += (_, _) =>
        {
            txtConnectStatus.Classes.Set("narrow", Bounds.Width is > 0 and < 320);
            SetMaterialHomeDensity();
        };
        btnConnectOrb.Clicked += BtnConnectOrb_Click;
        menuQuickPasteConfig.Click += BtnQuickPasteConfig_Click;
        menuQuickUpdateSubs.Click += BtnQuickUpdateSubs_Click;
        menuQuickSubscriptionWorkflow.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is MainWindow main)
                await main.ShowSubscriptionWorkflowAsync();
        };
        menuQuickManageSubs.Click += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is MainWindow mw)
                mw.ViewModel?.SubSettingCmd?.Execute().Subscribe();
        };
        menuModeClear.Click += async (_, _) => await ApplyProxyModeAsync(ESysProxyType.ForcedClear);
        menuModeSet.Click += async (_, _) => await ApplyProxyModeAsync(ESysProxyType.ForcedChange);
        menuModeNothing.Click += async (_, _) => await ApplyProxyModeAsync(ESysProxyType.Unchanged);
        menuModePac.Click += async (_, _) => await ApplyProxyModeAsync(ESysProxyType.Pac);
        btnRoutingRow.Click += async (_, _) => await ShowRoutingFlyoutAsync();

        if (Utils.IsNonWindows())
        {
            menuModePac.IsVisible = false;
        }

        _sessionTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _sessionTimer.Tick += (_, _) => UpdateSessionTimerText();

        _onThemeChanged = _ => RequestStatusRefresh();
        AttachedToVisualTree += (_, _) =>
        {
            _attached = true;
            _owner = TopLevel.GetTopLevel(this) as Window;
            if (_owner != null) _owner.PropertyChanged += OwnerVisibilityChanged;
            _visibilityAncestors.Add(this);
            _visibilityAncestors.AddRange(this.GetVisualAncestors().Where(v => v != _owner));
            foreach (var v in _visibilityAncestors) v.PropertyChanged += AncestorVisibilityChanged;
            ArasThemeManager.ThemeChanged += _onThemeChanged;
            _connection.SnapshotChanged += RequestStatusRefresh;
            ArasMotionPreferences.Changed += RequestStatusRefresh;
            UpdateConnectOrbVisual();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _attached = false;
            if (_owner != null) _owner.PropertyChanged -= OwnerVisibilityChanged;
            foreach (var v in _visibilityAncestors) v.PropertyChanged -= AncestorVisibilityChanged;
            _visibilityAncestors.Clear();
            _owner = null;
            _sessionTimer.Stop();
            ArasThemeManager.ThemeChanged -= _onThemeChanged;
            _connection.SnapshotChanged -= RequestStatusRefresh;
            ArasMotionPreferences.Changed -= RequestStatusRefresh;
        };

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.InboundDisplay, v => v.txtInboundDisplay.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.InboundLanDisplay, v => v.txtInboundLanDisplay.Text).DisposeWith(disposables);
            this.WhenAnyValue(x => x.ViewModel!.InboundDisplay, x => x.ViewModel!.InboundLanDisplay)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => UpdatePortsSummary(ViewModel?.InboundDisplay, ViewModel?.InboundLanDisplay))
                .DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.RunningServerDisplay, v => v.txtRunningServerDisplay.Text, FormatServerName).DisposeWith(disposables);
            this.WhenAnyValue(x => x.ViewModel!.RunningServerDisplay)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(s =>
                {
                    flagActiveServer.Remarks = FormatServerName(s);
                    UpdateConnectOrbVisual();
                })
                .DisposeWith(disposables);
            this.WhenAnyValue(x => x.ViewModel!.RunningInfoDisplay)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ =>
                {
                    var snapshot = _connection.Snapshot;
                    txtRunningInfoDisplay.Text = FormatRunningInfo(ReadAvailability(ViewModel, snapshot));
                    if (ArasThemeManager.IsMaterialActive) RefreshMaterialServer(snapshot);
                })
                .DisposeWith(disposables);
            SetTraffic(0, 0, 0, 0);
            AppEvents.DispatcherStatisticsRequested.AsObservable()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(UpdateTraffic)
                .DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableTun, v => v.togEnableTun.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedRouting, v => v.cmbRoutings2.SelectedItem).DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel!.SelectedRouting)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(r =>
                {
                    var name = r?.Remarks?.Trim();
                    txtRoutingDisplay.Text = string.IsNullOrWhiteSpace(name) ? "Smart Bypass" : name;
                    materialRouting.Text = name ?? "—";
                    ToolTip.SetTip(materialRouting, materialRouting.Text);
                })
                .DisposeWith(disposables);



            ViewModel.SetClipboardDataInteraction.RegisterHandler(async interaction =>
            {
                var strData = interaction.Input;
                await AvaUtils.SetClipboardData(this, strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.PasswordInputInteraction.RegisterHandler(async interaction =>
            {
                var result = await PasswordInputAsync();
                interaction.SetOutput(result);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshIconInteraction.RegisterHandler(interaction =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    RefreshIcon();
                    UpdateConnectOrbVisual();
                }, DispatcherPriority.Default);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });

        RefreshIcon();
        UpdateConnectOrbVisual();
    }

    private async Task ShowRoutingFlyoutAsync()
    {
        var vm = ViewModel ?? DataContext as StatusBarViewModel ?? StatusBarViewModel.Instance;
        if (vm is null) return;

        var items = vm.RoutingItems?.ToList() ?? [];
        if (items.Count == 0)
        {
            try
            {
                items = await ConfigDbQuery.RoutingItems() ?? [];
                if (items.Count == 0)
                {
                    await ConfigDbHandler.InitBuiltinRouting();
                    items = await ConfigDbQuery.RoutingItems() ?? [];
                }
                if (items.Count > 0)
                {
                    vm.RoutingItems.ReplaceRange(items);
                }
            }
            catch (Exception ex)
            {
                Logging.SaveLog("ShowRoutingFlyout", ex);
            }
        }

        var activeId = vm.SelectedRouting?.Id;
        if (string.IsNullOrEmpty(activeId) || !items.Any(item => item.Id == activeId))
            activeId = items.FirstOrDefault(item => item.IsActive)?.Id;

        var mf = new MenuFlyout
        {
            Placement = PlacementMode.TopEdgeAlignedRight,
            ShowMode = FlyoutShowMode.Standard
        };

        if (items.Count == 0)
        {
            mf.Items.Add(new MenuItem { Header = "No routing rules configured", IsEnabled = false });
        }
        else
        {
            foreach (var item in items)
            {
                var mi = new MenuItem
                {
                    Header = item.Remarks,
                    ToggleType = MenuItemToggleType.Radio,
                    GroupName = "routingProfile",
                    IsChecked = !string.IsNullOrEmpty(activeId) && item.Id == activeId
                };
                var captured = item;
                mi.Click += (_, _) =>
                {
                    // PattN's reactive selection writes and reloads. Do not issue a second reload.
                    if (vm.SelectedRouting?.Id != captured.Id)
                        vm.SelectedRouting = captured;
                };
                mf.Items.Add(mi);
            }
        }

        mf.Items.Add(new Separator());
        var manageItem = new MenuItem { Header = "Manage Routing Rules...", Icon = ArasIcons.Create(ArasGlyph.Tuning,14) };
        manageItem.Click += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is MainWindow mw)
                mw.ViewModel?.RoutingSettingCmd?.Execute().Subscribe();
        };
        mf.Items.Add(manageItem);

        // Keep reference on FlyoutBase attached property and show immediately
        Avalonia.Controls.Primitives.FlyoutBase.SetAttachedFlyout(btnRoutingRow, mf);
        mf.ShowAt(btnRoutingRow);
    }

    private static string FormatServerName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Contains("Invalid configuration", StringComparison.OrdinalIgnoreCase))
            return "Select a server";
        return raw.Replace("📊", "").Trim();
    }

    private void UpdateTraffic(ServerSpeedItem update)
    {
        var state = _connection.Snapshot;
        if (!_config.GuiItem.DisplayRealTimeSpeed || !state.IsRunning || string.IsNullOrEmpty(state.ProfileId) || update.IndexId != state.ProfileId ||
            update.CoreEpoch != state.CoreEpoch || update.SampleTimestamp <= _lastTrafficTimestamp ||
            System.Diagnostics.Stopwatch.GetElapsedTime(update.SampleTimestamp).TotalSeconds >= 8) return;
        _hasTrafficSample = true;
        _lastTrafficTimestamp = update.SampleTimestamp;
        SetTraffic(SumRates(update.DownloadBytesPerSecond, update.DirectDownloadBytesPerSecond),
            SumRates(update.UploadBytesPerSecond, update.DirectUploadBytesPerSecond),
            Math.Max(0, update.TodayDown), Math.Max(0, update.TodayUp));
    }

    private static long SumRates(long first, long second) => first > long.MaxValue - second ? long.MaxValue : first + second;

    private void SetTraffic(long download, long upload, long totalDownKb, long totalUpKb)
    {
        txtSpeedProxyDisplay.Text = FormatSpeed(download);
        txtSpeedDirectDisplay.Text = FormatSpeed(upload);
        txtDownloadLabel.Text = totalDownKb > 0 ? $"Download · {Utils.HumanFy(totalDownKb)}" : "Download";
        txtUploadLabel.Text = totalUpKb > 0 ? $"Upload · {Utils.HumanFy(totalUpKb)}" : "Upload";
        materialHistory.Observe(download, upload);
        materialHistory.Opacity = 1;
        materialDownText.Text = FormatMaterialRate(download);
        materialUpText.Text = FormatMaterialRate(upload);
        AutomationProperties.SetName(materialDownText, MaterialHomeText("download") + ": " + materialDownText.Text);
        AutomationProperties.SetName(materialUpText, MaterialHomeText("upload") + ": " + materialUpText.Text);
        materialTotalDetails.Text = !_config.GuiItem.EnableStatistics ? MaterialHomeText("noHistory") : MaterialHomeText("today") + "\n" + MaterialHomeText("download") + " · " + Utils.HumanFy(totalDownKb) +
            "     " + MaterialHomeText("upload") + " · " + Utils.HumanFy(totalUpKb);
        sparkProxy.PushSpeed(download);
        sparkDirect.PushSpeed(upload);
    }

    // Decimal display units; the sampler supplies bytes per second.
    private static string FormatMaterialRate(long bytes)
    {
        if (bytes < 1000) return $"{bytes} B/s";
        (double value, string unit) = bytes switch
        {
            < 1_000_000 => (bytes / 1e3, "kB/s"),
            < 1_000_000_000 => (bytes / 1e6, "MB/s"),
            < 1_000_000_000_000 => (bytes / 1e9, "GB/s"),
            < 1_000_000_000_000_000 => (bytes / 1e12, "TB/s"),
            _ => (bytes / 1e15, "PB/s")
        };
        return value.ToString(value < 10 ? "0.#" : "0", CultureInfo.CurrentCulture) + " " + unit;
    }

    private void UpdateMissingMeasurement()
    {
        if (!_connection.Snapshot.IsRunning || _hasTrafficSample) return;
        // A stalled/absent sampling stream is not zero throughput.
        materialHistory.Opacity = 0;
        txtSpeedProxyDisplay.Text = txtSpeedDirectDisplay.Text = "—";
        if (materialDownText.Text == "—") return;
        materialDownText.Text = materialUpText.Text = "—";
        AutomationProperties.SetName(materialDownText, MaterialHomeText("download") + ": " + MaterialHomeText("noData"));
        AutomationProperties.SetName(materialUpText, MaterialHomeText("upload") + ": " + MaterialHomeText("noData"));
        materialTotalDetails.Text = MaterialHomeText(_config.GuiItem.DisplayRealTimeSpeed ? "noData" : "measurementOff");
    }

    private static string FormatSpeed(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B/s";
        var kb = bytes / 1024.0;
        if (kb < 1024) return $"{kb:F1} KB/s";
        var mb = kb / 1024;
        if (mb < 1024) return $"{mb:F2} MB/s";
        return $"{mb / 1024:F2} GB/s";
    }

    private void UpdateSessionTimerText()
    {
        if (_hasTrafficSample &&
            System.Diagnostics.Stopwatch.GetElapsedTime(_lastTrafficTimestamp).TotalSeconds >= 8)
        {
            _hasTrafficSample = false;
            materialHistory.Reset();
            UpdateMissingMeasurement();
        }
        if (_connectedSinceUtc is null)
        {
            brdSessionTimer.IsVisible = false;
            return;
        }
        var elapsed = DateTimeOffset.UtcNow - _connectedSinceUtc.Value;
        if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
        txtSessionTimer.Text = $"{(int)elapsed.TotalHours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
        brdSessionTimer.IsVisible = true;
    }

    private void RequestStatusRefresh()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!_attached) return;
            UpdateConnectOrbVisual();
            UpdatePortsSummary(ViewModel?.InboundDisplay, ViewModel?.InboundLanDisplay);
        });
    }

    private void AncestorVisibilityChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == Visual.IsVisibleProperty) RequestStatusRefresh();
    }

    private void OwnerVisibilityChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == BoundsProperty)
            SetMaterialHomeDensity();
        if (change.Property == IsVisibleProperty || change.Property == Window.WindowStateProperty)
            UpdateConnectOrbVisual();
    }

    private void BtnQuickPasteConfig_Click(object? sender, RoutedEventArgs e)
    {
        // This requests an import; only the real importer can report success.
        AppEvents.AddServerViaClipboardRequested.Publish();
    }

    private async void BtnQuickUpdateSubs_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not MainWindow main) return;
        txtSubscriptionSubtitle.Text = "Updating subscriptions...";
        try
        {
            await main.UpdateSubscriptionsQuickAsync();
        }
        finally
        {
            txtSubscriptionSubtitle.Text = "Update subs · Paste config";
        }
    }

    private async void BtnConnectOrb_Click(object? sender, EventArgs e)
    {
        if (_connection.Snapshot.Phase == PattnConnectionPhase.NoProfile &&
            TopLevel.GetTopLevel(this) is MainWindow main)
        {
            main.ShowServerConfigurations();
            return;
        }
        await _connection.ToggleAsync();
    }

    private async Task ApplyProxyModeAsync(ESysProxyType mode)
    {
        // MenuItem applies its own native check on click. Do not leave a different
        // mode marked if the existing connection controller rejects the request.
        RefreshModeChecks(_connection.Snapshot.ProxyMode);
        try { await _connection.SetProxyModeAsync(mode); }
        finally { RefreshModeChecks(_connection.Snapshot.ProxyMode); }
    }

    private void RefreshQuickMenuIcons(bool material)
    {
        if (_quickIconMaterial == material) return;
        _quickIconMaterial = material;
        SetQuickMenuIcon(menuQuickUpdateSubs, ArasGlyph.Refresh, material);
        SetQuickMenuIcon(menuQuickPasteConfig, ArasGlyph.Import, material);
        SetQuickMenuIcon(menuQuickManageSubs, ArasGlyph.Settings, material);
    }

    private static void SetQuickMenuIcon(MenuItem item, ArasGlyph glyph, bool material)
    {
        if (item.Icon is PathIcon icon) icon.Data = ArasIcons.Shape(glyph, material);
        else item.Icon = ArasIcons.Create(glyph, 14, material);
    }

    private void RefreshModeChecks(ESysProxyType current)
    {
        menuModeSet.IsChecked = current == ESysProxyType.ForcedChange;
        menuModeClear.IsChecked = current == ESysProxyType.ForcedClear;
        menuModeNothing.IsChecked = current == ESysProxyType.Unchanged;
        menuModePac.IsChecked = current == ESysProxyType.Pac;
    }

    private void SetStatusDot(string resourceKey)
    {
        var fallback = resourceKey switch
        {
            "ArasStatusConnectedBrush" => "#22C55E",
            "ArasStatusConnectingBrush" => "#F59E0B",
            _ => "#64748B"
        };
        if (Application.Current?.TryFindResource(resourceKey, Application.Current.ActualThemeVariant, out var b) == true && b is Avalonia.Media.IBrush brush)
        {
            dotStatus.Fill = brush;
        }
        else
        {
            dotStatus.Fill = Avalonia.Media.Brush.Parse(fallback);
        }
    }

    private static string? ReadAvailability(StatusBarViewModel? vm, PattnConnectionSnapshot state) =>
        vm?.ReadDesktopAvailability(state.IsRunning && state.ProfileId == state.SelectedProfileId,
            state.CoreEpoch, state.SelectedProfileId);

    private static string FormatRunningInfo(string? raw)
    {
        if (ArasThemeManager.IsMaterialActive &&
            string.IsNullOrWhiteSpace(PattnConnectionPresentation.Instance.Snapshot.SelectedProfileId))
            return MaterialHomeText("openConfigs");
        if (string.IsNullOrWhiteSpace(raw)) return "Tap to test latency";
        var s = raw.Trim()
            .Replace("The delay:", "", StringComparison.OrdinalIgnoreCase)
            .Replace(", none", "", StringComparison.OrdinalIgnoreCase)
            .Trim();
        if (s.StartsWith("-1", StringComparison.Ordinal)) return "Tap to test latency";
        return string.IsNullOrWhiteSpace(s) ? "Tap to test latency" : s;
    }

    private void UpdatePortsSummary(string? localRaw, string? lanRaw)
    {
        var localPort = "10808";
        if (!string.IsNullOrWhiteSpace(localRaw))
        {
            var m = Regex.Match(localRaw, @"(\d{2,5})");
            if (m.Success) localPort = m.Groups[1].Value;
        }
        var lanOff = string.IsNullOrWhiteSpace(lanRaw)
            || lanRaw.Contains("none", StringComparison.OrdinalIgnoreCase)
            || lanRaw.Contains("off", StringComparison.OrdinalIgnoreCase);
        var lanPart = "Off";
        if (!lanOff)
        {
            var m = Regex.Match(lanRaw!, @"(\d{2,5})");
            lanPart = m.Success ? m.Groups[1].Value : lanRaw!.Replace("LAN:", "", StringComparison.OrdinalIgnoreCase).Trim();
        }
        txtPortsSummary.Text = $"Local: {localPort}  ·  LAN: {lanPart}";
        icoLanStatus.Opacity = lanOff ? 0.32 : 1.0;
        if (!lanOff && Application.Current?.TryFindResource("ArasStatusConnectedBrush", Application.Current.ActualThemeVariant, out var cb) == true && cb is Avalonia.Media.IBrush cBrush)
        {
            icoLanStatus.Foreground = cBrush;
        }
        else if (Application.Current?.TryFindResource("ArasTextSecondaryBrush", Application.Current.ActualThemeVariant, out var sb) == true && sb is Avalonia.Media.IBrush sBrush)
        {
            icoLanStatus.Foreground = sBrush;
        }
        ToolTip.SetTip(icoLanStatus, lanOff ? "LAN proxy is off" : $"LAN proxy active ({lanPart})");
    }

    private void UpdateConnectOrbVisual()
    {
        var vm = ViewModel ?? DataContext as StatusBarViewModel ?? StatusBarViewModel.Instance;
        var state = _connection.Snapshot;
        var current = state.ProxyMode;
        var isConnecting = state.Phase is PattnConnectionPhase.Initializing or PattnConnectionPhase.Starting
            or PattnConnectionPhase.Connecting or PattnConnectionPhase.Restarting or PattnConnectionPhase.Disconnecting;
        var isConnected = state.IsVerified;
        var failed = state.Phase is PattnConnectionPhase.Failed or PattnConnectionPhase.DependencyUnavailable;
        var hasProfile = !string.IsNullOrWhiteSpace(state.SelectedProfileId);
        var material = ArasThemeManager.IsMaterialActive;
        RefreshQuickMenuIcons(material);
        homeDashboard.Classes.Set("m3Home", material);
        SetMaterialHomeDensity();
        MaterialActionLabels.Apply(togEnableTun, MaterialAction.Tun, material);
        heroSurface.Classes.Set("tonalMotion", material && ArasMotionPreferences.CanAnimate(this));
        heroSurface.Classes.Set("connecting", material && isConnecting);
        heroSurface.Classes.Set("connected", material && isConnected && !isConnecting);
        heroSurface.Classes.Set("failed", material && failed);
        // The slot is only reserved in Material. Legacy horizontal rows keep their original
        // collapsed-child spacing when there is no live session.
        timerSlot.Height = double.NaN;
        timerSlot.IsVisible = state.RunningSinceUtc is not null;
        if (material) timerSlot.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        else timerSlot.ClearValue(VerticalAlignmentProperty);
        brdActiveNode.IsVisible = classicTraffic.IsVisible = classicPorts.IsVisible = !material;
        materialServerGlobe.IsVisible = oldMaterialServer.IsVisible = false;
        btnMaterialServer.IsVisible = materialTraffic.IsVisible = materialDetails.IsVisible = materialRouting.IsVisible = material;
        materialLogAction.IsVisible = material && failed;
        if (material)
        {
            btnMaterialServer.Classes.Set("online", isConnected);
            materialDetails.Header = MaterialHomeText("details");
            materialLogAction.Content = MaterialHomeText("logs");
            materialTestLatency.Content = MaterialHomeText("latency");
            RefreshMaterialServer(state);
        }
        txtRunningInfoDisplay.Text = FormatRunningInfo(ReadAvailability(vm, state));
        ToolTip.SetTip(brdActiveNode, "Tap to test server latency. " + MaterialHomeText("exitEstimate"));

        btnProxyModeMore.IsEnabled = !state.IsBusy;
        btnRoutingRow.IsEnabled = !state.IsBusy;
        togEnableTun.IsEnabled = !state.IsBusy;
        btnConnectOrb.ApplyConnectionPresentation(vm is not null && state.CanToggle, isConnecting, isConnected, failed);
        orbPulseRing.Classes.Set("connected", isConnected);
        orbPulseRingSecondary.Classes.Set("connected", isConnected);

        brdTunAdminBadge.IsVisible = Utils.IsWindows() && !Utils.IsAdministrator();

        SetStatusDot(isConnecting
            ? "ArasStatusConnectingBrush"
            : (isConnected ? "ArasStatusConnectedBrush" : "ArasStatusDisconnectedBrush"));

        long? trafficEpoch = state.IsRunning ? state.CoreEpoch : null;
        if (_trafficEpoch != trafficEpoch)
        {
            _trafficEpoch = trafficEpoch;
            _lastTrafficTimestamp = 0;
            _hasTrafficSample = false;
            materialHistory.Reset();
            sparkProxy.ResetHistory();
            sparkDirect.ResetHistory();
            SetTraffic(0, 0, 0, 0);
        }

        UpdateMissingMeasurement();
        _connectedSinceUtc = state.RunningSinceUtc;
        var drawTimer = _connectedSinceUtc is not null && _attached && IsEffectivelyVisible &&
            _owner is { IsVisible: true, WindowState: not WindowState.Minimized };
        if (drawTimer)
        {
            if (!_sessionTimer.IsEnabled) _sessionTimer.Start();
            UpdateSessionTimerText();
        }
        else
        {
            _sessionTimer.Stop();
            brdSessionTimer.IsVisible = false;
        }

        // Mode selection and process liveness do not imply verified network availability.
        // The status is the only live region; traffic counters and the elapsed timer stay quiet.
        AutomationProperties.SetLiveSetting(txtConnectStatus, material ? AutomationLiveSetting.Polite : AutomationLiveSetting.Off);
        txtConnectStatus.Text = PattnConnectionLabels.Status(state.StatusTextKey);
        AutomationProperties.SetName(btnConnectOrb, state.Phase == PattnConnectionPhase.NoProfile
            ? MaterialHomeText("select") : NavigationStrings.Get(state.IsRunning ? "disconnect" : "connect"));
        AutomationProperties.SetHelpText(btnConnectOrb, txtConnectStatus.Text ?? string.Empty);

        txtProxyModePill.Text = current switch
        {
            ESysProxyType.ForcedChange => "System Proxy",
            ESysProxyType.Pac => "PAC",
            ESysProxyType.Unchanged => "Manual",
            _ => "Clear Proxy"
        };

        RefreshModeChecks(current);
    }

    private void RefreshIcon()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop &&
            desktop.MainWindow is not null)
        {
            desktop.MainWindow.Icon = AvaUtils.GetAppIcon(_config.SystemProxyItem.SysProxyType);
            var iconslist = TrayIcon.GetIcons(Application.Current);
            if (iconslist is { Count: > 0 })
            {
                iconslist[0].Icon = desktop.MainWindow.Icon;
                TrayIcon.SetIcons(Application.Current, iconslist);
            }
        }
    }

    private async Task<string?> PasswordInputAsync()
    {
        var dialog = new SudoPasswordInputView();
        var obj = await DialogHost.Show(dialog);
        var password = obj?.ToString();
        if (password.IsNullOrEmpty())
        {
            togEnableTun.IsChecked = false;
            return password;
        }
        AppManager.Instance.LinuxSudoPwd = password;
        return password;
    }

    private void SetMaterialHomeDensity()
    {
        var b = _owner?.Bounds;
        bool material = ArasThemeManager.IsMaterialActive;
        homeDashboard.Classes.Set("roomy", material && b is { Height: >= 750, Width: > 0 and < 860 });
        if (!material)
        {
            foreach (var element in new Control[] { heroGlyphStage, btnConnectOrb })
            {
                element.ClearValue(WidthProperty);
                element.ClearValue(HeightProperty);
            }
            headlineFitter.ClearValue(MaxWidthProperty);
            txtConnectStatus.ClearValue(TextBlock.FontSizeProperty);
            return;
        }
        double width = Bounds.Width > 0 ? Bounds.Width : 405;
        double height = b?.Height > 0 ? b.Value.Height : 780;
        var w = Math.Clamp(width - 8, 80, 520);
        var h = Math.Max(84, Math.Min(w * .565, Math.Clamp(height * .272, 108, 280)));
        heroGlyphStage.Width = btnConnectOrb.Width = w;
        heroGlyphStage.Height = btnConnectOrb.Height = h;
        headlineFitter.MaxWidth = Math.Max(70, width - 20);
        txtConnectStatus.FontSize = Math.Clamp(width * .108, 27, 60);
    }

    private void RefreshMaterialServer(PattnConnectionSnapshot state)
    {
        var vm = ViewModel ?? DataContext as StatusBarViewModel;
        string? id = state.SelectedProfileId;
        var list = (TopLevel.GetTopLevel(this) as MainWindow)?.ViewModel?.ProfilesViewModel.ProfileItems;
        var profile = string.IsNullOrWhiteSpace(id) ? null : list?.FirstOrDefault(p => p.IndexId == id);
        var name = string.IsNullOrWhiteSpace(id) ? MaterialHomeText("select") :
            !string.IsNullOrWhiteSpace(profile?.Remarks) ? profile.Remarks : FormatServerName(vm?.RunningServerDisplay);
        materialServerName.Text = name;
        AutomationProperties.SetName(btnMaterialServer, MaterialHomeText("select") + ": " + name);
        ToolTip.SetTip(btnMaterialServer, name);
        // A cached measurement is bound to the selected profile ID. Never import the previous profile's label.
        int delay = state.IsRunning && _lastMaterialProbe is { } p && p.Epoch == state.CoreEpoch && p.Id == id
            ? p.Delay : profile?.Delay ?? 0;
        bool busy = _materialProbeBusy || ReadAvailability(vm, state) == ResUI.Speedtesting;
        materialLatency.Text = busy ? "…" : delay > 0 ? $"{delay:N0} ms" : delay < 0 ? MaterialHomeText("timeout") : "—";
        int lit = delay <= 0 || busy ? 0 : delay <= 80 ? 4 : delay <= 200 ? 3 : delay <= 500 ? 2 : 1;
        materialBar1.Opacity = lit >= 1 ? 1 : .28;
        materialBar2.Opacity = lit >= 2 ? 1 : .28;
        materialBar3.Opacity = lit >= 3 ? 1 : .28;
        materialBar4.Opacity = lit >= 4 ? 1 : .28;
        materialScaleBars.IsVisible = !string.IsNullOrWhiteSpace(id);
        materialTestLatency.IsEnabled = !busy && !state.IsBusy && state.IsRunning && id == state.ProfileId;
        materialProbeDetails.Text = (string.IsNullOrWhiteSpace(id) ? MaterialHomeText("openConfigs") :
            MaterialHomeText("latency") + ": " + materialLatency.Text);
        var exit = state.IsRunning && id == state.ProfileId ? vm?.MeasuredExit(state.CoreEpoch, id) : null;
        if (!string.IsNullOrWhiteSpace(id))
            materialProbeDetails.Text += "\n" + MaterialHomeText("observedExit") + ": " + (exit ?? MaterialHomeText("unknown"));
        AutomationProperties.SetHelpText(btnMaterialServer, materialProbeDetails.Text);
        ToolTip.SetTip(materialProbeDetails, MaterialHomeText("exitEstimate"));
    }

    private async Task TestMaterialLatencyAsync()
    {
        var start = _connection.Snapshot;
        if (_materialProbeBusy || !start.IsRunning || start.SelectedProfileId is not { Length: > 0 } id || !string.Equals(id, start.ProfileId)) return;
        _materialProbeBusy = true;
        RefreshMaterialServer(start);
        try
        {
            var result = await _connection.VerifyAsync();
            var now = _connection.Snapshot;
            if (result != null && now.CoreEpoch == start.CoreEpoch && now.SelectedProfileId == id)
                _lastMaterialProbe = (now.CoreEpoch, id, result.Time);
        }
        finally
        {
            _materialProbeBusy = false;
            if (_attached && ArasThemeManager.IsMaterialActive) RefreshMaterialServer(_connection.Snapshot);
        }
    }

    private static string MaterialHomeText(string key)
    {
        var fa = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa";
        return key switch
        {
            "today" => fa ? "مصرف امروز از طریق پراکسی" : "Today via proxy",
            "details" => fa ? "جزئیات اتصال و مصرف" : "Connection & usage details",
            "logs" => fa ? "مشاهدهٔ گزارش‌ها" : "View logs",
            "download" => fa ? "دریافت" : "Download",
            "upload" => fa ? "ارسال" : "Upload",
            "timeout" => fa ? "بی‌پاسخ" : "Timeout",
            "measurementOff" => fa ? "نمایش سرعت در تنظیمات خاموش است" : "Live speed is off in settings",
            "noHistory" => fa ? "ذخیرهٔ سابقهٔ مصرف خاموش است" : "Traffic history is off",
            "observedExit" => fa ? "خروجی همین درخواست آزمایشی" : "Exit for this test request",
            "exitEstimate" => fa ? "کشور تخمینی است. این آزمایش تابع قوانین مسیریابی فعلی است و خروجیِ پیکربندی‌شده را تأیید نمی‌کند."
                : "Country is an estimate. This test follows the current routing rules and does not confirm the configured exit.",
            "unknown" => fa ? "نامشخص" : "Unknown",
            "noData" => fa ? "هنوز داده‌ای دریافت نشده" : "No traffic measurements yet",
            "select" => fa ? "انتخاب سرور" : "Select a server",
            "openConfigs" => fa ? "باز کردن فهرست پیکربندی‌ها" : "Open configurations",
            "latency" => fa ? "آزمایش تأخیر" : "Test latency",
            "failed" => fa ? "اتصال ناموفق" : "Couldn’t connect",
            "connecting" => fa ? "در حال اتصال…" : "Connecting…",
            "connected" => fa ? "متصل" : "Connected",
            _ => fa ? "قطع" : "Disconnected"
        };
    }

    private async void TxtRunningServerDisplay_Tapped(object? sender, Avalonia.Input.TappedEventArgs e)
    {
        if (ArasThemeManager.IsMaterialActive) return; // The Material-native button owns focus, input and automation.
        await HandleServerCardAsync(openConfigsIfEmpty: false);
    }

    private async Task HandleServerCardAsync(bool openConfigsIfEmpty)
    {
        if (openConfigsIfEmpty && string.IsNullOrWhiteSpace(_connection.Snapshot.SelectedProfileId) &&
            TopLevel.GetTopLevel(this) is MainWindow main)
        {
            main.ShowServerConfigurations();
            return;
        }
        await _connection.VerifyAsync();
    }

}
