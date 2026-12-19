using System.Collections.Specialized;
using Avalonia.Controls.DataGridDragDrop;
using Avalonia.VisualTree;
using DialogHostAvalonia;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Views;

public partial class ProfilesView : ReactiveUserControl<ProfilesViewModel>
{
    private static Config _config;
    private static readonly string _tag = "ProfilesView";
    private bool _isDndRegistered = false;

    public ProfilesView()
    {
        InitializeComponent();

        _config = ConfigTextHandler.Config;

        menuSelectAll.Click += menuSelectAll_Click;
        btnAutofitColumnWidth.Click += BtnAutofitColumnWidth_Click;
        txtServerFilter.KeyDown += TxtServerFilter_KeyDown;
        lstProfiles.KeyDown += LstProfiles_KeyDown;
        lstProfiles.SelectionChanged += lstProfiles_SelectionChanged;
        lstProfiles.DoubleTapped += LstProfiles_DoubleTapped;
        lstProfiles.Sorting += LstProfiles_Sorting;
        lstProfileCards.KeyDown += LstProfiles_KeyDown;
        lstProfileCards.SelectionChanged += LstProfileCards_SelectionChanged;
        lstProfileCards.DoubleTapped += LstProfiles_DoubleTapped;
        lstProfileCards.AddHandler(PointerReleasedEvent, LstProfileCards_PointerReleased, RoutingStrategies.Bubble, true);
        lstCompactRows.KeyDown += LstProfiles_KeyDown;
        lstCompactRows.SelectionChanged += LstCompactRows_SelectionChanged;
        lstCompactRows.DoubleTapped += LstProfiles_DoubleTapped;
        lstCompactRows.AddHandler(PointerReleasedEvent, LstCompactRows_PointerReleased, RoutingStrategies.Bubble, true);
        svProfileCards.SizeChanged += SvProfileCards_SizeChanged;
        btnToggleViewMode.Click += BtnToggleViewMode_Click;
        svGroupTabs.PointerWheelChanged += (_, e) =>
        {
            if (Math.Abs(e.Delta.Y) > 0.01)
            {
                svGroupTabs.Offset = new Vector(Math.Max(0, svGroupTabs.Offset.X - e.Delta.Y * 36), svGroupTabs.Offset.Y);
                e.Handled = true;
            }
        };
        btnEmptyImportClipboard.Click += BtnEmptyImportClipboard_Click;
        menuQuickAddScan.IsVisible = Utils.IsWindows();
        menuEmptyAddScan.IsVisible = Utils.IsWindows();
        SetupColumnHeaderContextMenu();

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.ProfileItems, v => v.lstProfiles.ItemsSource).DisposeWith(disposables);
            this.WhenAnyValue(x => x.ViewModel!.SelectedProfile)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(selected =>
                {
                    if (_isCardView)
                    {
                        if (_isCompactMode)
                        {
                            if (!ReferenceEquals(lstCompactRows.SelectedItem, selected))
                            {
                                lstCompactRows.SelectedItem = selected;
                            }
                        }
                        else if (!ReferenceEquals(lstProfileCards.SelectedItem, selected))
                        {
                            lstProfileCards.SelectedItem = selected;
                        }
                    }
                    else if (!ReferenceEquals(lstProfiles.SelectedItem, selected))
                    {
                        lstProfiles.SelectedItem = selected;
                    }
                })
                .DisposeWith(disposables);

            var emptyStateSub = new SingleReplaceableDisposable().DisposeWith(disposables);
            this.WhenAnyValue(x => x.ViewModel!.ProfileItems)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(items =>
                {
                    if (items is not null)
                    {
                        NotifyCollectionChangedEventHandler handler = (_, _) => UpdateEmptyState();
            Dispatcher.UIThread.Post(() => UpdateResponsiveCardWidth(svProfileCards.Bounds.Width), DispatcherPriority.Background);
                        items.CollectionChanged += handler;
                        emptyStateSub.Create(new ActionDisposable(() => items.CollectionChanged -= handler));
                    }
                    else
                    {
                        emptyStateSub.Create(null);
                    }

                    UpdateEmptyState();
                })
                .DisposeWith(disposables);

