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
    private bool _attached;
    private Window? _owner;
    private readonly List<Visual> _visibilityAncestors = new();
    private DateTimeOffset? _connectedSinceUtc;
    private readonly DispatcherTimer _sessionTimer;
    private readonly Action<string> _onThemeChanged;

    public StatusBarView()
    {
        InitializeComponent();

        _config = ConfigTextHandler.Config;

        brdActiveNode.Tapped += TxtRunningServerDisplay_Tapped;
        btnMaterialServer.Click += async (_, _) => await HandleServerCardAsync(openConfigsIfEmpty: true);
        SizeChanged += (_, _) => txtConnectStatus.Classes.Set("narrow", Bounds.Width is > 0 and < 320);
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
            this.OneWayBind(ViewModel, vm => vm.RunningInfoDisplay, v => v.txtRunningInfoDisplay.Text, FormatRunningInfo).DisposeWith(disposables);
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

        var activeId = vm.SelectedRouting?.Id ?? items.FirstOrDefault(t => t.IsActive)?.Id;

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
                var isSelected = (!string.IsNullOrEmpty(activeId) && item.Id == activeId) || item.IsActive;
                var mi = new MenuItem
                {
                    Header = isSelected ? $"✓  {item.Remarks}" : $"    {item.Remarks}"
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
        var manageItem = new MenuItem { Header = "Manage Routing Rules..." };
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
        if (!state.IsRunning || string.IsNullOrEmpty(state.ProfileId) || update.IndexId != state.ProfileId)
            return;

        // The PattN event carries integer decimal kilobytes per second, not raw bytes.
        // Use that original typed signal; do not parse localized labels or invent precision.
        SetTraffic(ToObservedBytes(update.ProxyDown, update.DirectDown),
            ToObservedBytes(update.ProxyUp, update.DirectUp),
            Math.Max(0, update.TodayDown), Math.Max(0, update.TodayUp));
    }

    private static long ToObservedBytes(long proxy, long direct)
    {
        const long limit = long.MaxValue / 1000;
        var sum = Math.Clamp(proxy, 0, limit) + Math.Clamp(direct, 0, limit);
        return Math.Min(sum, limit) * 1000;
    }

    private void SetTraffic(long download, long upload, long totalDownKb, long totalUpKb)
    {
        txtSpeedProxyDisplay.Text = FormatSpeed(download);
        txtSpeedDirectDisplay.Text = FormatSpeed(upload);
        txtDownloadLabel.Text = totalDownKb > 0 ? $"Download · {Utils.HumanFy(totalDownKb)}" : "Download";
        txtUploadLabel.Text = totalUpKb > 0 ? $"Upload · {Utils.HumanFy(totalUpKb)}" : "Upload";
        sparkProxy.PushSpeed(download);
        sparkDirect.PushSpeed(upload);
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

    private Task ApplyProxyModeAsync(ESysProxyType mode)
        => _connection.SetProxyModeAsync(mode);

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
        homeDashboard.Classes.Set("m3Home", material);
        SetMaterialHomeDensity();
        MaterialActionLabels.Apply(togEnableTun, MaterialAction.Tun, material);
        heroSurface.Classes.Set("tonalMotion", material && ArasMotionPreferences.CanAnimate(this));
        heroSurface.Classes.Set("connecting", material && isConnecting);
        heroSurface.Classes.Set("connected", material && isConnected && !isConnecting);
        heroSurface.Classes.Set("failed", material && failed);
        btnConnectOrb.MaterialError = material && failed;
        // The slot is only reserved in Material. Legacy horizontal rows keep their original
        // collapsed-child spacing when there is no live session.
        timerSlot.Height = material ? 21 : double.NaN;
        timerSlot.IsVisible = material || state.RunningSinceUtc is not null;
        materialServerGlobe.IsVisible = btnMaterialServer.IsVisible = material;
        // Re-evaluate the empty-state hint even when a theme or server changes
        // without emitting a new latency reading.
        txtRunningInfoDisplay.Text = FormatRunningInfo(vm?.RunningInfoDisplay);
        ToolTip.SetTip(brdActiveNode, material && !hasProfile
            ? MaterialHomeText("select") : "Tap to test server latency");
        if (material)
            AutomationProperties.SetName(btnMaterialServer,
                !hasProfile ? MaterialHomeText("select") :
                MaterialHomeText("latency") + ": " + txtRunningServerDisplay.Text);

        btnProxyModeMore.IsEnabled = !state.IsBusy;
        btnRoutingRow.IsEnabled = !state.IsBusy;
        togEnableTun.IsEnabled = !state.IsBusy;
        btnConnectOrb.IsEnabled = vm is not null && state.CanToggle;
        btnConnectOrb.IsConnecting = isConnecting;
        btnConnectOrb.IsConnected = isConnected;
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
            sparkProxy.ResetHistory();
            sparkDirect.ResetHistory();
            SetTraffic(0, 0, 0, 0);
        }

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

        menuModeSet.Header = current == ESysProxyType.ForcedChange ? "✓  System Proxy" : "    System Proxy";
        menuModeClear.Header = current == ESysProxyType.ForcedClear ? "✓  Clear Proxy" : "    Clear Proxy";
        menuModeNothing.Header = current == ESysProxyType.Unchanged ? "✓  Manual" : "    Manual";
        menuModePac.Header = current == ESysProxyType.Pac ? "✓  PAC" : "    PAC";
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
        homeDashboard.Classes.Set("roomy", ArasThemeManager.IsMaterialActive &&
            b is { Height: >= 750, Width: > 0 and < 860 });
    }

    private static string MaterialHomeText(string key)
    {
        var fa = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa";
        return key switch
        {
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
