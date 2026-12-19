using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls.Notifications;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media.Transformation;
using DialogHostAvalonia;
using ArasClient.Desktop.Base;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Manager;

namespace ArasClient.Desktop.Views;

public partial class MainWindow : WindowBase<MainWindowViewModel>
{
    private static Config _config;
    private readonly WindowNotificationManager? _manager;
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
    private bool _isSettingsOpen = false;
    private Button[] _navButtons = Array.Empty<Button>();
    private Transitions? _navPillTransitions;
    private int _navPillIndex = -1;

    public MainWindow()
    {
        InitializeComponent();
        InitializeCompactNav();

        _config = ConfigTextHandler.Config;
        _manager = new WindowNotificationManager(TopLevel.GetTopLevel(this)) { MaxItems = 3, Position = NotificationPosition.TopRight };

        KeyDown += MainWindow_KeyDown;
        menuSettingsSetUWP.Click += MenuSettingsSetUWP_Click;
        menuPromotion.Click += MenuPromotion_Click;
        menuCheckUpdate.Click += MenuCheckUpdate_Click;
        btnNewUpdate.Click += MenuCheckUpdate_Click;
        menuBackupAndRestore.Click += MenuBackupAndRestore_Click;
        menuClose.Click += MenuClose_Click;
        cMenuBackup.Click += MenuBackupAndRestore_Click;
        cMenuCheckUpdate.Click += MenuCheckUpdate_Click;
        cMenuExit.Click += MenuClose_Click;

        btnNavHome.Click += (_, _) => SetCompactTab(0);
        btnNavConfigs.Click += (_, _) => SetCompactTab(1);
        btnNavLogs.Click += (_, _) => SetCompactTab(2);
        btnNavSettings.Click += (_, _) => ViewModel?.OptionSettingCmd?.Execute().Subscribe();
        btnCompactConnect.Click += BtnCompactConnect_Click;
        cMenuPlusPaste.Click += (_, _) => AppEvents.AddServerViaClipboardRequested.Publish();
        cMenuPlusAddSub.Click += (_, _) => ViewModel?.SubSettingCmd?.Execute().Subscribe();
        cMenuPlusAddServer.Click += (_, _) => ViewModel?.AddVlessServerCmd?.Execute().Subscribe();
        cMenuPlusImportQr.Click += (_, _) => ViewModel?.AddServerViaImageCmd?.Execute().Subscribe();
        CoreManager.CoreStateChanged += _ => Dispatcher.UIThread.Post(() =>
        {
            if (ViewModel?.StatusBarViewModel is not null)
                UpdateCompactConnectVisual(ViewModel.StatusBarViewModel.SystemProxySelected);
        });
        btnCompactUpdateSubs.Click += BtnCompactUpdateSubs_Click;
        btnWinMinimize.Click += (_, _) => WindowState = WindowState.Minimized;
        btnWinClose.Click += (_, _) => Close();
        brdWindowDragArea.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); };
        brdCompactTopBar.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.Source is not Button) BeginMoveDrag(e); };
        SizeChanged += MainWindow_SizeChanged;
        OptionSettingWindow.SettingsOpenChanged += OnSettingsOpenChanged;
        ArasThemeManager.ThemeChanged += OnMainThemeChanged;
        UpdateCrystalAmbient();

        conTheme.Content ??= new ThemeSettingView();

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

            this.WhenAnyValue(
                    x => x.ViewModel!.StatusBarViewModel!.IsConnected,
                    x => x.ViewModel!.StatusBarViewModel!.IsConnecting,
                    x => x.ViewModel!.StatusBarViewModel!.ConnectionStatusText,
                    x => x.ViewModel!.StatusBarViewModel!.SystemProxySelected,
                    x => x.ViewModel!.StatusBarViewModel!.EnableTun)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => UpdateCompactConnectVisual(ViewModel?.StatusBarViewModel?.SystemProxySelected ?? 0))
                .DisposeWith(disposables);

            var layoutBindings = new SingleReplaceableDisposable().DisposeWith(disposables);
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

            AppEvents.SendSnackMsgRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(async content => await DelegateSnackMsg(content))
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

    private async Task DelegateSnackMsg(string content)
    {
        _manager?.Show(new Avalonia.Controls.Notifications.Notification(null, content, NotificationType.Information));
        await Task.CompletedTask;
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
                AppEvents.SysProxyChangeRequested.Publish((ESysProxyType)((int)e - 1));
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
                await AppManager.Instance.AppExitAsync(false);
                break;
        }

        base.OnClosing(e);
    }

    private async void MainWindow_KeyDown(object? sender, KeyEventArgs e)
    {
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
        ApplyResponsiveMode(e.NewSize.Width);
    }

    private void SetCompactTab(int tabIndex)
    {
        if (_compactTab == tabIndex) return;
        _compactTab = tabIndex;
        ApplyResponsiveMode(Bounds.Width > 0 ? Bounds.Width : Width);
        // Subtle silky iOS cross-fade when switching views
        Control target = tabIndex == 0 ? contentStatusBarView : gridMain;
        target.Opacity = 0.0;
        Dispatcher.UIThread.Post(() => target.Opacity = 1.0, DispatcherPriority.Render);
    }

    private void ApplyResponsiveMode(double width)
    {
        if (width <= 0)
        {
            width = Width > 0 ? Width : 430;
        }

        _isCompactMode = width < 860;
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

            UpdateCompactNavState();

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
                gridMain.ColumnDefinitions = new ColumnDefinitions("*");
                gridMain.RowDefinitions = new RowDefinitions("*");
                Grid.SetColumn(tabProfiles, 0);
                Grid.SetRow(tabProfiles, 0);
                Grid.SetColumn(tabDockPanel, 0);
                Grid.SetRow(tabDockPanel, 0);
                gridSplitter.IsVisible = false;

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
            brdDesktopTopBar.IsVisible = true;

            contentStatusBarView.IsVisible = true;
            contentStatusBarView.Width = 272;
            contentStatusBarView.Margin = new Thickness(0, 0, 10, 0);
            DockPanel.SetDock(contentStatusBarView, Dock.Left);

            workspaceDock.IsVisible = true;
            gridMain.IsVisible = true;
            tabProfiles.IsVisible = true;
            tabDockPanel.IsVisible = true;
            gridSplitter.IsVisible = true;

            gridMain.ColumnDefinitions = new ColumnDefinitions("68*,10,32*");
            gridMain.RowDefinitions = new RowDefinitions("1*");
            Grid.SetColumn(tabProfiles, 0);
            Grid.SetColumn(gridSplitter, 1);
            Grid.SetColumn(tabDockPanel, 2);
            Grid.SetRow(tabProfiles, 0);
            Grid.SetRow(gridSplitter, 0);
            Grid.SetRow(tabDockPanel, 0);
        }
    }

    private void OnSettingsOpenChanged(bool isOpen)
    {
        _isSettingsOpen = isOpen;
        Dispatcher.UIThread.Post(() =>
        {
            if (!_isCompactMode) return;
            UpdateCompactNavState();
        });
    }

    private void InitializeCompactNav()
    {
        _navButtons = new[] { btnNavHome, btnNavConfigs, btnNavLogs, btnNavSettings };
        _navPillTransitions = new Transitions
        {
            new TransformOperationsTransition
            {
                Property = Visual.RenderTransformProperty,
                Duration = TimeSpan.FromMilliseconds(420),
                Easing = new CubicEaseOut()
            }
        };
        brdNavPill.Transitions = _navPillTransitions;
        navBarGrid.SizeChanged += (_, _) => PositionNavPill(CurrentCompactNavIndex(), false);
        foreach (var btn in _navButtons)
        {
            btn.KeyDown += CompactNavButton_KeyDown;
        }
    }

    private int CurrentCompactNavIndex() => _isSettingsOpen ? 3 : _compactTab;

    private void UpdateCompactNavState()
    {
        btnNavSettings.Classes.Set("active", _isSettingsOpen);
        btnNavHome.Classes.Set("active", !_isSettingsOpen && _compactTab == 0);
        btnNavConfigs.Classes.Set("active", !_isSettingsOpen && _compactTab == 1);
        btnNavLogs.Classes.Set("active", !_isSettingsOpen && _compactTab == 2);
        PositionNavPill(CurrentCompactNavIndex(), true);
    }

    private void PositionNavPill(int index, bool animate)
    {
        if (navBarGrid is null || brdNavPill is null || _navPillTransitions is null) return;
        var width = navBarGrid.Bounds.Width;
        if (width <= 0) return;

        const int columnCount = 4;
        const double inset = 2.0;
        var columnWidth = width / columnCount;
        brdNavPill.Width = Math.Max(0, columnWidth - inset * 2);
        var x = index * columnWidth + inset;

        var shouldAnimate = animate && _navPillIndex >= 0 && _navPillIndex != index;
        brdNavPill.Transitions = shouldAnimate ? _navPillTransitions : null;
        brdNavPill.RenderTransform = TransformOperations.Parse(
            FormattableString.Invariant($"translateX({x:0.##}px)"));
        _navPillIndex = index;
    }

    private void CompactNavButton_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!_isCompactMode || _navButtons.Length == 0) return;
        var current = sender is Button button ? Array.IndexOf(_navButtons, button) : -1;
        if (current < 0) return;

        int next;
        switch (e.Key)
        {
            case Key.Left:
                next = (current - 1 + _navButtons.Length) % _navButtons.Length;
                break;
            case Key.Right:
                next = (current + 1) % _navButtons.Length;
                break;
            case Key.Home:
                next = 0;
                break;
            case Key.End:
                next = _navButtons.Length - 1;
                break;
            default:
                return;
        }

        e.Handled = true;
        _navButtons[next].Focus(NavigationMethod.Directional);
        switch (next)
        {
            case 0:
                SetCompactTab(0);
                break;
            case 1:
                SetCompactTab(1);
                break;
            case 2:
                SetCompactTab(2);
                break;
            case 3:
                if (!_isSettingsOpen)
                    ViewModel?.OptionSettingCmd?.Execute().Subscribe();
                break;
        }
    }

    private void OnMainThemeChanged(string _)
    {
        Dispatcher.UIThread.Post(UpdateCrystalAmbient);
    }

    private void UpdateCrystalAmbient()
    {
        // Every theme, including the default iOS Glass theme, uses the solid rounded window surface.
        grdCrystalAmbient.IsVisible = false;
        opaqueBackdrop.IsVisible = true;
    }

    private void UpdateCompactConnectVisual(int proxyIndex)
    {
        var sbVm = ViewModel?.StatusBarViewModel;
        var isConnecting = sbVm?.IsConnecting == true;
        var isConnected = sbVm?.IsConnected == true;

        lgCompactConnectPill.Classes.Set("connected", isConnected);
        btnCompactConnect.Classes.Set("connected", isConnected);

        var tv = Application.Current?.ActualThemeVariant;
        var fgBrush = Application.Current?.TryFindResource("ArasTextPrimaryBrush", tv, out var fgObj) == true && fgObj is Avalonia.Media.IBrush fb
            ? fb : Avalonia.Media.Brushes.White;
        var emeraldBrush = Avalonia.Media.Brush.Parse("#22C55E");
        var amberBrush = Avalonia.Media.Brush.Parse("#F59E0B");
        var mutedBrush = Avalonia.Media.Brush.Parse("#64748B");

        txtCompactConnectBtn.Foreground = fgBrush;
        icoCompactConnect.Foreground = isConnected ? emeraldBrush : (isConnecting ? amberBrush : fgBrush);
        dotCompactStatus.Fill = isConnecting ? amberBrush : (isConnected ? emeraldBrush : mutedBrush);

        txtCompactConnectBtn.Text = isConnecting ? "Connecting..." : (isConnected ? "Disconnect" : "Connect");
        txtCompactStatusLabel.Text = !string.IsNullOrWhiteSpace(sbVm?.ConnectionStatusText)
            ? sbVm!.ConnectionStatusText
            : (isConnected ? "Connected" : "Disconnected");
    }

    private async void BtnCompactConnect_Click(object? sender, RoutedEventArgs e)
    {
        var sbVm = ViewModel?.StatusBarViewModel;
        if (sbVm is null) return;

        btnCompactConnect.IsEnabled = false;
        try
        {
            await sbVm.ToggleConnectionAsync();
        }
        finally
        {
            btnCompactConnect.IsEnabled = true;
            UpdateCompactConnectVisual(sbVm.SystemProxySelected);
        }
    }

    private async void BtnCompactUpdateSubs_Click(object? sender, RoutedEventArgs e)
    {
        if (_isCompactUpdatingSubs || ViewModel is null)
        {
            return;
        }
        _isCompactUpdatingSubs = true;
        btnCompactUpdateSubs.IsEnabled = false;
        try
        {
            var isConnected = ViewModel.StatusBarViewModel?.SystemProxySelected is (int)ESysProxyType.ForcedChange or (int)ESysProxyType.Pac;
            var cmd = isConnected ? ViewModel.SubUpdateViaProxyCmd : ViewModel.SubUpdateCmd;
            if (cmd is not null)
            {
                var tcs = new TaskCompletionSource<bool>();
                cmd.Execute().Subscribe(_ => { }, ex => tcs.TrySetException(ex), () => tcs.TrySetResult(true));
                await tcs.Task;
            }
        }
        catch
        {
            // Handled by VM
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
            mi.Click += (_, _) =>
            {
                _config.UiItem.CurrentTheme = key;
                ArasThemeManager.ApplyTheme(key);
                _ = ConfigTextHandler.SaveConfig();
            };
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

    private void UpdateLayout(EGirdOrientation orientation, SingleReplaceableDisposable disposable)
    {
        var currentLayoutDisposables = new MultipleDisposable();
        disposable.Create(currentLayoutDisposables);
        gridMain.IsVisible = true;
        _msgView ??= new MsgView
        {
            DataContext = ViewModel?.MsgViewModel,
        };
        _profilesView ??= new ProfilesView
        {
            DataContext = ViewModel?.ProfilesViewModel,
        };
        _clashProxiesView ??= new ClashProxiesView
        {
            DataContext = ViewModel?.ClashProxiesViewModel,
        };
        _clashConnectionsView ??= new ClashConnectionsView
        {
            DataContext = ViewModel?.ClashConnectionsViewModel,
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
                        tabContent.Content = index switch
                        {
                            1 => _clashProxiesView,
                            2 => _clashConnectionsView,
                            _ => _msgView,
                        };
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
                        tabContent.Content = index switch
                        {
                            1 => _clashProxiesView,
                            2 => _clashConnectionsView,
                            _ => _msgView,
                        };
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
                            1 => _msgView,
                            2 => _clashProxiesView,
                            3 => _clashConnectionsView,
                            _ => _profilesView,
                        };
                    }).DisposeWith(currentLayoutDisposables);
                break;
        }

        RestoreUI();
        ApplyResponsiveMode(Bounds.Width > 0 ? Bounds.Width : Width);
    }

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
