using ArasClient.Desktop.Base;
using ArasClient.Desktop.Common;
using Avalonia.LogicalTree;
using ArasClient.Desktop.Motion;

namespace ArasClient.Desktop.Views;

public partial class OptionSettingView : ReactiveUserControl<OptionSettingViewModel>
{
    public static event Action<bool>? SettingsOpenChanged;
    private static Config _config;
    private readonly Action<string> _onThemeChanged;
    private readonly SurfaceEntrance _sheetEntrance;
    private readonly Dictionary<Control, SurfaceEntrance> _sectionEntrances = new();

    public OptionSettingView()
    {
        InitializeComponent();

        _sheetEntrance = new(sheetBody);
        reduceMotionLabel.Text = NavigationStrings.Get("reduce");
        Avalonia.Automation.AutomationProperties.SetName(togReduceMotion, reduceMotionLabel.Text);
        togReduceMotion.IsChecked = ArasMotionPreferences.UserReduced;
        ToolTip.SetTip(togReduceMotion, NavigationStrings.Get("immediate"));
        togReduceMotion.IsCheckedChanged += (_, _) =>
        {
            if (!ArasMotionPreferences.SetUserReduced(togReduceMotion.IsChecked == true))
                NoticeManager.Instance.Enqueue(NavigationStrings.Get("saveError"));
        };
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        Width = 448;
        Height = 660;
        referencePaletteLaunch.Click += async (_, _) =>
        {
            if (!ArasThemeManager.IsMaterialActive || TopLevel.GetTopLevel(this) is not Window owner) return;
            try { await new MaterialPaletteDialog().ShowDialog(owner); }
            finally { if (referencePaletteLaunch.IsEffectivelyVisible) referencePaletteLaunch.Focus(); }
        };
        SizeChanged += (_, _) => SetReferenceHeadingSize();
        settingsTabs.SelectionChanged += SettingsSectionChanged;
        Loaded += Sheet_Loaded;
        AttachedToVisualTree += (_, _) =>
        {
            SettingsOpenChanged?.Invoke(true);
            _owner = TopLevel.GetTopLevel(this) as Window;
            if (_owner is not null)
            {
                _owner.SizeChanged += Owner_SizeChanged;
                FitToOwner();
            }
        };
        DetachedFromVisualTree += (_, _) =>
        {
            if (_owner is not null)
            {
                _owner.SizeChanged -= Owner_SizeChanged;
                _owner = null;
            }
            SettingsOpenChanged?.Invoke(false);
        };
        btnCancel.Click += (s, e) => Close(false);
        btnOptClose.Click += (s, e) => Close(false);
        UpdateOptBackdrop();
        _config = ConfigTextHandler.Config;

        clbdestOverride.SelectionChanged += ClbdestOverride_SelectionChanged;
        btnBrowseCustomSystemProxyPacPath.Click += BtnBrowseCustomSystemProxyPacPath_Click;
        btnBrowseCustomSystemProxyScriptPath.Click += BtnBrowseCustomSystemProxyScriptPath_Click;

        clbdestOverride.ItemsSource = Global.destOverrideProtocols;
        _config.Inbound.First().DestOverride?.ForEach(it =>
        {
            clbdestOverride.SelectedItems.Add(it);
        });

        cmbsystemProxyAdvancedProtocol.ItemsSource = Global.IEProxyProtocols;
        cmbloglevel.ItemsSource = Global.LogLevels;
        cmbdefFingerprint.ItemsSource = Global.Fingerprints;
        cmbdefUserAgent.ItemsSource = Global.UserAgent;
        cmbmux4SboxProtocol.ItemsSource = Global.SingboxMuxs;
        cmbmux4RayXudpProxyUDP443.ItemsSource = new[] { "reject", "skip" };
        cmbMtu.ItemsSource = Global.TunMtus;
        cmbStack.ItemsSource = Global.TunStacks;
        cmbDnsMode.ItemsSource = Global.TunDnsModes;
        cmbIcmpRoutingPolicy.ItemsSource = Global.TunIcmpRoutingPolicies;
        cmbIpv4Address.ItemsSource = Global.TunIPv4Address;
        cmbIpv6Address.ItemsSource = Global.TunIPv6Address;
        cmbFragmentPackets.ItemsSource = Global.FragmentPacketsOptions;

        cmbCoreType1.ItemsSource = Global.CoreTypes;
        cmbCoreType2.ItemsSource = Global.CoreTypes;
        cmbCoreType3.ItemsSource = Global.CoreTypes;
        cmbCoreType4.ItemsSource = Global.CoreTypes;
        cmbCoreType5.ItemsSource = Global.CoreTypes;
        cmbCoreType6.ItemsSource = Global.CoreTypes;
        cmbCoreType7.ItemsSource = Global.CoreTypes;
        cmbCoreType9.ItemsSource = Global.CoreTypes;
        cmbCoreType14.ItemsSource = Global.CoreTypes;

        cmbMixedConcurrencyCount.ItemsSource = Enumerable.Range(Global.SpeedTestConcurrencyCountMin, 20).ToList();
        cmbSpeedTestTimeout.ItemsSource = Enumerable.Range(2, 5).Select(i => i * 5).ToList();
        cmbSpeedTestUrl.ItemsSource = Global.SpeedTestUrls;
        cmbSpeedPingTestUrl.ItemsSource = Global.SpeedPingTestUrls;
        cmbUdpTestTarget.ItemsSource = Global.UdpTestTargets;
        cmbSubConvertUrl.ItemsSource = Global.SubConvertUrls;
        cmbGetFilesSourceUrl.ItemsSource = Global.GeoFilesSources;
        cmbSrsFilesSourceUrl.ItemsSource = Global.SingboxRulesetSources;
        cmbRoutingRulesSourceUrl.ItemsSource = Global.RoutingRulesSources;
        cmbIPAPIUrl.ItemsSource = Global.IPAPIUrls;
        cmbRootCertificateProvider.ItemsSource = Global.RootCertProviders;
        cmbbindInterface.ItemsSource = NetworkUtils.GetBindInterfaceNames();

        cmbMainGirdOrientation.ItemsSource = Utils.GetEnumNames<EGirdOrientation>();

        _ = InitSettingFont();
        InitArasThemeCards();

        _onThemeChanged = _ => Dispatcher.UIThread.Post(() => { RefreshArasThemeCardSelection(ArasThemeManager.NormalizeThemeKey(_config.UiItem.CurrentTheme)); UpdateOptBackdrop(); });
        ArasThemeManager.ThemeChanged += _onThemeChanged;

        this.WhenActivated(disposables =>
        {
            this.Bind(ViewModel, vm => vm.LocalPort, v => v.txtlocalPort.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AetherListenPort, v => v.txtAetherListenPort.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SecondLocalPortEnabled, v => v.togSecondLocalPortEnabled.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.UdpEnabled, v => v.togudpEnabled.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SniffingEnabled, v => v.togsniffingEnabled.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.RouteOnly, v => v.togrouteOnly.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AllowLANConn, v => v.togAllowLANConn.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.NewPort4LAN, v => v.togNewPort4LAN.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.NewPort4LAN, v => v.txtuser.IsEnabled).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.NewPort4LAN, v => v.txtpass.IsEnabled).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.User, v => v.txtuser.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Pass, v => v.txtpass.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.LogEnabled, v => v.toglogEnabled.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Loglevel, v => v.cmbloglevel.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DefFingerprint, v => v.cmbdefFingerprint.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DefUserAgent, v => v.cmbdefUserAgent.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.BindInterface, v => v.cmbbindInterface.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Mux4RayConcurrency, v => v.txtmux4RayConcurrency.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Mux4RayXudpConcurrency, v => v.txtmux4RayXudpConcurrency.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Mux4RayXudpProxyUDP443, v => v.cmbmux4RayXudpProxyUDP443.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SendThrough, v => v.txtsendThrough.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Mux4SboxProtocol, v => v.cmbmux4SboxProtocol.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableCacheFile4Sbox, v => v.togenableCacheFile4Sbox.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.HyUpMbps, v => v.txtUpMbps.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.HyDownMbps, v => v.txtDownMbps.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableFragment, v => v.togenableFragment.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableFinalFragment, v => v.togenableFinalFragment.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentPackets, v => v.cmbFragmentPackets.SelectedItem).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentLengths, v => v.txtFragmentLengths.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentDelays, v => v.txtFragmentDelays.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentMaxSplit, v => v.txtFragmentMaxSplit.Text).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.AutoRun, v => v.togAutoRun.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableStatistics, v => v.togEnableStatistics.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DisplayRealTimeSpeed, v => v.togDisplayRealTimeSpeed.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.KeepOlderDedupl, v => v.togKeepOlderDedupl.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoHideStartup, v => v.togAutoHideStartup.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Hide2TrayWhenClose, v => v.togHide2TrayWhenClose.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.MacOSShowInDock, v => v.togMacOSShowInDock.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableDragDropSort, v => v.togEnableDragDropSort.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EnableAutoAdjustMainLvColWidth, v => v.togEnableAutoAdjustMainLvColWidth.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DoubleClick2Activate, v => v.togDoubleClick2Activate.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoUpdateInterval, v => v.txtautoUpdateInterval.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CurrentFontFamily, v => v.cmbcurrentFontFamily.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SubConvertUrl, v => v.cmbSubConvertUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.MainGirdOrientation, view => view.cmbMainGirdOrientation.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.GeoFileSourceUrl, v => v.cmbGetFilesSourceUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SrsFileSourceUrl, v => v.cmbSrsFilesSourceUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.RoutingRulesSourceUrl, v => v.cmbRoutingRulesSourceUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.RootCertProvider, v => v.cmbRootCertificateProvider.SelectedValue).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.SpeedTestTimeout, v => v.cmbSpeedTestTimeout.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SpeedTestUrl, v => v.cmbSpeedTestUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SpeedPingTestUrl, v => v.cmbSpeedPingTestUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.UdpTestTarget, v => v.cmbUdpTestTarget.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.MixedConcurrencyCount, v => v.cmbMixedConcurrencyCount.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.IPAPIUrl, v => v.cmbIPAPIUrl.Text).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.NotProxyLocalAddress, v => v.tognotProxyLocalAddress.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SystemProxyAdvancedProtocol, v => v.cmbsystemProxyAdvancedProtocol.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SystemProxyExceptions, v => v.txtsystemProxyExceptions.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CustomSystemProxyPacPath, v => v.txtCustomSystemProxyPacPath.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CustomSystemProxyScriptPath, v => v.txtCustomSystemProxyScriptPath.Text).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.TunAutoRoute, v => v.togAutoRoute.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunStrictRoute, v => v.togStrictRoute.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunStack, v => v.cmbStack.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunMtu, v => v.cmbMtu.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunEnableIPv6Address, v => v.togEnableIPv6Address.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunIcmpRouting, v => v.cmbIcmpRoutingPolicy.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunEnableLegacyProtect, v => v.togEnableLegacyProtect.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunDnsMode, v => v.cmbDnsMode.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunRouteExcludeAddress, v => v.txtRouteExcludeAddress.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunIPv4Address, v => v.cmbIpv4Address.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TunIPv6Address, v => v.cmbIpv6Address.SelectedValue).DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.CoreType1, v => v.cmbCoreType1.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType2, v => v.cmbCoreType2.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType3, v => v.cmbCoreType3.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType4, v => v.cmbCoreType4.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType5, v => v.cmbCoreType5.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType6, v => v.cmbCoreType6.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType7, v => v.cmbCoreType7.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType9, v => v.cmbCoreType9.SelectedValue).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CoreType14, v => v.cmbCoreType14.SelectedValue).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.SaveCmd, v => v.btnSave).DisposeWith(disposables);
        });
    }

    private async Task InitSettingFont()
    {
        var lstFonts = await GetFonts();

        lstFonts.Add(string.Empty);
        cmbcurrentFontFamily.ItemsSource = lstFonts;
    }

    private async Task<List<string>> GetFonts()
    {
        await Task.CompletedTask;

        var lstFonts = new List<string>();
        try
        {
            var lst = FontManager.Current.SystemFonts
                .Select(t => t.Name)
                .Append(GetDefaultFontFamilyName())
                .Where(IsInstalledFontFamilyName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t)
                .ToList();
            return lst;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("GetFonts", ex);
        }
        return lstFonts;
    }

    private static string GetDefaultFontFamilyName() => "Noto Sans SC";

    private static bool IsInstalledFontFamilyName(string fontFamilyName)
    {
        return fontFamilyName.IsNotEmpty()
               && !IsCssFontFamilyAlias(fontFamilyName);
    }

    private static bool IsCssFontFamilyAlias(string fontFamilyName)
    {
        return fontFamilyName.StartsWith("-", StringComparison.Ordinal)
               || fontFamilyName.Equals("BlinkMacSystemFont", StringComparison.OrdinalIgnoreCase);
    }

    private void ClbdestOverride_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ViewModel != null)
        {
            ViewModel.DestOverride = clbdestOverride.SelectedItems.Cast<string>().ToList();
        }
    }

    private async void BtnBrowseCustomSystemProxyPacPath_Click(object? sender, RoutedEventArgs e)
    {
        var fileName = await UI.OpenFileDialog(null);
        if (fileName.IsNullOrEmpty())
        {
            return;
        }

        txtCustomSystemProxyPacPath.Text = fileName;
    }

    private async void BtnBrowseCustomSystemProxyScriptPath_Click(object? sender, RoutedEventArgs e)
    {
        var fileName = await UI.OpenFileDialog(null);
        if (fileName.IsNullOrEmpty())
        {
            return;
        }

        txtCustomSystemProxyScriptPath.Text = fileName;
    }

    private void UpdateOptBackdrop()
    {
        ConfigureReferenceSettings();
        optAcrylicBackdrop.IsVisible = false;
        optOpaqueBackdrop.IsVisible = true;
    }

    private Window? _owner;

    private void Owner_SizeChanged(object? sender, SizeChangedEventArgs e) => FitToOwner();

    private void FitToOwner()
    {
        if (_owner is null) return;
        var width = _owner.ClientSize.Width;
        var height = _owner.ClientSize.Height;
        if (width <= 0 || height <= 0) return;
        Width = Math.Clamp(width - 20, 320, 448);
        Height = Math.Clamp(height - 20, 440, 660);
    }

    private void Close(bool result)
    {
        DialogHostAvalonia.DialogHost.Close(null, result);
    }

    private void Sheet_Loaded(object? sender, RoutedEventArgs e)
    {
        btnCancel.Focus();
        _sheetEntrance.Play(14, true, ArasMotionTokens.Dialog);
    }

    private void SettingsSectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, settingsTabs)) UpdateReferenceTabHeaders();
        // Ignore bubbled combo/list changes. Tab contents, focus, edits and scroll positions stay intact.
        if (!ReferenceEquals(e.Source, settingsTabs) || !IsLoaded ||
            settingsTabs.SelectedItem is not TabItem { Content: Control section }) return;
        if (!_sectionEntrances.TryGetValue(section, out var entrance))
            _sectionEntrances.Add(section, entrance = new SurfaceEntrance(section));
        entrance.Play(5, true, ArasMotionTokens.Page);
    }

    private readonly Dictionary<string, (Button Card, Border ActivePill)> _themeCardMap = new();

    private string? _legacyCatalogDescription;
    private void UpdateThemeCatalogDescription(string key)
    {
        _legacyCatalogDescription ??= themeCatalogDescription.Text;
        themeCatalogDescription.Text = key == ArasThemeManager.MaterialKey
            ? "Choose a design system. Changes apply immediately across all windows."
            : _legacyCatalogDescription;
    }

    private void InitArasThemeCards()
    {
        wpThemeCards.Children.Clear();
        _themeCardMap.Clear();

        // Sync preset count badge dynamically without modifying OptionSettingView.axaml
        foreach (var tb in this.GetLogicalDescendants().OfType<TextBlock>())
        {
            if (tb.Text is not null && tb.Text.EndsWith("SIGNATURE PRESETS", StringComparison.OrdinalIgnoreCase))
            {
                tb.Text = $"{ArasThemeManager.Themes.Count} SIGNATURE PRESETS";
                break;
            }
        }

        var activeKey = ArasThemeManager.NormalizeThemeKey(_config.UiItem.CurrentTheme);
        UpdateThemeCatalogDescription(activeKey);

        foreach (var theme in ArasThemeManager.Themes)
        {
            var bgBrush = new Avalonia.Media.LinearGradientBrush
            {
                StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative),
                EndPoint = new Avalonia.RelativePoint(1, 1, Avalonia.RelativeUnit.Relative),
                GradientStops = new Avalonia.Media.GradientStops
                {
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(theme.WindowBgHex), 0),
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(theme.WindowBgGlowHex), 1)
                }
            };
            var glassBrush = new Avalonia.Media.LinearGradientBrush
            {
                StartPoint = new Avalonia.RelativePoint(0.1, 0, Avalonia.RelativeUnit.Relative),
                EndPoint = new Avalonia.RelativePoint(0.9, 1, Avalonia.RelativeUnit.Relative),
                GradientStops = new Avalonia.Media.GradientStops
                {
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(theme.GlassTopHex), 0),
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(theme.GlassBotHex), 1)
                }
            };
            var borderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(theme.GlassRimHex));
            var orbBrush = new Avalonia.Media.LinearGradientBrush
            {
                StartPoint = new Avalonia.RelativePoint(0.15, 0, Avalonia.RelativeUnit.Relative),
                EndPoint = new Avalonia.RelativePoint(0.85, 1, Avalonia.RelativeUnit.Relative),
                GradientStops = new Avalonia.Media.GradientStops
                {
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(theme.ConnectedStartHex), 0),
                    new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse(theme.ConnectedEndHex), 1)
                }
            };
            var orbBezelBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(theme.OrbBezelHex));
            var accentBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(theme.AccentHex));
            var accentFgBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(theme.AccentFgHex));
            var textPriBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(theme.TextPrimaryHex));
            var textSecBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(theme.TextSecondaryHex));

            // Mini liquid-glass preview banner
            var previewGrid = new Grid { Height = 64 };
            var previewSurface = new Border
            {
                Background = bgBrush,
                BorderBrush = borderBrush,
                BorderThickness = new Avalonia.Thickness(1),
                CornerRadius = new Avalonia.CornerRadius(10),
                Padding = new Avalonia.Thickness(10, 8),
                Child = new DockPanel
                {
                    Children =
                    {
                        new Border
                        {
                            Width = 30,
                            Height = 30,
                            CornerRadius = new Avalonia.CornerRadius(15),
                            Background = orbBrush,
                            BorderBrush = orbBezelBrush,
                            BorderThickness = new Avalonia.Thickness(1.5),
                            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                            [DockPanel.DockProperty] = Dock.Right
                        },
                        new StackPanel
                        {
                            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                            Spacing = 6,
                            Children =
                            {
                                new Border
                                {
                                    Height = 10,
                                    Width = 94,
                                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                                    CornerRadius = new Avalonia.CornerRadius(5),
                                    Background = glassBrush,
                                    BorderBrush = borderBrush,
                                    BorderThickness = new Avalonia.Thickness(1)
                                },
                                new Border
                                {
                                    Height = 7,
                                    Width = 62,
                                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                                    CornerRadius = new Avalonia.CornerRadius(4),
                                    Background = glassBrush,
                                    BorderBrush = borderBrush,
                                    BorderThickness = new Avalonia.Thickness(0.5)
                                }
                            }
                        }
                    }
                }
            };
            previewGrid.Children.Add(previewSurface);

            var activePill = new Border
            {
                CornerRadius = new Avalonia.CornerRadius(8),
                Padding = new Avalonia.Thickness(8, 2),
                Background = accentBrush,
                IsVisible = theme.Key == activeKey,
                Child = new TextBlock
                {
                    Text = "Active",
                    FontSize = 10,
                    FontWeight = Avalonia.Media.FontWeight.Bold,
                    Foreground = accentFgBrush
                }
            };

            var titleRow = new DockPanel();
            DockPanel.SetDock(activePill, Dock.Right);
            titleRow.Children.Add(activePill);
            titleRow.Children.Add(new TextBlock
            {
                Text = theme.DisplayName,
                TextWrapping = theme.Key == ArasThemeManager.MaterialKey
                    ? Avalonia.Media.TextWrapping.Wrap : Avalonia.Media.TextWrapping.NoWrap,
                FontWeight = Avalonia.Media.FontWeight.Bold,
                FontSize = 14,
                Foreground = textPriBrush,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            });

            var cardBody = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    previewGrid,
                    titleRow,
                    new TextBlock
                    {
                        Text = theme.Tagline,
                        FontSize = 11.5,
                        Foreground = textSecBrush,
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap
                    }
                }
            };

            var card = new Button
            {
                Width = 170,
                Margin = new Avalonia.Thickness(0, 0, 12, 12),
                Content = cardBody,
                Background = bgBrush,
                BorderBrush = borderBrush
            };
            Avalonia.Automation.AutomationProperties.SetName(card, theme.DisplayName);
            Avalonia.Automation.AutomationProperties.SetHelpText(card, theme.Tagline);
            card.Classes.Add("ArasThemeCard");
            if (theme.Key == activeKey)
            {
                card.Classes.Add("active");
            }

            var capturedKey = theme.Key;
            card.Click += async (_, _) =>
            {
                // Show the selection immediately without resizing/reparenting card contents
                // while another pointer gesture is in flight.
                foreach (var (choice, entry) in _themeCardMap)
                    entry.Card.Classes.Set("active", choice == capturedKey);
                await ArasThemeManager.SelectAndSaveAsync(capturedKey);
            };

            _themeCardMap[theme.Key] = (card, activePill);
            wpThemeCards.Children.Add(card);
        }
    }

    private void RefreshArasThemeCardSelection(string selectedKey)
    {
        UpdateThemeCatalogDescription(selectedKey);
        foreach (var (key, pair) in _themeCardMap)
        {
            var isSelected = key == selectedKey;
            pair.Card.Classes.Set("active", isSelected);
            pair.ActivePill.IsVisible = isSelected;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        settingsTabs.SelectionChanged -= SettingsSectionChanged;
        _sheetEntrance.Dispose();
        foreach (var entrance in _sectionEntrances.Values) entrance.Dispose();
        ArasThemeManager.ThemeChanged -= _onThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }
}