            // this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.lstGroup.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSub, v => v.lstGroup.SelectedItem).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ServerFilter, v => v.txtServerFilter.Text).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.EditSubCmd, v => v.btnEditSub).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.EditSubCmd, v => v.menuSubEdit).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSubCmd, v => v.menuSubAdd).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.DeleteSubCmd, v => v.menuSubDelete).DisposeWith(disposables);

            //servers delete
            this.BindCommand(ViewModel, vm => vm.EditServerCmd, v => v.menuEditServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveServerCmd, v => v.menuRemoveServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveDuplicateServerCmd, v => v.menuRemoveDuplicateServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CopyServerCmd, v => v.menuCopyServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SetDefaultServerCmd, v => v.menuSetDefaultServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ShareServerCmd, v => v.menuShareServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupAllServerCmd, v => v.menuGenGroupAllServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupRegionServerCmd, v => v.menuGenGroupRegionServer).DisposeWith(disposables);

            //servers move
            //this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.cmbMoveToGroup.ItemsSource).DisposeWith(disposables);
            //this.Bind(ViewModel, vm => vm.SelectedMoveToGroup, v => v.cmbMoveToGroup.SelectedItem).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.MoveTopCmd, v => v.menuMoveTop).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveUpCmd, v => v.menuMoveUp).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveDownCmd, v => v.menuMoveDown).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveBottomCmd, v => v.menuMoveBottom).DisposeWith(disposables);

