using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using ArasClient.Desktop.Motion;
using DialogHostAvalonia;
using ArasClient.Desktop.Base;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Manager;

namespace ArasClient.Desktop.Views;

public partial class MainWindow : WindowBase<MainWindowViewModel>
{
    private static Config _config;
    private CheckUpdateView? _checkUpdateView;
    private BackupAndRestoreView? _backupAndRestoreView;
    private bool _blCloseByUser = false;

    private MsgView? _msgView;
    private ProfilesView? _profilesView;
    private ClashConnectionsView? _clashConnectionsView;
    private ClashProxiesView? _clashProxiesView;
    private bool _isCompactMode = true;
    private int _compactTab = 1; // 0 = Home, 1 = Configs (default like V2Box), 2 = Logs
    private bool _isCompactUpdatingSubs = false;
    private readonly PattnConnectionPresentation _connection = PattnConnectionPresentation.Instance;
    private readonly IDisposable _connectionAttachment;
    private MainWindowViewModel? _attachedConnectionViewModel;
    private SubscriptionWorkflowView? _subscriptionWorkflowView;
    private bool _subscriptionWorkflowOpen;
    private bool _layoutReady, _settingsOpen, _navClosed;
    private int _layoutTab = -1;
    private EGirdOrientation _preferredOrientation;
    private SingleReplaceableDisposable? _activeLayoutBindings;
    private readonly SurfaceEntrance _homeEntrance, _profilesEntrance, _logsEntrance;
    private readonly Button[] _navButtons;

