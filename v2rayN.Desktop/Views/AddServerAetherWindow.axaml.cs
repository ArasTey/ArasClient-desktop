using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using ArasClient.Desktop.Base;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Views;

public partial class AddServerAetherWindow : WindowBase<AddServerAetherViewModel>
{
    public AddServerAetherWindow()
    {
        InitializeComponent();
        DropDownFit.Attach(cmbPsiphonRegion);
        DropDownFit.Attach(cmbHandshakeVia);
        DropDownFit.Attach(cmbTransport);

        Loaded += Window_Loaded;
        Closed += (_, _) => ViewModel?.OnClosed();
        btnCancel.Click += (s, e) => Close();
        btnAetherClose.Click += (s, e) => Close();
        Title = nameof(EConfigType.Aether);

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.ExitNode, v => v.exitNodeField.DataContext).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.FinalMask, v => v.presetFinalMask.DataContext).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Log, v => v.logPanel.DataContext).DisposeWith(disposables);

            this.WhenAnyValue(v => v.ViewModel)
                .KeepNotNull()
                .Subscribe(vm =>
                {
                    cmbProtocol.ItemsSource = vm.ProtocolLabels;
                    cmbTransport.ItemsSource = vm.TransportLabels;
                    cmbEchDns.ItemsSource = vm.EchDnsOptions;
                    cmbEchDomain.ItemsSource = vm.EchDomainOptions;
                    cmbScanMode.ItemsSource = vm.ScanModeLabels;
                    cmbObfuscation.ItemsSource = vm.ObfuscationLabels;
                    cmbFingerprint.ItemsSource = vm.FingerprintLabels;
                    cmbOpener.ItemsSource = vm.OpenerLabels;
                    cmbPsiphon.ItemsSource = vm.PsiphonLabels;
                    cmbPsiphonMode.ItemsSource = vm.PsiphonModeLabels;
                    cmbPsiphonTactics.ItemsSource = vm.PsiphonTacticsLabels;
                    cmbTor.ItemsSource = vm.TorLabels;
                    cmbTorBridges.ItemsSource = vm.TorBridgesLabels;
                    cmbTorRelays.ItemsSource = vm.TorRelaysLabels;
                    cmbNat64.DisplayMemberBinding = new Binding(nameof(ApiNameOption.Display));
                    TextSearch.SetTextBinding(cmbNat64, new Binding(nameof(ApiNameOption.Value)));
                    cmbNat64.ItemsSource = vm.Nat64Options;
                    cmbIpVersion.ItemsSource = vm.IpVersionLabels;
                    cmbTargetStrategy.ItemsSource = vm.TargetStrategyLabels;
                })
                .DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.PsiphonCdnSetOptions, v => v.lstPsiphonCdnSets.ItemsSource).DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel!.PsiphonRegionLabels)
                .Subscribe(labels => cmbPsiphonRegion.ItemsSource = labels)
                .DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel!.HandshakeViaLabels)
                .Subscribe(labels => cmbHandshakeVia.ItemsSource = labels)
                .DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.Remarks, v => v.txtRemarks.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ProtocolIndex, v => v.cmbProtocol.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TransportIndex, v => v.cmbTransport.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.MasqueSni, v => v.txtMasqueSni.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Fragment, v => v.togFragment.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentSize, v => v.txtFragmentSize.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentDelay, v => v.txtFragmentDelay.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Ech, v => v.togEch.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EchDns, v => v.cmbEchDns.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EchDomain, v => v.cmbEchDomain.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ScanModeIndex, v => v.cmbScanMode.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ObfuscationIndex, v => v.cmbObfuscation.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FingerprintIndex, v => v.cmbFingerprint.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.OpenerIndex, v => v.cmbOpener.SelectedIndex).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.DialMode, v => v.presetDialMode.DataContext).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonIndex, v => v.cmbPsiphon.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.HandshakeViaIndex, v => v.cmbHandshakeVia.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonModeIndex, v => v.cmbPsiphonMode.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonTacticsIndex, v => v.cmbPsiphonTactics.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonCdnIps, v => v.txtPsiphonCdnIps.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonCdnSni, v => v.txtPsiphonCdnSni.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonCdnSetsExpanded, v => v.expPsiphonCdnSets.IsExpanded).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.PsiphonCdnSetsSummary, v => v.txtPsiphonCdnSetsSummary.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonRegionIndex, v => v.cmbPsiphonRegion.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.PsiphonBundledList, v => v.togPsiphonBundledList.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TorIndex, v => v.cmbTor.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TorBridgesIndex, v => v.cmbTorBridges.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TorRelaysIndex, v => v.cmbTorRelays.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TorBridgeLines, v => v.txtTorBridgeLines.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.WiwOuter, v => v.txtWiwOuter.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.WiwInner, v => v.txtWiwInner.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Nat64, v => v.cmbNat64.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Address, v => v.txtAddress.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Port, v => v.txtPort.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.IpVersionIndex, v => v.cmbIpVersion.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.OtherSettingsExpanded, v => v.expOtherSettings.IsExpanded).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Dns, v => v.txtDns.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ExitLoc, v => v.txtExitLoc.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TcpUserTimeout, v => v.txtTcpUserTimeout.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.TargetStrategyIndex, v => v.cmbTargetStrategy.SelectedIndex).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CommandText, v => v.txtCommand.Text).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.WarpUsed, v => v.rowProtocol.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.CanEditTransport, v => v.cmbTransport.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.TransportState, v => v.transportDescription.Text, AetherEditorCopy.Describe).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.TransportState, v => v.advancedTransportDescription.Text, AetherEditorCopy.Describe).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowTransport, v => v.rowMasqueSni.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowFragment, v => v.rowFragment.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowFragmentSizes, v => v.rowFragmentSize.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowFragmentSizes, v => v.rowFragmentDelay.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowEch, v => v.rowEch.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowEchFields, v => v.rowEchDns.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowEchFields, v => v.rowEchDomain.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.WarpUsed, v => v.rowScanMode.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowObfuscation, v => v.rowObfuscation.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowTransport, v => v.rowFingerprint.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowOpener, v => v.rowOpener.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ExitNode.IsFreedom, v => v.presetFinalMask.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ExitNode.IsFreedom, v => v.presetDialMode.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowHandshakeVia, v => v.rowHandshakeVia.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowPsiphonUnavailable, v => v.rowPsiphonUnavailable.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowPsiphonSettings, v => v.rowPsiphonMode.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowPsiphonSettings, v => v.rowPsiphonTactics.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.PsiphonCdnShown, v => v.rowPsiphonCdnIps.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.PsiphonCdnSniShown, v => v.rowPsiphonCdnSni.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.PsiphonCdnShown, v => v.rowPsiphonCdnSets.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.PsiphonOn, v => v.rowPsiphonRegion.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowPsiphonSettings, v => v.rowPsiphonBundledList.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowPsiphonSettings, v => v.rowClearPsiphon.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowTorTransportsUnavailable, v => v.rowTorTransportsUnavailable.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.TorOn, v => v.rowTorBridges.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.TorRelaysShown, v => v.rowTorRelays.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.TorBridgeLinesShown, v => v.rowTorBridgeLines.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowHops, v => v.rowOuterHop.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowHops, v => v.rowInnerHop.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowNat64, v => v.rowNat64.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.InnerHopHint, v => v.txtWiwInner.PlaceholderText).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowEndpoint, v => v.rowAddress.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowEndpoint, v => v.rowPort.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.WarpUsed, v => v.rowIpVersion.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.WarpUsed, v => v.rowDns.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.WarpUsed, v => v.rowExitLoc.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowTcpUserTimeout, v => v.rowTcpUserTimeout.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ExitNode.IsFreedom, v => v.txtTcpUserTimeout.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.WarpUsed, v => v.rowScan.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ShowScanBlocked, v => v.rowScanBlocked.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.CoreAvailable, v => v.rowCoreUnavailable.IsVisible, available => !available).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ScanText, v => v.btnScan.Content).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.IsScanning, v => v.barScanning.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.IsScanning, v => v.btnCancelScan.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.CommandIsCustom, v => v.panelCommandCustom.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotScanning, v => v.cmbProtocol.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotScanning, v => v.cmbPsiphon.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotScanning, v => v.cmbTor.IsEnabled).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.OpenKeysCmd, v => v.btnRenewKey).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ClearPsiphonCmd, v => v.btnClearPsiphon).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ScanCmd, v => v.btnScan).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CancelScanCmd, v => v.btnCancelScan).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.UseSettingsCmd, v => v.btnUseSettings).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RestoreTransportDefaultCmd, v => v.btnRestoreTransport).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SaveCmd, v => v.btnSave).DisposeWith(disposables);

            ViewModel.KeysMissingInteraction.RegisterHandler(async interaction =>
            {
                var question = interaction.Input;
                List<string> buttons = [question.Scan ? ResUI.TbAetherScanAnyway : ResUI.TbAetherSaveAnyway];
                if (question.CanGetKeys)
                {
                    buttons.Add(ResUI.TbAetherRenewKey);
                }
                buttons.Add(ResUI.TbCancel);
                var choice = await UI.ShowChoice(Title, ResUI.MsgAetherKeysMissing, buttons, cancelIndex: buttons.Count - 1);
                interaction.SetOutput(choice == 0 ? EAetherKeysChoice.Anyway
                    : question.CanGetKeys && choice == 1 ? EAetherKeysChoice.GetKeys
                    : EAetherKeysChoice.Cancel);
            }).DisposeWith(disposables);

            ViewModel.OpenKeysInteraction.RegisterHandler(async interaction =>
            {
                await AppManager.Instance.WindowDialog.ShowDialogAsync(new AetherKeysViewModel());
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });
    }

    private void Window_Loaded(object? sender, RoutedEventArgs e)
    {
        txtRemarks.Focus();
    }
}