            //servers ping
            this.BindCommand(ViewModel, vm => vm.MixedTestServerCmd, v => v.menuMixedTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.TcpingServerCmd, v => v.menuTcpingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RealPingServerCmd, v => v.menuRealPingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.UdpTestServerCmd, v => v.menuUdpTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SpeedServerCmd, v => v.menuSpeedServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SortServerResultCmd, v => v.menuSortServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SortServerResultCmd, v => v.btnSortByPing).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveInvalidServerResultCmd, v => v.menuRemoveInvalidServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.FastRealPingCmd, v => v.btnFastRealPing).DisposeWith(disposables);

            //servers export
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigCmd, v => v.menuExport2ClientConfig).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigClipboardCmd, v => v.menuExport2ClientConfigClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlCmd, v => v.menuExport2ShareUrl).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlBase64Cmd, v => v.menuExport2ShareUrlBase64).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2InnerUriCmd, v => v.menuExport2InnerUri).DisposeWith(disposables);

            if (_config.UiItem.EnableDragDropSort && !_isDndRegistered)
            {
                lstProfiles.CanUserReorderRows = true;
                lstProfiles.RowDragHandle = DataGridRowDragHandle.RowHeaderAndRow;
                lstProfiles.RowDragHandleVisible = false;
                var rowDragDropOptions = new DataGridRowDragDropOptions()
                {
                    AllowedEffects = DragDropEffects.Move,
                    DragSelectedRows = true,
                    SuppressSelectionDragFromDragHandle = true,
                };
                lstProfiles.RowDragDropOptions = rowDragDropOptions;
                lstProfiles.RowDropHandler = new ProfileRowDropHandler(ViewModel);
                _isDndRegistered = true;
            }

            ViewModel.ShowYesNoInteraction.RegisterHandler(async interaction =>
            {
                var message = interaction.Input;
                var result = await UI.ShowYesNo(message);
                interaction.SetOutput(result == ButtonResult.Yes);
            }).DisposeWith(disposables);

            ViewModel.SaveFileDialogInteraction.RegisterHandler(async interaction =>
            {
                var viewModel = ViewModel;
                if (viewModel is null)
                {
                    interaction.SetOutput(false);
                    return;
                }
                var profileItem = interaction.Input;
                var fileName = await UI.SaveFileDialog("");
                if (fileName.IsNullOrEmpty())
                {
                    interaction.SetOutput(false);
                    return;
                }
                await viewModel.Export2ClientConfigResult(fileName, profileItem);
                interaction.SetOutput(true);
            }).DisposeWith(disposables);

            ViewModel.SetClipboardDataInteraction.RegisterHandler(async interaction =>
            {
                var strData = interaction.Input;
                await AvaUtils.SetClipboardData(this, strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ProfilesFocusInteraction.RegisterHandler(interaction =>
            {
                if (_isCardView)
                {
                    (_isCompactMode ? lstCompactRows : lstProfileCards).Focus();
                }
                else
                {
                    lstProfiles.Focus();
                }
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ShareServerInteraction.RegisterHandler(async interaction =>
            {
                var url = interaction.Input;
                if (url.IsNullOrEmpty())
                {
                    interaction.SetOutput(RxVoid.Default);
                    return;
                }
                await ShareServer(url);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshServersBizInteraction.RegisterHandler(interaction =>
            {
                Dispatcher.UIThread.Post(RefreshServersBiz, DispatcherPriority.Default);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.AdjustMainLvColWidthInteraction.RegisterHandler(interaction =>
            {
                //AutofitColumnWidth();
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            AppEvents.AppExitRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(_ => StorageUI())
              .DisposeWith(disposables);
        });

        RestoreUI();
        UpdateActiveServerListVisibility();
        UpdateEmptyState();
    }

    private void BtnEmptyImportClipboard_Click(object? sender, RoutedEventArgs e)
    {
        AppEvents.AddServerViaClipboardRequested.Publish();
    }

    private void UpdateEmptyState()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var isEmpty = (ViewModel?.ProfileItems?.Count ?? 0) == 0;
            brdEmptyState.IsVisible = isEmpty;
        }, DispatcherPriority.Normal);
    }

    private sealed class ActionDisposable(Action action) : IDisposable
    {
        public void Dispose() => action();
    }

    private async void LstProfiles_Sorting(object? sender, DataGridColumnEventArgs e)
    {
        e.Handled = true;

        if (ViewModel != null && e.Column?.Tag?.ToString() != null)
        {
            await ViewModel.SortServer(e.Column.Tag.ToString());
        }

        e.Handled = false;
    }

    #region Event

    public async Task ShareServer(string url)
    {
        if (url.IsNullOrEmpty())
        {
            return;
        }

        var dialog = new QrcodeView(url);
        await DialogHost.Show(dialog);
    }

    public void RefreshServersBiz()
    {
        if (_isCardView)
        {
            if (lstProfileCards.SelectedIndex >= 0 && lstProfileCards.SelectedItem is not null)
            {
                lstProfileCards.ScrollIntoView(lstProfileCards.SelectedItem);
                UpdateResponsiveCardWidth(svProfileCards.Bounds.Width);
            }
        }
        else if (lstProfiles.SelectedIndex >= 0)
        {
            lstProfiles.ScrollIntoView(lstProfiles.SelectedItem, null);
        }
    }

    private void lstProfiles_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_isCardView && ViewModel != null)
        {
            if (lstProfiles.SelectedItem is ProfileItemModel model)
            {
                ViewModel.SelectedProfile = model;
            }
            ViewModel.SelectedProfiles = lstProfiles.SelectedItems.Cast<ProfileItemModel>().ToList();
        }
    }

    private void LstProfiles_DoubleTapped(object? sender, TappedEventArgs e)
    {
        var source = e.Source as Border;
        if (source?.Name == "HeaderBackground")
        {
            return;
        }

        if (_config.UiItem.DoubleClick2Activate)
        {
            ViewModel?.SetDefaultServer();
        }
        else
        {
            ViewModel?.EditServerAsync();
        }
    }

    //private void LstProfiles_ColumnHeader_Click(object? sender, RoutedEventArgs e)
    //{
    //    var colHeader = sender as DataGridColumnHeader;
    //    if (colHeader == null || colHeader.TabIndex < 0 || colHeader.Column == null)
    //    {
    //        return;
    //    }

    //    var colName = ((MyDGTextColumn)colHeader.Column).ExName;
    //    ViewModel?.SortServer(colName);
    //}

    private bool _isCardView = true;
    private bool _isCompactMode = true;

    public void SetCompactMode(bool isCompact)
    {
        if (_isCompactMode == isCompact) return;
        _isCompactMode = isCompact;
        UpdateActiveServerListVisibility();
    }

    private void UpdateActiveServerListVisibility()
    {
        var showCompact = _isCardView && _isCompactMode;
        var showBubbles = _isCardView && !_isCompactMode;
        var showTable = !_isCardView;

        svCompactRows.IsVisible = showCompact;
        svProfileCards.IsVisible = showBubbles;
        brdTableContainer.IsVisible = showTable;
        lstProfiles.IsVisible = showTable;
        btnAutofitColumnWidth.IsVisible = showTable && !_isCompactMode;
        if (showTable)
        {
            var compactCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Remarks", "ConfigType", "DelayVal", "Port" };
            foreach (var col in lstProfiles.Columns)
            {
                var tag = col.Tag?.ToString() ?? "";
                col.IsVisible = !_isCompactMode || compactCols.Contains(tag);
            }
        }

        var menu = lstCompactRows.ContextMenu ?? lstProfileCards.ContextMenu ?? lstProfiles.ContextMenu;
        lstCompactRows.ContextMenu = null;
        lstProfileCards.ContextMenu = null;
        lstProfiles.ContextMenu = null;

        if (showCompact)
        {
            lstCompactRows.ContextMenu = menu;
        }
        else if (showBubbles)
        {
            lstProfileCards.ContextMenu = menu;
        }
        else
        {
            lstProfiles.ContextMenu = menu;
        }
    }

    private void BtnToggleViewMode_Click(object? sender, RoutedEventArgs e)
    {
        _isCardView = !_isCardView;
        UpdateActiveServerListVisibility();

        if (this.TryFindResource(_isCardView ? "aras_list" : "aras_grid", ActualThemeVariant, out var geom) == true &&
            geom is Avalonia.Media.StreamGeometry sg)
        {
            iconViewMode.Data = sg;
        }
    }

    private void LstCompactRows_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isCardView && _isCompactMode && ViewModel != null)
        {
            if (lstCompactRows.SelectedItem is ProfileItemModel model)
            {
                ViewModel.SelectedProfile = model;
            }
            ViewModel.SelectedProfiles = lstCompactRows.SelectedItems?.Cast<ProfileItemModel>().ToList() ?? [];
        }
    }

    private async void LstCompactRows_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isCardView || !_isCompactMode || ViewModel == null)
        {
            return;
        }
        if (e.InitialPressMouseButton != MouseButton.Left)
        {
            return;
        }
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Shift) || e.KeyModifiers.HasFlag(KeyModifiers.Meta))
        {
            return;
        }
        // Ignore clicks on the inline Edit / Share / Delete action buttons
        if ((e.Source as Visual)?.FindAncestorOfType<Button>() != null)
        {
            return;
        }

        var listBoxItem = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>();
        if (listBoxItem?.DataContext is ProfileItemModel clicked && !string.IsNullOrEmpty(clicked.IndexId))
        {
            ViewModel.SelectedProfile = clicked;
            ViewModel.SelectedProfiles = [clicked];
            if (!clicked.IsActive)
            {
                await ViewModel.SetDefaultServer(clicked.IndexId);
            }
        }
    }

    private void BtnRowConnect_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: ProfileItemModel model } && ViewModel is not null)
        {
            ViewModel.SelectedProfile = model;
            ViewModel.SelectedProfiles = [model];
            ViewModel.SetDefaultServerCmd?.Execute().Subscribe();
        }
    }

    private void BtnRowPing_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: ProfileItemModel model } && ViewModel is not null)
        {
            ViewModel.SelectedProfile = model;
            ViewModel.SelectedProfiles = [model];
            ViewModel.RealPingServerCmd?.Execute().Subscribe();
        }
    }

    private async void BtnRowEdit_Click(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is Control { Tag: ProfileItemModel item } && ViewModel != null)
        {
            ViewModel.SelectedProfile = item;
            ViewModel.SelectedProfiles = [item];
            await ViewModel.EditServerAsync();
        }
    }

    private async void BtnRowShare_Click(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is Control { Tag: ProfileItemModel item } && ViewModel != null)
        {
            ViewModel.SelectedProfile = item;
            ViewModel.SelectedProfiles = [item];
            await ViewModel.ShareServerAsync();
        }
    }

    private async void BtnRowDelete_Click(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is Control { Tag: ProfileItemModel item } && ViewModel != null)
        {
            ViewModel.SelectedProfile = item;
            ViewModel.SelectedProfiles = [item];
            await ViewModel.RemoveServerAsync();
        }
    }

    private void LstProfileCards_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isCardView && ViewModel != null)
        {
            if (lstProfileCards.SelectedItem is ProfileItemModel model)
            {
                ViewModel.SelectedProfile = model;
            }
            ViewModel.SelectedProfiles = lstProfileCards.SelectedItems?.Cast<ProfileItemModel>().ToList() ?? [];
        }
    }

    private void SvProfileCards_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateResponsiveCardWidth(e.NewSize.Width);
    }

    private void UpdateResponsiveCardWidth(double viewportWidth)
    {
        if (viewportWidth <= 80)
        {
            return;
        }
        // Reserve scrollbar room (18px) and compute fluid column count so cards fill edge-to-edge cleanly
        var usable = Math.Max(220.0, viewportWidth - 20.0);
        var cols = Math.Max(1, (int)Math.Floor(usable / 252.0));
        var itemWidth = Math.Floor(usable / cols);
        if (lstProfileCards.ItemsPanelRoot is WrapPanel wrap)
        {
            wrap.ItemWidth = itemWidth;
        }
    }

    private async void LstProfileCards_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isCardView || ViewModel == null)
        {
            return;
        }
        if (e.InitialPressMouseButton != MouseButton.Left)
        {
            return;
        }
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Shift) || e.KeyModifiers.HasFlag(KeyModifiers.Meta))
        {
            return;
        }

        var listBoxItem = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>();
        if (listBoxItem?.DataContext is ProfileItemModel clicked && !string.IsNullOrEmpty(clicked.IndexId))
        {
            ViewModel.SelectedProfile = clicked;
            ViewModel.SelectedProfiles = [clicked];
            if (!clicked.IsActive)
            {
                await ViewModel.SetDefaultServer(clicked.IndexId);
            }
        }
    }

    private void menuSelectAll_Click(object? sender, RoutedEventArgs e)
    {
        if (_isCardView)
        {
            (_isCompactMode ? lstCompactRows : lstProfileCards).SelectAll();
        }
        else
        {
            lstProfiles.SelectAll();
        }
    }

    private void LstProfiles_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta)
        {
            switch (e.Key)
            {
                case Key.A:
                    menuSelectAll_Click(null, null);
                    break;

                case Key.C:
                    ViewModel?.Export2ShareUrlAsync(false);
                    break;

                case Key.D:
                    ViewModel?.EditServerAsync();
                    break;

                case Key.F:
                    ViewModel?.ShareServerAsync();
                    break;

                case Key.O:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Tcping);
                    break;

                case Key.R:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Realping);
                    break;

                case Key.T:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Speedtest);
                    break;

                case Key.E:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Mixedtest);
                    break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case Key.Enter:
                    //case Key.Return:
                    ViewModel?.SetDefaultServer();
                    break;

                case Key.Delete:
                case Key.Back:
                    ViewModel?.RemoveServerAsync();
                    break;

                case Key.T:
                    ViewModel?.MoveServer(EMove.Top);
                    break;

                case Key.U:
                    ViewModel?.MoveServer(EMove.Up);
                    break;

                case Key.D:
                    ViewModel?.MoveServer(EMove.Down);
                    break;

                case Key.B:
                    ViewModel?.MoveServer(EMove.Bottom);
                    break;

                case Key.Escape:
                    ViewModel?.ServerSpeedtestStop();
                    break;
            }
        }
    }

    private void BtnAutofitColumnWidth_Click(object? sender, RoutedEventArgs e)
    {
        AutofitColumnWidth();
    }

    private void AutofitColumnWidth()
    {
        try
        {
            //First scroll horizontally to the initial position to avoid the control crash bug
            if (lstProfiles.SelectedIndex >= 0)
            {
                lstProfiles.ScrollIntoView(lstProfiles.SelectedItem, lstProfiles.Columns[0]);
            }
            else
            {
                var model = lstProfiles.ItemsSource.Cast<ProfileItemModel>();
                if (model.Any())
                {
                    lstProfiles.ScrollIntoView(model.First(), lstProfiles.Columns[0]);
                }
                else
                {
                    return;
                }
            }

            foreach (var it in lstProfiles.Columns)
            {
                it.Width = new DataGridLength(1, DataGridLengthUnitType.Auto);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void TxtServerFilter_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Return)
        {
            ViewModel?.RefreshServers();
        }
    }

    #endregion Event

    #region UI

    private void RestoreUI()
    {
        try
        {
            var lvColumnItem = _config.UiItem.MainColumnItem.OrderBy(t => t.Index).ToList();
            var displayIndex = 0;
            foreach (var item in lvColumnItem)
            {
                foreach (var item2 in lstProfiles.Columns)
                {
                    if (item2.Tag == null)
                    {
                        continue;
                    }
                    if (item2.Tag.Equals(item.Name))
                    {
                        if (item.Width < 0)
                        {
                            item2.IsVisible = false;
                        }
                        else
                        {
                            item2.Width = new DataGridLength(item.Width, DataGridLengthUnitType.Pixel);
                            item2.DisplayIndex = displayIndex++;
                        }
                        if (item.Name.StartsWith("to", StringComparison.CurrentCultureIgnoreCase))
                        {
                            item2.IsVisible = _config.GuiItem.EnableStatistics;
                        }
                        if (item.Name.Equals("IpInfo", StringComparison.CurrentCultureIgnoreCase))
                        {
                            item2.IsVisible = _config.SpeedTestItem.IPAPIUrl.IsNotEmpty() && !_config.UiItem.HideColumnIpInfo;
                        }
                    }
                }
            }
            lstProfiles.FrozenColumnCount = _config.UiItem.FrozenColumnCount ?? 0;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private async void CopyIpInfo_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is MenuItem { CommandParameter: string text } && !text.IsNullOrEmpty())
            {
                await AvaUtils.SetClipboardData(this, text);
            }
        }
        catch
        {
            // Ignore
        }
    }

    private void StorageUI()
    {
        try
        {
            _config.UiItem.FrozenColumnCount = lstProfiles.FrozenColumnCount;
            List<ColumnItem> lvColumnItem = [];
            foreach (var item2 in lstProfiles.Columns)
            {
                if (item2.Tag == null)
                {
                    continue;
                }
                lvColumnItem.Add(new()
                {
                    Name = (string)item2.Tag,
                    Width = (int)(item2.IsVisible == true ? item2.ActualWidth : -1),
                    Index = item2.DisplayIndex
                });
            }
            _config.UiItem.MainColumnItem = lvColumnItem;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void SetupColumnHeaderContextMenu()
    {
        lstProfiles.AddHandler(PointerPressedEvent, (sender, e) =>
        {
            if (e.GetCurrentPoint(lstProfiles).Properties.IsRightButtonPressed)
            {
                var header = (e.Source as Visual)?.FindAncestorOfType<DataGridColumnHeader>();
                if (header?.OwningColumn != null)
                {
                    e.Handled = true;
                    ShowColumnHeaderContextMenu(header, header.OwningColumn);
                }
            }
        }, RoutingStrategies.Tunnel);
    }

    private void ShowColumnHeaderContextMenu(DataGridColumnHeader header, DataGridColumn column)
    {
        var menu = new ContextMenu();
        var colTitle = column.Header?.ToString() ?? string.Empty;

        var visibleColumns = lstProfiles.Columns
            .Where(c => c.IsVisible)
            .OrderBy(c => c.DisplayIndex < 0 ? int.MaxValue : c.DisplayIndex)

            .ToList();
        var targetIndex = visibleColumns.IndexOf(column);
        var targetCount = targetIndex >= 0 ? targetIndex + 1 : 0;

        var autofitColumnWidthColumn = new MenuItem
        {
            Header = ResUI.menuProfileAutofitColumnWidth,
        };
        autofitColumnWidthColumn.Click += (s, ev) =>
        {
            AutofitColumnWidth();
        };

        var hideColumn = new MenuItem
        {
            Header = ResUI.menuHideThisColumn,
            IsEnabled = column.IsVisible,
        };
        hideColumn.Click += (s, ev) =>
        {
            column.IsVisible = false;
        };

        var showColumns = new MenuItem
        {
            Header = ResUI.menuShowColumns,
        };
        var dgColumnLst = lstProfiles.Columns.OrderBy(c => c.DisplayIndex < 0 ? int.MaxValue : c.DisplayIndex).ToList();
        foreach (var col in dgColumnLst)
        {
            var columnItem = new MenuItem
            {
                Header = col.Header,
                IsChecked = col.IsVisible,
                IsEnabled = col.CanUserHide,
                Padding = new Thickness(6, 2),
                StaysOpenOnClick = true,
                ToggleType = MenuItemToggleType.CheckBox,
            };
            columnItem.Click += (_, _) => col.IsVisible = columnItem.IsChecked;
            showColumns.Items.Add(columnItem);
        }

        var freezeToHereStr = ResUI.menuFreezeToThisColumn;
        if (!string.IsNullOrEmpty(colTitle))
        {
            freezeToHereStr += $" ({colTitle})";
        }
        var freezeToHere = new MenuItem
        {
            Header = freezeToHereStr,
            IsEnabled = targetCount > 0,
        };
        freezeToHere.Click += (s, ev) =>
        {
            lstProfiles.FrozenColumnCount = targetCount;
        };

        var unfreezeAll = new MenuItem
        {
            Header = ResUI.menuUnfreezeAllColumns,
            IsEnabled = lstProfiles.FrozenColumnCount > 0,
        };
        unfreezeAll.Click += (s, ev) =>
        {
            lstProfiles.FrozenColumnCount = 0;
        };

        var statusItemStr = string.Format(ResUI.menuCurrentlyFrozenColumns, lstProfiles.FrozenColumnCount);
        var statusItem = new MenuItem
        {
            Header = statusItemStr,
            IsEnabled = false,
        };

        menu.Items.Add(autofitColumnWidthColumn);
        menu.Items.Add(new Separator());
        menu.Items.Add(hideColumn);
        menu.Items.Add(showColumns);
        menu.Items.Add(new Separator());
        menu.Items.Add(freezeToHere);
        menu.Items.Add(unfreezeAll);
        menu.Items.Add(new Separator());
        menu.Items.Add(statusItem);

        header.ContextMenu = menu;
        menu.Open(header);
    }

    #endregion UI

    private sealed class ProfileRowDropHandler(ProfilesViewModel viewModel) : IDataGridRowDropHandler
    {
        private readonly DataGridRowReorderHandler _reorderHandler = new();

        public bool Validate(DataGridRowDropEventArgs args)
        {
            ArgumentNullException.ThrowIfNull(args);
            return _reorderHandler.Validate(args);
        }

        public bool Execute(DataGridRowDropEventArgs args)
        {
            ArgumentNullException.ThrowIfNull(args);

            if (!_reorderHandler.Execute(args))
            {
                return false;
            }

            if (viewModel?.ProfileItems != null)
            {
                for (var index = 0; index < viewModel.ProfileItems.Count; index++)
                {
                    var item = viewModel.ProfileItems[index];
                    var sort = (index + 1) * 10;
                    item.Sort = sort;
                    ProfileExManager.Instance.SetSort(item.IndexId, sort);
                }
            }

            return true;
        }
    }
}
