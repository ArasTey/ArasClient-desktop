using System.Text.RegularExpressions;
using DialogHostAvalonia;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Views;

public partial class StatusBarView : ReactiveUserControl<StatusBarViewModel>
{
    private static Config _config;
    private bool _isToggling;
    private bool _isUpdatingSubs;
    private int _pasteFeedbackVersion;
    private DateTime? _connectedSinceUtc;
    private readonly DispatcherTimer _sessionTimer;
    private readonly Action<string> _onThemeChanged;

    public StatusBarView()
    {
        InitializeComponent();

        _config = ConfigTextHandler.Config;

        brdActiveNode.Tapped += TxtRunningServerDisplay_Tapped;
        btnConnectOrb.Clicked += BtnConnectOrb_Click;
        menuQuickPasteConfig.Click += BtnQuickPasteConfig_Click;
        menuQuickUpdateSubs.Click += BtnQuickUpdateSubs_Click;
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
        CoreManager.CoreStateChanged += _ => Dispatcher.UIThread.Post(UpdateConnectOrbVisual);

        if (Utils.IsNonWindows())
        {
            menuModePac.IsVisible = false;
        }

        _sessionTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _sessionTimer.Tick += (_, _) => UpdateSessionTimerText();

        _onThemeChanged = _ => Dispatcher.UIThread.Post(UpdateConnectOrbVisual);
        ArasThemeManager.ThemeChanged += _onThemeChanged;
        DetachedFromVisualTree += (_, _) =>
        {
            _sessionTimer.Stop();
            ArasThemeManager.ThemeChanged -= _onThemeChanged;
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
            this.OneWayBind(ViewModel, vm => vm.DownloadSpeedDisplay, v => v.txtSpeedProxyDisplay.Text, s => string.IsNullOrWhiteSpace(s) ? "0 B/s" : s).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.UploadSpeedDisplay, v => v.txtSpeedDirectDisplay.Text, s => string.IsNullOrWhiteSpace(s) ? "0 B/s" : s).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.DownloadTotalDisplay, v => v.txtDownloadLabel.Text, s => string.IsNullOrWhiteSpace(s) ? "Download" : s).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.UploadTotalDisplay, v => v.txtUploadLabel.Text, s => string.IsNullOrWhiteSpace(s) ? "Upload" : s).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableTun, v => v.togEnableTun.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedRouting, v => v.cmbRoutings2.SelectedItem).DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel!.DownloadSpeedBytes)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(b => sparkProxy.PushSpeed(b))
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel!.UploadSpeedBytes)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(b => sparkDirect.PushSpeed(b))
                .DisposeWith(disposables);

            this.WhenAnyValue(
                    x => x.ViewModel!.IsConnected,
                    x => x.ViewModel!.IsConnecting,
                    x => x.ViewModel!.ConnectionStatusText)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => UpdateConnectOrbVisual())
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel!.SelectedRouting)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(r =>
                {
                    var name = r?.Remarks?.Trim();
                    txtRoutingDisplay.Text = string.IsNullOrWhiteSpace(name) ? "Smart Bypass" : name;
                })
                .DisposeWith(disposables);

            this.WhenAnyValue(
                    x => x.ViewModel!.SystemProxySelected,
                    x => x.ViewModel!.BlSystemProxySet,
                    x => x.ViewModel!.BlSystemProxyPac,
                    x => x.ViewModel!.BlSystemProxyClear)
                .Subscribe(_ => Dispatcher.UIThread.Post(UpdateConnectOrbVisual))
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
                mi.Click += async (_, _) => await ApplyRoutingSelectionAsync(vm, captured);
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

    private async Task ApplyRoutingSelectionAsync(StatusBarViewModel vm, RoutingItem selected)
    {
        try
        {
            var dbItem = await ConfigDbQuery.GetRoutingItem(selected.Id) ?? selected;
            var res = await ConfigDbHandler.SetDefaultRouting(dbItem);
            if (res == 0)
            {
                await vm.RefreshRoutingsMenu();
                txtRoutingDisplay.Text = string.IsNullOrWhiteSpace(dbItem.Remarks) ? "Smart Bypass" : dbItem.Remarks.Trim();
                NoticeManager.Instance.SendMessageEx($"{ResUI.TipChangeRouting}: {dbItem.Remarks}");
                vm.ReloadRequested.Publish();
                if (TopLevel.GetTopLevel(this) is MainWindow mw)
                {
                    mw.ViewModel?.ReloadCmd?.Execute().Subscribe();
                }
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("ApplyRoutingSelection", ex);
        }
    }

    private static string FormatServerName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Contains("Invalid configuration", StringComparison.OrdinalIgnoreCase))
            return "Select a server";
        return raw.Replace("📊", "").Trim();
    }

    private static double ParseSpeedBytes(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        var m = Regex.Match(raw, @"([\d.]+)\s*([KMG]?B)", RegexOptions.IgnoreCase);
        if (!m.Success || !double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var val))
            return 0;
        return m.Groups[2].Value.ToUpperInvariant() switch
        {
            "GB" => val * 1024 * 1024 * 1024,
            "MB" => val * 1024 * 1024,
            "KB" => val * 1024,
            _ => val
        };
    }

    private void UpdateSessionTimerText()
    {
        if (_connectedSinceUtc is null)
        {
            brdSessionTimer.IsVisible = false;
            return;
        }
        var elapsed = DateTime.UtcNow - _connectedSinceUtc.Value;
        if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
        txtSessionTimer.Text = $"{(int)elapsed.TotalHours:D2}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
        brdSessionTimer.IsVisible = true;
    }

    private async void BtnQuickPasteConfig_Click(object? sender, RoutedEventArgs e)
    {
        AppEvents.AddServerViaClipboardRequested.Publish();
        var version = ++_pasteFeedbackVersion;
        txtSubscriptionSubtitle.Text = "Imported from clipboard";
        await Task.Delay(1400);
        if (_pasteFeedbackVersion == version)
        {
            txtSubscriptionSubtitle.Text = "Update subs · Paste config";
        }
    }

    private async void BtnQuickUpdateSubs_Click(object? sender, RoutedEventArgs e)
    {
        if (_isUpdatingSubs) return;
        var vm = ViewModel ?? DataContext as StatusBarViewModel ?? StatusBarViewModel.Instance;
        if (vm is null) return;

        try
        {
            _isUpdatingSubs = true;
            txtSubscriptionSubtitle.Text = "Updating subscriptions...";
            var useProxy = _config.SystemProxyItem.SysProxyType is ESysProxyType.ForcedChange or ESysProxyType.Pac;
            var cmd = useProxy ? vm.SubUpdateViaProxyCmd : vm.SubUpdateCmd;

            var tcs = new TaskCompletionSource<bool>();
            using var sub = cmd.Execute(RxVoid.Default).Subscribe(
                _ => { },
                ex => tcs.TrySetException(ex),
                () => tcs.TrySetResult(true));
            await tcs.Task;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("QuickUpdateSubs", ex);
        }
        finally
        {
            txtSubscriptionSubtitle.Text = "Update subs · Paste config";
            _isUpdatingSubs = false;
        }
    }

    private async void BtnConnectOrb_Click(object? sender, EventArgs e)
    {
        if (_isToggling) return;
        var vm = ViewModel ?? DataContext as StatusBarViewModel ?? StatusBarViewModel.Instance;
        if (vm is null) return;

        try
        {
            _isToggling = true;
            btnConnectOrb.IsEnabled = false;
            await vm.ToggleConnectionAsync();
        }
        finally
        {
            btnConnectOrb.IsEnabled = true;
            _isToggling = false;
            UpdateConnectOrbVisual();
        }
    }

    private async Task ApplyProxyModeAsync(ESysProxyType mode)
    {
        if (_isToggling) return;
        var vm = ViewModel ?? DataContext as StatusBarViewModel ?? StatusBarViewModel.Instance;
        if (vm is null) return;

        try
        {
            _isToggling = true;
            btnConnectOrb.IsEnabled = false;
            var connecting = mode is ESysProxyType.ForcedChange or ESysProxyType.Pac;
            if (connecting)
            {
                var hasServer = !string.IsNullOrWhiteSpace(_config?.IndexId)
                    && !string.IsNullOrWhiteSpace(vm.RunningServerDisplay)
                    && !vm.RunningServerDisplay.Contains("Invalid configuration", StringComparison.OrdinalIgnoreCase);
                if (!hasServer)
                {
                    NoticeManager.Instance.Enqueue("Please select a valid server in Configs first");
                    UpdateConnectOrbVisual();
                    return;
                }
                btnConnectOrb.IsConnecting = true;
                txtConnectStatus.Text = "Connecting...";
                SetStatusDot("ArasStatusConnectingBrush");
                if (!CoreManager.Instance.IsCoreRunning && TopLevel.GetTopLevel(this) is MainWindow mw)
                {
                    mw.ViewModel?.ReloadCmd?.Execute().Subscribe();
                    for (int w = 0; w < 10 && !CoreManager.Instance.IsCoreRunning; w++)
                    {
                        await Task.Delay(150);
                    }
                }
                if (!CoreManager.Instance.IsCoreRunning)
                {
                    NoticeManager.Instance.Enqueue("Core failed to start — check server config or logs");
                    btnConnectOrb.IsConnecting = false;
                    UpdateConnectOrbVisual();
                    return;
                }
            }
            var startedAt = DateTime.UtcNow;
            var cmd = mode switch
            {
                ESysProxyType.ForcedChange => vm.SystemProxySetCmd,
                ESysProxyType.Pac => vm.SystemProxyPacCmd,
                ESysProxyType.Unchanged => vm.SystemProxyNothingCmd,
                _ => vm.SystemProxyClearCmd
            };
            var tcs = new TaskCompletionSource<bool>();
            using var sub = cmd.Execute(RxVoid.Default).Subscribe(
                _ => { },
                ex => tcs.TrySetException(ex),
                () => tcs.TrySetResult(true));
            await tcs.Task;
            if (connecting)
            {
                var elapsed = (DateTime.UtcNow - startedAt).TotalMilliseconds;
                if (elapsed < 850) await Task.Delay((int)(850 - elapsed));
            }
            btnConnectOrb.IsConnecting = false;
            UpdateConnectOrbVisual();
        }
        catch (Exception ex)
        {
            Logging.SaveLog("ConnectOrb_Toggle", ex);
        }
        finally
        {
            btnConnectOrb.IsConnecting = false;
            btnConnectOrb.IsEnabled = true;
            _isToggling = false;
        }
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

    private static string FormatRunningInfo(string? raw)
    {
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
        if (!lanOff && Application.Current?.Resources.TryGetValue("ArasStatusConnectedBrush", out var cb) == true && cb is Avalonia.Media.IBrush cBrush)
        {
            icoLanStatus.Foreground = cBrush;
        }
        else if (Application.Current?.Resources.TryGetValue("ArasTextSecondaryBrush", out var sb) == true && sb is Avalonia.Media.IBrush sBrush)
        {
            icoLanStatus.Foreground = sBrush;
        }
        ToolTip.SetTip(icoLanStatus, lanOff ? "LAN proxy is off" : $"LAN proxy active ({lanPart})");
    }

    private void UpdateConnectOrbVisual()
    {
        var vm = ViewModel ?? DataContext as StatusBarViewModel ?? StatusBarViewModel.Instance;
        var current = _config.SystemProxyItem.SysProxyType;
        var isConnecting = vm?.IsConnecting == true;
        var isConnected = vm?.IsConnected == true;

        btnConnectOrb.IsConnecting = isConnecting;
        btnConnectOrb.IsConnected = isConnected;
        orbPulseRing.Classes.Set("connected", isConnected);
        orbPulseRingSecondary.Classes.Set("connected", isConnected);

        brdTunAdminBadge.IsVisible = Utils.IsWindows() && !Utils.IsAdministrator();

        SetStatusDot(isConnecting
            ? "ArasStatusConnectingBrush"
            : (isConnected ? "ArasStatusConnectedBrush" : "ArasStatusDisconnectedBrush"));

        if (isConnected)
        {
            _connectedSinceUtc ??= DateTime.UtcNow;
            if (!_sessionTimer.IsEnabled) _sessionTimer.Start();
            UpdateSessionTimerText();
        }
        else
        {
            _connectedSinceUtc = null;
            _sessionTimer.Stop();
            brdSessionTimer.IsVisible = false;
        }

        txtConnectStatus.Text = !string.IsNullOrWhiteSpace(vm?.ConnectionStatusText)
            ? vm!.ConnectionStatusText
            : (isConnected ? "Connected" : "Disconnected");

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

    private void TxtRunningServerDisplay_Tapped(object? sender, Avalonia.Input.TappedEventArgs e)
    {
        var vm = ViewModel ?? DataContext as StatusBarViewModel ?? StatusBarViewModel.Instance;
        vm?.TestServerAvailability();
    }
}