    public MainWindow()
    {
        InitializeComponent();
        _navButtons = [btnNavHome, btnNavConfigs, btnNavLogs, btnNavSettings];
        foreach (var button in _navButtons) button.KeyDown += CompactNavButton_KeyDown;

        _homeEntrance = new(contentStatusBarView);
        _profilesEntrance = new(tabProfiles);
        _logsEntrance = new(tabDockPanel);
        // Bounds are arranged by the real layout (font, localised labels, and DPI), not constants.
        navTrack.LayoutUpdated += NavTrackLayoutUpdated;
        Closed += NavigationClosed;
        Activated += (_, _) => ArasThemeManager.RefreshInteractionMotion();
        _config = ConfigTextHandler.Config;
        stageNotice.OpenLoggedNotice += ShowConnectionLogs;

        KeyDown += MainWindow_KeyDown;
        menuSettingsSetUWP.Click += MenuSettingsSetUWP_Click;
        menuPromotion.Click += MenuPromotion_Click;
        menuCheckUpdate.Click += MenuCheckUpdate_Click;
        btnNewUpdate.Click += MenuCheckUpdate_Click;
        menuBackupAndRestore.Click += MenuBackupAndRestore_Click;
        menuClose.Click += MenuClose_Click;
        cMenuBackup.Click += MenuBackupAndRestore_Click;
        menuSubscriptionWorkflow.Click += async (_, _) => await ShowSubscriptionWorkflowAsync();
        cMenuSubscriptionWorkflow.Click += async (_, _) => await ShowSubscriptionWorkflowAsync();
        menuSupportPattn.Click += async (_, _) => await ShowPattnSupportAsync();
        cMenuSupportPattn.Click += async (_, _) => await ShowPattnSupportAsync();
        cMenuCheckUpdate.Click += MenuCheckUpdate_Click;
        cMenuExit.Click += MenuClose_Click;

        btnNavHome.Click += (_, _) => SetCompactTab(0);
        btnNavConfigs.Click += (_, _) => SetCompactTab(1);
        btnNavLogs.Click += (_, _) => SetCompactTab(2);
        btnNavSettings.Click += (_, _) =>
        {
            if (!_settingsOpen) ViewModel?.OptionSettingCmd?.Execute().Subscribe();
        };
        btnCompactConnect.Click += BtnCompactConnect_Click;
        _connection.SnapshotChanged += UpdateCompactConnectVisual;
        _connectionAttachment = this.WhenAnyValue(w => w.ViewModel).Subscribe(AttachConnection);
        UpdateCompactConnectVisual();
        btnCompactUpdateSubs.Click += BtnCompactUpdateSubs_Click;
        btnWinMinimize.Click += (_, _) => WindowState = WindowState.Minimized;
        btnWinClose.Click += (_, _) => Close();
        brdWindowDragArea.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); };
        brdCompactTopBar.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.Source is not Button) BeginMoveDrag(e); };
        SizeChanged += MainWindow_SizeChanged;
        OptionSettingView.SettingsOpenChanged += OnSettingsOpenChanged;
        ArasThemeManager.ThemeChanged += OnMainThemeChanged;
        ApplyMaterialChrome();
        UpdateCrystalAmbient();

        this.WhenActivated(disposables =>
        {
            //servers
            this.BindCommand(ViewModel, vm => vm.AddVmessServerCmd, v => v.menuAddVmessServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddVlessServerCmd, v => v.menuAddVlessServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddShadowsocksServerCmd, v => v.menuAddShadowsocksServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSocksServerCmd, v => v.menuAddSocksServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddHttpServerCmd, v => v.menuAddHttpServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddTrojanServerCmd, v => v.menuAddTrojanServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddHysteria2ServerCmd, v => v.menuAddHysteria2Server).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddTuicServerCmd, v => v.menuAddTuicServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddWireguardServerCmd, v => v.menuAddWireguardServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddAnytlsServerCmd, v => v.menuAddAnytlsServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddNaiveServerCmd, v => v.menuAddNaiveServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddMasqueServerCmd, v => v.menuAddMasqueServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddAetherServerCmd, v => v.menuAddAetherServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AetherKeysCmd, v => v.menuAetherKeys).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddCustomServerCmd, v => v.menuAddCustomServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddCustomOutboundServerCmd, v => v.menuAddCustomOutboundServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddPolicyGroupServerCmd, v => v.menuAddPolicyGroupServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddProxyChainServerCmd, v => v.menuAddProxyChainServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaClipboardCmd, v => v.menuAddServerViaClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaScanCmd, v => v.menuAddServerViaScan).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddServerViaImageCmd, v => v.menuAddServerViaImage).DisposeWith(disposables);

            //sub
            this.BindCommand(ViewModel, vm => vm.SubSettingCmd, v => v.menuSubSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateCmd, v => v.menuSubUpdate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateViaProxyCmd, v => v.menuSubUpdateViaProxy).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubGroupUpdateCmd, v => v.menuSubGroupUpdate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubGroupUpdateViaProxyCmd, v => v.menuSubGroupUpdateViaProxy).DisposeWith(disposables);

            //setting
            this.BindCommand(ViewModel, vm => vm.OptionSettingCmd, v => v.menuOptionSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RoutingSettingCmd, v => v.menuRoutingSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.DNSSettingCmd, v => v.menuDNSSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.FullConfigTemplateCmd, v => v.menuFullConfigTemplate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GlobalHotkeySettingCmd, v => v.menuGlobalHotkeySetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RebootAsAdminCmd, v => v.menuRebootAsAdmin).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ClearServerStatisticsCmd, v => v.menuClearServerStatistics).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.OpenTheFileLocationCmd, v => v.menuOpenTheFileLocation).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RegionalPresetDefaultCmd, v => v.menuRegionalPresetsDefault).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RegionalPresetRussiaCmd, v => v.menuRegionalPresetsRussia).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RegionalPresetIranCmd, v => v.menuRegionalPresetsIran).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RegionalPresetChinaCmd, v => v.menuRegionalPresetsChina).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.ReloadCmd, v => v.menuReload).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlReloadEnabled, v => v.menuReload.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.BlNewUpdate, v => v.btnNewUpdate.IsVisible).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.AddServerViaClipboardCmd, v => v.cMenuAddClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubSettingCmd, v => v.cMenuSubSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateCmd, v => v.cMenuSubUpdate).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubUpdateViaProxyCmd, v => v.cMenuSubUpdateProxy).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.OptionSettingCmd, v => v.cMenuOptionSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RoutingSettingCmd, v => v.cMenuRoutingSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.DNSSettingCmd, v => v.cMenuDnsSetting).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ReloadCmd, v => v.cMenuReload).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.StatusBarViewModel, v => v.contentStatusBarView.Content).DisposeWith(disposables);

            var layoutBindings = _activeLayoutBindings = new SingleReplaceableDisposable().DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel.MainGirdOrientation)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(orientation =>
                {
                    UpdateLayout(orientation, layoutBindings);
                })
                .DisposeWith(disposables);

            ViewModel.ReadTextFromClipboardInteraction.RegisterHandler(async interaction =>
            {
                var result = await AvaUtils.GetClipboardData(this);
                interaction.SetOutput(result);
            }).DisposeWith(disposables);

            ViewModel.ScanScreenInteraction.RegisterHandler(async interaction =>
            {
                ShowHideWindow(false);
                await Task.Delay(200);
                var result = QRCodeAvaloniaUtils.CaptureScreen();
                ShowHideWindow(true);
                interaction.SetOutput(result);
            }).DisposeWith(disposables);

            ViewModel.BrowseImageFileInteraction.RegisterHandler(async interaction =>
            {
                var result = await UI.OpenFileDialog(null);
                interaction.SetOutput(result);
            }).DisposeWith(disposables);

            ViewModel.ShowHideWindowInteraction.RegisterHandler(interaction =>
            {
                ShowHideWindow(interaction.Input);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            AppEvents.DesktopNoticeRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(stageNotice.Publish)
              .DisposeWith(disposables);

            AppEvents.AppExitRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(_ => StorageUI())
              .DisposeWith(disposables);

            AppEvents.ShutdownRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(Shutdown)
              .DisposeWith(disposables);
        });

        if (Utils.IsWindows())
        {
            Title = "ArasClient";

            if (!Design.IsDesignMode)
            {
                ThreadPool.RegisterWaitForSingleObject(Program.ProgramStarted, OnProgramStarted, null, -1, false);
                HotkeyManager.Instance.Init(_config, OnHotkeyHandler);
            }
        }
        else
        {
            Title = "ArasClient";
            menuAddServerViaScan.IsVisible = false;
            cMenuPlusScan.IsVisible = false;
        }

        if (_config.UiItem.AutoHideStartup && Utils.IsWindows())
        {
            WindowState = WindowState.Minimized;
        }

        AddHelpMenuItem();
        PopulateCompactThemeMenu();
    }

    #region Event

    private void OnProgramStarted(object state, bool timeout)
    {
        Dispatcher.UIThread.Post(() =>
                ShowHideWindow(true),
            DispatcherPriority.Default);
    }

    private void OnHotkeyHandler(EGlobalHotkey e)
    {
        switch (e)
        {
            case EGlobalHotkey.ShowForm:
                Dispatcher.UIThread.Post(() => ShowHideWindow(null));
                break;

            case EGlobalHotkey.SystemProxyClear:
            case EGlobalHotkey.SystemProxySet:
            case EGlobalHotkey.SystemProxyUnchanged:
            case EGlobalHotkey.SystemProxyPac:
                var mode = (ESysProxyType)((int)e - 1);
                Dispatcher.UIThread.Post(async () => await _connection.SetProxyModeAsync(mode));
                break;
        }
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        if (_blCloseByUser)
        {
            return;
        }

        Logging.SaveLog("OnClosing -> " + e.CloseReason.ToString());

        switch (e.CloseReason)
        {
            case WindowCloseReason.OwnerWindowClosing or WindowCloseReason.WindowClosing:
                e.Cancel = true;
                ShowHideWindow(false);
                break;

            case WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown:
                await ArasThemeManager.FlushSelectionAsync();
                await AppManager.Instance.AppExitAsync(false);
                break;
        }

        base.OnClosing(e);
    }

    private async void MainWindow_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None &&
            e.Source is not (TextBox or ComboBox) && stageNotice.Dismiss()) { e.Handled = true; return; }
        if (e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta)
        {
            switch (e.Key)
            {
                case Key.V:
                    await AddServerViaClipboardAsync();
                    break;

                case Key.S:
                    await ScanScreenTaskAsync();
                    break;
            }
        }
        else
        {
            if (e.Key == Key.F5)
            {
                ViewModel?.Reload();
            }
        }
    }

    private void MenuPromotion_Click(object? sender, RoutedEventArgs e)
    {
        ProcUtils.ProcessStart($"{Utils.Base64Decode(Global.PromotionUrl)}?t={DateTime.Now.Ticks}");
    }

    private void MenuSettingsSetUWP_Click(object? sender, RoutedEventArgs e)
    {
        ProcUtils.ProcessStart(Utils.GetBinPath("EnableLoopback.exe"));
    }

    public async Task AddServerViaClipboardAsync()
    {
        var clipboardData = await AvaUtils.GetClipboardData(this);
        if (clipboardData.IsNotEmpty() && ViewModel != null)
        {
            await ViewModel.AddServerViaClipboardAsync(clipboardData);
        }
    }

    public async Task ScanScreenTaskAsync()
    {
        ShowHideWindow(false);

        await Task.Delay(200);

        var bytes = QRCodeAvaloniaUtils.CaptureScreen();
        if (bytes != null && ViewModel != null)
        {
            await ViewModel.ScanScreenResult(bytes);
        }

        ShowHideWindow(true);
    }

    private void MenuCheckUpdate_Click(object? sender, RoutedEventArgs e)
    {
        _checkUpdateView ??= new CheckUpdateView();
        _checkUpdateView.ViewModel = ViewModel?.CheckUpdateViewModel;
        DialogHost.Show(_checkUpdateView);

        AppEvents.HasUpdateNotified.Publish(false);
    }

    private void MenuBackupAndRestore_Click(object? sender, RoutedEventArgs e)
    {
        _backupAndRestoreView ??= new BackupAndRestoreView();
        _backupAndRestoreView.ViewModel = ViewModel?.BackupAndRestoreViewModel;
        DialogHost.Show(_backupAndRestoreView);
    }

    internal async Task ShowSubscriptionWorkflowAsync()
    {
        var model = ViewModel?.SubscriptionWorkflowViewModel;
        if (model is null || _subscriptionWorkflowOpen) return;
        _subscriptionWorkflowOpen = true;
        try
        {
            _subscriptionWorkflowView ??= new SubscriptionWorkflowView();
            _subscriptionWorkflowView.ViewModel = model;
            await DialogHost.Show(_subscriptionWorkflowView);
        }
        catch (InvalidOperationException ex)
        {
            // An already-open DialogHost remains authoritative; do not queue another modal.
            Logging.SaveLog("ShowSubscriptionWorkflow", ex);
        }
        finally
        {
            _subscriptionWorkflowOpen = false;
        }
    }

    private async Task ShowPattnSupportAsync()
    {
        try
        {
            await new DonateWindow().ShowDialog(this);
        }
        catch (InvalidOperationException ex)
        {
            Logging.SaveLog("ShowPattnSupport", ex);
        }
    }

    private async void MenuClose_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (await UI.ShowYesNo(ResUI.menuExitTips) != ButtonResult.Yes)
            {
                return;
            }

            _blCloseByUser = true;
            StorageUI();

            await ArasThemeManager.FlushSelectionAsync();
            await AppManager.Instance.AppExitAsync(true);
        }
        catch
        {
            // Ignore
        }
    }

    private void Shutdown(bool obj)
    {
        if (obj is bool b && _blCloseByUser == false)
        {
            _blCloseByUser = b;
        }
        StorageUI();
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            HotkeyManager.Instance.Dispose();
            desktop.Shutdown();
        }
    }

    #endregion Event

    #region UI

    public void ShowHideWindow(bool? blShow)
    {
        var bl = blShow ??
                    (Utils.IsLinux() || Utils.IsMacOS()
                    ? (!AppManager.Instance.ShowInTaskbar ^ (WindowState == WindowState.Minimized))
                    : !AppManager.Instance.ShowInTaskbar);
        if (bl)
        {
            Show();
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();
            Focus();
        }
        else
        {
            if (Utils.IsLinux() && _config.UiItem.Hide2TrayWhenClose == false)
            {
                WindowState = WindowState.Minimized;
                return;
            }

            foreach (var ownedWindow in OwnedWindows)
            {
                ownedWindow.Close();
            }
            Hide();
        }

        AppManager.Instance.ShowInTaskbar = bl;
    }

    protected override void OnLoaded(object? sender, RoutedEventArgs e)
    {
        base.OnLoaded(sender, e);
        ApplyResponsiveMode(Bounds.Width > 0 ? Bounds.Width : Width);
        if (_config.UiItem.AutoHideStartup)
        {
            ShowHideWindow(false);
        }
    }

    private void MainWindow_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (_layoutReady && (e.NewSize.Width < 860) != _isCompactMode && _activeLayoutBindings is { } bindings)
        {
            // Reconfigure the pane arrangement only at the structural breakpoint, not during ordinary dragging.
            UpdateLayout(_preferredOrientation, bindings, e.NewSize.Width);
        }
        else ApplyResponsiveMode(e.NewSize.Width);
    }

    private void SetCompactTab(int tabIndex)
    {
        if (_compactTab == tabIndex || !_isCompactMode || _settingsOpen) return;
        var previous = _compactTab;
        _compactTab = tabIndex;
        ApplyResponsiveMode(Bounds.Width > 0 ? Bounds.Width : Width);
        // Outgoing pages stop taking input immediately. All three are retained in the tree.
        var enter = tabIndex switch { 0 => _homeEntrance, 1 => _profilesEntrance, _ => _logsEntrance };
        enter.Play(tabIndex > previous ? 10 : -10, false, ArasMotionTokens.Page);
    }

    internal void ShowServerConfigurations()
    {
        if (_isCompactMode) SetCompactTab(1);
        else if (_preferredOrientation == EGirdOrientation.Tab) tabStripV.SelectedIndex = 0;

        // A UserControl is not a keyboard target. Focus the actual filter in the
        // visible profile workspace after its tab/split layout has been attached.
        Dispatcher.UIThread.Post(() =>
        {
            if (_profilesView is { IsEffectivelyVisible: true } view)
                view.FindControl<TextBox>("txtServerFilter")?.Focus();
        }, DispatcherPriority.Input);
    }

    internal void ShowConnectionLogs()
    {
        if (_isCompactMode) SetCompactTab(2);
        else
        {
            var tabs = _preferredOrientation == EGirdOrientation.Horizontal ? tabStripH : tabStripV;
            if (tabs.IsEffectivelyVisible) tabs.SelectedIndex = _preferredOrientation == EGirdOrientation.Tab ? 1 : 0;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (_msgView is { IsEffectivelyVisible: true } view)
                view.FindControl<Control>("cmbMsgFilter")?.Focus();
        }, DispatcherPriority.Input);
    }

    private void ApplyResponsiveMode(double width, bool force = false)
    {
        var compact = (width > 0 ? width : Width > 0 ? Width : 430) < 860;
        bool geometryChanged = force || !_layoutReady || compact != _isCompactMode;
        if (!geometryChanged && _layoutTab == _compactTab) return;
        _layoutReady = true;
        _layoutTab = _compactTab;
        _isCompactMode = compact;
        if (geometryChanged)
        {
            _homeEntrance.Rest();
            _profilesEntrance.Rest();
            _logsEntrance.Rest();
        }
        _profilesView?.SetCompactMode(_isCompactMode);
        if (contentStatusBarView.Content is StatusBarView sbv)
        {
            var hdr = sbv.FindControl<StackPanel>("pnlBrandHeader");
            if (hdr != null) hdr.IsVisible = !_isCompactMode;
        }

        if (_isCompactMode)
        {
            // Leave room for detached floating iOS 26 top pills (60px) while letting content glide beneath bottom glass bars
            rootDock.Margin = new Thickness(12, 62, 12, _compactTab == 0 ? 78 : 138);
            brdCompactTopBar.IsVisible = true;
            pnlCompactBottomStack.IsVisible = true;
            brdCompactBottomNav.IsVisible = true;
            brdDesktopTopBar.IsVisible = false;

            SyncNavigation(geometryChanged);

            // Show docked LiquidGlass Connect Pill on Configs & Logs tabs (Home already has the Hero LiquidGlass Orb)
            brdCompactConnectBar.IsVisible = _compactTab != 0;

            if (_compactTab == 0)
            {
                // Full-width Home Dashboard (Connect Orb, Active Node, Traffic, TUN, Routing)
                contentStatusBarView.IsVisible = true;
                contentStatusBarView.Width = double.NaN;
                contentStatusBarView.Margin = new Thickness(0);
                DockPanel.SetDock(contentStatusBarView, Dock.Top);
                workspaceDock.IsVisible = false;
            }
            else
            {
                contentStatusBarView.IsVisible = false;
                workspaceDock.IsVisible = true;
                gridMain.IsVisible = true;

                // Single-pane full-width inside gridMain
                if (gridMain.ColumnDefinitions.Count != 1 || gridMain.RowDefinitions.Count != 1)
                {
                    gridMain.ColumnDefinitions = new ColumnDefinitions("*");
                    gridMain.RowDefinitions = new RowDefinitions("*");
                }
                Grid.SetColumn(tabProfiles, 0);
                Grid.SetRow(tabProfiles, 0);
                Grid.SetColumn(tabDockPanel, 0);
                Grid.SetRow(tabDockPanel, 0);
                gridSplitter.IsVisible = false;

                if (_compactTab == 2 && tabContent.Content is null)
                    tabContent.Content = GetMsgView();
                tabProfiles.IsVisible = _compactTab == 1;
                tabDockPanel.IsVisible = _compactTab == 2;
            }
        }
        else
        {
            // Wide Desktop Layout: Left Command Rail + Desktop Menu + Split Workspace
            rootDock.Margin = new Thickness(10);
            brdCompactTopBar.IsVisible = false;
            pnlCompactBottomStack.IsVisible = false;
            brdCompactBottomNav.IsVisible = false;
            brdCompactConnectBar.IsVisible = false;
            // This toolbar is never visible in compact mode. Construct its selectors on first wide use.
            conTheme.Content ??= new ThemeSettingView();
            brdDesktopTopBar.IsVisible = true;

            contentStatusBarView.IsVisible = true;
            contentStatusBarView.Width = 272;
            contentStatusBarView.Margin = new Thickness(0, 0, 10, 0);
            DockPanel.SetDock(contentStatusBarView, Dock.Left);

            workspaceDock.IsVisible = true;
            gridMain.IsVisible = true;
            tabProfiles.IsVisible = _preferredOrientation != EGirdOrientation.Tab;
            tabDockPanel.IsVisible = true;
            // UpdateLayout owns the selected desktop orientation and saved splitter sizes.
            gridSplitter.IsVisible = _preferredOrientation != EGirdOrientation.Tab;
        }
    }

    private Button SelectedNavigation => _settingsOpen ? btnNavSettings :
        _compactTab switch { 0 => btnNavHome, 1 => btnNavConfigs, _ => btnNavLogs };

    private void SyncNavigation(bool snap)
    {
        var selected = SelectedNavigation;
        btnNavHome.Classes.Set("active", selected == btnNavHome);
        btnNavConfigs.Classes.Set("active", selected == btnNavConfigs);
        btnNavLogs.Classes.Set("active", selected == btnNavLogs);
        btnNavSettings.Classes.Set("active", selected == btnNavSettings);
        if (brdCompactBottomNav.IsVisible && selected.Bounds.Width > 0)
            navInk.SetAnchor(selected.Bounds, snap);
    }

    private void NavTrackLayoutUpdated(object? sender, EventArgs e)
    {
        if (!_isCompactMode || _navClosed) return;
        var bounds = SelectedNavigation.Bounds;
        // Only reposition on a real geometry change; animation frames never invalidate layout.
        if (bounds.Width > 0 && navInk.Anchor != bounds) navInk.SetAnchor(bounds, true);
    }

    private void OnSettingsOpenChanged(bool isOpen)
    {
        // Window.Opened/Closed are UI-thread events. A queued stale open must not win over a close.
        _settingsOpen = isOpen;
        if (_isCompactMode) SyncNavigation(false);
    }

    private void CompactNavButton_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!_isCompactMode || _settingsOpen || e.Handled || e.KeyModifiers != KeyModifiers.None ||
            sender is not Button button) return;
        var current = Array.IndexOf(_navButtons, button);
        if (current < 0) return;
        var sign = navTrack.FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
        var next = e.Key switch
        {
            Key.Left => (current - sign + _navButtons.Length) % _navButtons.Length,
            Key.Right => (current + sign + _navButtons.Length) % _navButtons.Length,
            Key.Home => 0,
            Key.End => _navButtons.Length - 1,
            _ => -1
        };
        if (next < 0 || !_navButtons[next].Focus(NavigationMethod.Directional)) return;
        e.Handled = true;
        if (next < 3) SetCompactTab(next);
        // Settings is a modal command, not a page: moving focus with arrows or End must not open it.
        // Native Enter/Space continue to activate the focused Button through its existing Click handler.
    }

    private void AttachConnection(MainWindowViewModel? vm)
    {
        if (ReferenceEquals(_attachedConnectionViewModel, vm)) return;
        if (_attachedConnectionViewModel is { } old) _connection.Detach(old);
        _attachedConnectionViewModel = vm;
        if (vm is not null) _connection.Attach(vm);
        UpdateCompactConnectVisual();
    }

    private void NavigationClosed(object? sender, EventArgs e)
    {
        _navClosed = true;
        stageNotice.OpenLoggedNotice -= ShowConnectionLogs;
        stageNotice.Shutdown();
        _activeLayoutBindings = null;
        navTrack.LayoutUpdated -= NavTrackLayoutUpdated;
        foreach (var button in _navButtons) button.KeyDown -= CompactNavButton_KeyDown;
        OptionSettingView.SettingsOpenChanged -= OnSettingsOpenChanged;
        ArasThemeManager.ThemeChanged -= OnMainThemeChanged;
        _connection.SnapshotChanged -= UpdateCompactConnectVisual;
        _connectionAttachment.Dispose();
        AttachConnection(null);
        _homeEntrance.Dispose(); _profilesEntrance.Dispose(); _logsEntrance.Dispose();
    }

    private void OnMainThemeChanged(string key)
    {
        if (_navClosed) return;
        ApplyMaterialChrome();
        UpdateCrystalAmbient();
        UpdateCompactConnectVisual();
    }

    private void ApplyMaterialChrome()
    {
        var enabled = ArasThemeManager.IsMaterialActive;
        shellPresentation.Classes.Set("m3Chrome", enabled);
        MaterialActionLabels.Apply(btnCompactPaste, MaterialAction.Add, enabled);
        MaterialActionLabels.Apply(btnCompactUpdateSubs, MaterialAction.Update, enabled);
        MaterialActionLabels.Apply(btnCompactMenu, MaterialAction.More, enabled);
        MaterialActionLabels.Apply(btnWinMinimize, MaterialAction.Minimize, enabled);
        MaterialActionLabels.Apply(btnWinClose, MaterialAction.Close, enabled);
    }

    private void UpdateCrystalAmbient()
    {
        // Every theme, including the default iOS Glass theme, uses the solid rounded window surface.
        grdCrystalAmbient.IsVisible = false;
        opaqueBackdrop.IsVisible = true;
    }

    private void UpdateCompactConnectVisual()
    {
        if (_navClosed) return;
        var state = _connection.Snapshot;
        var isConnecting = state.IsBusy;
        var isConnected = state.IsVerified;

        btnCompactConnect.IsEnabled = _attachedConnectionViewModel is not null && state.CanToggle;
        lgCompactConnectPill.Classes.Set("connected", isConnected);
        btnCompactConnect.Classes.Set("connected", isConnected);

        var tv = Application.Current?.ActualThemeVariant;
        var fgBrush = Application.Current?.TryFindResource("ArasTextPrimaryBrush", tv, out var fgObj) == true && fgObj is Avalonia.Media.IBrush fb
            ? fb : Avalonia.Media.Brushes.White;
        IBrush Tone(string key) =>
            Application.Current?.TryFindResource(key, tv, out var value) == true && value is IBrush brush ? brush : fgBrush;
        var emeraldBrush = Tone("ArasStatusConnectedBrush");
        var amberBrush = Tone("ArasStatusConnectingBrush");
        var mutedBrush = Tone("ArasStatusDisconnectedBrush");

        // The action label and glyph keep their DynamicResource foreground paired with the accent surface.
        dotCompactStatus.Fill = isConnecting ? amberBrush : (isConnected ? emeraldBrush : mutedBrush);

        var statusText = PattnConnectionLabels.Status(state.StatusTextKey);
        txtCompactConnectBtn.Text = isConnecting ? statusText : NavigationStrings.Get(state.IsRunning ? "disconnect" : "connect");
        Avalonia.Automation.AutomationProperties.SetName(btnCompactConnect, state.Phase == PattnConnectionPhase.NoProfile
            ? ResUI.PleaseAddAtLeastOneServer : txtCompactConnectBtn.Text ?? string.Empty);
        txtCompactStatusLabel.Text = statusText;
        Avalonia.Automation.AutomationProperties.SetHelpText(btnCompactConnect, statusText);
    }

    private async void BtnCompactConnect_Click(object? sender, RoutedEventArgs e)
    {
        if (_connection.Snapshot.Phase == PattnConnectionPhase.NoProfile)
        {
            ShowServerConfigurations();
            return;
        }
        await _connection.ToggleAsync();
    }

    private async void BtnCompactUpdateSubs_Click(object? sender, RoutedEventArgs e)
        => await UpdateSubscriptionsQuickAsync();

    internal async Task UpdateSubscriptionsQuickAsync()
    {
        var model = ViewModel;
        if (_isCompactUpdatingSubs || model is null || model.SubscriptionWorkflowViewModel.IsBusy)
            return;

        _isCompactUpdatingSubs = true;
        btnCompactUpdateSubs.IsEnabled = false;
        try
        {
            var state = _connection.Snapshot;
            var useProxy = state.IsRunning && (state.ProxyMode is ESysProxyType.ForcedChange or ESysProxyType.Pac);
            var cmd = useProxy ? model.SubUpdateViaProxyCmd : model.SubUpdateCmd;
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var operation = cmd.Execute().Subscribe(_ => { }, ex => completion.TrySetException(ex),
                () => completion.TrySetResult(true));
            await completion.Task;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("UpdateSubscriptionsQuick", ex);
        }
        finally
        {
            btnCompactUpdateSubs.IsEnabled = true;
            _isCompactUpdatingSubs = false;
        }
    }

    private void PopulateCompactThemeMenu()
    {
        cMenuThemes.Items.Clear();
        foreach (var t in ArasThemeManager.Themes)
        {
            var mi = new MenuItem { Header = t.DisplayName };
            var key = t.Key;
            mi.Click += async (_, _) => await ArasThemeManager.SelectAndSaveAsync(key);
            cMenuThemes.Items.Add(mi);
        }
    }

    private void RestoreUI()
    {
        if (_config.UiItem.MainGirdHeight1 > 0 && _config.UiItem.MainGirdHeight2 > 0)
        {
            if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Horizontal && gridMain.ColumnDefinitions.Count > 2)
            {
                gridMain.ColumnDefinitions[0].Width = new GridLength(_config.UiItem.MainGirdHeight1, GridUnitType.Star);
                gridMain.ColumnDefinitions[2].Width = new GridLength(_config.UiItem.MainGirdHeight2, GridUnitType.Star);
            }
            else if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Vertical && gridMain.RowDefinitions.Count > 2)
            {
                gridMain.RowDefinitions[0].Height = new GridLength(_config.UiItem.MainGirdHeight1, GridUnitType.Star);
                gridMain.RowDefinitions[2].Height = new GridLength(_config.UiItem.MainGirdHeight2, GridUnitType.Star);
            }
        }
    }

    private void StorageUI()
    {
        ConfigTextHandler.SaveWindowSizeItem("MainWindowCompact", Width, Height);

        if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Horizontal && gridMain.ColumnDefinitions.Count > 2)
        {
            ConfigTextHandler.SaveMainGirdHeight(gridMain.ColumnDefinitions[0].ActualWidth, gridMain.ColumnDefinitions[2].ActualWidth);
        }
        else if (_config.UiItem.MainGirdOrientation == EGirdOrientation.Vertical && gridMain.RowDefinitions.Count > 2)
        {
            ConfigTextHandler.SaveMainGirdHeight(gridMain.RowDefinitions[0].ActualHeight, gridMain.RowDefinitions[2].ActualHeight);
        }
    }

    private void UpdateLayout(EGirdOrientation orientation, SingleReplaceableDisposable disposable, double? requestedWidth = null)
    {
        var currentWidth = requestedWidth ?? (Bounds.Width > 0 ? Bounds.Width : Width);
        _preferredOrientation = orientation;
        if (currentWidth < 860) orientation = EGirdOrientation.Horizontal;
        var currentLayoutDisposables = new MultipleDisposable();
        disposable.Create(currentLayoutDisposables);
        gridMain.IsVisible = true;
        _profilesView ??= new ProfilesView
        {
            DataContext = ViewModel?.ProfilesViewModel,
        };
        var compactLayout = currentWidth < 860;
        // At first launch compact Configs has no visible log pane. The existing
        // MsgViewModel still captures the bounded backlog before the editor is realized.
        // Once realized retain the single editor, document, selection and scroll position.
        Control? SplitContent(int index) => index switch
        {
            1 => GetClashProxiesView(),
            2 => GetClashConnectionsView(),
            _ => !compactLayout || _compactTab == 2 || _msgView is not null ? GetMsgView() : null,
        };

        switch (orientation)
        {
            case EGirdOrientation.Horizontal:
            default:
                gridMain.ColumnDefinitions = new ColumnDefinitions("68*,10,32*");
                gridMain.RowDefinitions = new RowDefinitions("1*");
                Grid.SetColumn(tabProfiles, 0);
                Grid.SetColumn(gridSplitter, 1);
                Grid.SetColumn(tabDockPanel, 2);
                Grid.SetRow(tabProfiles, 0);
                Grid.SetRow(gridSplitter, 0);
                Grid.SetRow(tabDockPanel, 0);
                tabStripH.IsVisible = true;
                tabStripV.IsVisible = false;
                gridSplitter.IsVisible = true;
                gridSplitter.HorizontalAlignment = HorizontalAlignment.Stretch;
                tabContent.Content = null;
                tabProfiles.Content = _profilesView;
                this.WhenAnyValue(x => x.ViewModel!.ShowClashUI)
                    .ObserveOn(RxSchedulers.MainThreadScheduler)
                    .Subscribe(show =>
                    {
                        if (show)
                        {
                            tabStripH.ItemsSource = new List<string>
                            {
                                ResUI.MsgInformationTitle,
                                ResUI.TbProxies,
                                ResUI.TbConnections,
                            };
                            tabStripH.IsVisible = true;
                        }
                        else
                        {
                            tabStripH.IsVisible = false;
                            tabStripH.ItemsSource = new List<string>();
                        }
                    }).DisposeWith(currentLayoutDisposables);
                tabStripH.GetObservable(SelectingItemsControl.SelectedIndexProperty)
                    .Subscribe(index =>
                    {
                        tabContent.Content = SplitContent(index);
                    }).DisposeWith(currentLayoutDisposables);
                break;

            case EGirdOrientation.Vertical:
                gridMain.RowDefinitions = new RowDefinitions("68*,10,32*");
                gridMain.ColumnDefinitions = new ColumnDefinitions("1*");
                Grid.SetRow(tabProfiles, 0);
                Grid.SetRow(gridSplitter, 1);
                Grid.SetRow(tabDockPanel, 2);
                Grid.SetColumn(tabProfiles, 0);
                Grid.SetColumn(gridSplitter, 0);
                Grid.SetColumn(tabDockPanel, 0);
                tabStripV.IsVisible = true;
                tabStripH.IsVisible = false;
                gridSplitter.IsVisible = true;
                gridSplitter.VerticalAlignment = VerticalAlignment.Stretch;
                tabContent.Content = null;
                tabProfiles.Content = _profilesView;
                this.WhenAnyValue(x => x.ViewModel!.ShowClashUI)
                    .ObserveOn(RxSchedulers.MainThreadScheduler)
                    .Subscribe(show =>
                    {
                        if (show)
                        {
                            tabStripV.ItemsSource = new List<string>
                            {
                                ResUI.MsgInformationTitle,
                                ResUI.TbProxies,
                                ResUI.TbConnections,
                            };
                            tabStripV.IsVisible = true;
                        }
                        else
                        {
                            tabStripV.IsVisible = false;
                            tabStripV.ItemsSource = new List<string>();
                        }
                    }).DisposeWith(currentLayoutDisposables);
                tabStripV.GetObservable(SelectingItemsControl.SelectedIndexProperty)
                    .Subscribe(index =>
                    {
                        tabContent.Content = SplitContent(index);
                    }).DisposeWith(currentLayoutDisposables);
                break;

            case EGirdOrientation.Tab:
                gridMain.RowDefinitions = new RowDefinitions("1*");
                gridMain.ColumnDefinitions = new ColumnDefinitions("1*");
                Grid.SetColumn(tabProfiles, 0);
                Grid.SetColumn(gridSplitter, 0);
                Grid.SetColumn(tabDockPanel, 0);
                Grid.SetRow(tabProfiles, 0);
                Grid.SetRow(gridSplitter, 0);
                Grid.SetRow(tabDockPanel, 0);
                tabStripV.IsVisible = true;
                tabStripH.IsVisible = false;
                gridSplitter.IsVisible = false;
                tabContent.Content = null;
                tabProfiles.Content = null;
                this.WhenAnyValue(x => x.ViewModel!.ShowClashUI)
                    .ObserveOn(RxSchedulers.MainThreadScheduler)
                    .Subscribe(show =>
                    {
                        if (show)
                        {
                            tabStripV.ItemsSource = new List<string>
                            {
                                ResUI.menuServers,
                                ResUI.MsgInformationTitle,
                                ResUI.TbProxies,
                                ResUI.TbConnections,
                            };
                            tabStripV.IsVisible = true;
                        }
                        else
                        {
                            tabStripV.ItemsSource = new List<string>
                            {
                                ResUI.menuServers,
                                ResUI.MsgInformationTitle,
                            };
                            tabStripV.IsVisible = true;
                        }
                    }).DisposeWith(currentLayoutDisposables);
                tabStripV.GetObservable(SelectingItemsControl.SelectedIndexProperty)
                    .Subscribe(index =>
                    {
                        tabContent.Content = index switch
                        {
                            1 => GetMsgView(),
                            2 => GetClashProxiesView(),
                            3 => GetClashConnectionsView(),
                            _ => _profilesView,
                        };
                    }).DisposeWith(currentLayoutDisposables);
                break;
        }

        RestoreUI();
        ApplyResponsiveMode(currentWidth, force: true);
    }

    private MsgView GetMsgView() =>
        _msgView ??= new MsgView { DataContext = ViewModel?.MsgViewModel };

    // These optional grids are relatively heavy, and are useful only if actually opened.
    // Do not initialize a second view/control tree for the same tab on resize or re-entry.
    private ClashProxiesView GetClashProxiesView() =>
        _clashProxiesView ??= new ClashProxiesView { DataContext = ViewModel?.ClashProxiesViewModel };

    private ClashConnectionsView GetClashConnectionsView() =>
        _clashConnectionsView ??= new ClashConnectionsView { DataContext = ViewModel?.ClashConnectionsViewModel };

    private void AddHelpMenuItem()
    {
        var coreInfo = CoreInfoManager.Instance.GetCoreInfo();
        foreach (var it in coreInfo
            .Where(t => t.CoreType is not ECoreType.v2fly
                        and not ECoreType.hysteria))
        {
            var item = new MenuItem()
            {
                Tag = it.Url?.Replace(@"/releases", ""),
                Header = string.Format(ResUI.menuWebsiteItem, it.CoreType.ToString().Replace("_", " ")).UpperFirstChar()
            };
            item.Click += MenuItem_Click;
            menuHelp.Items.Add(item);
        }
    }

    private void MenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
        {
            ProcUtils.ProcessStart(item.Tag?.ToString());
        }
    }

    #endregion UI
}
