using Avalonia.Controls.Primitives;
using Avalonia.Data;
using ArasClient.Desktop.Base;

namespace ArasClient.Desktop.Views;

public partial class AetherKeysWindow : WindowBase<AetherKeysViewModel>
{
    public AetherKeysWindow()
    {
        InitializeComponent();

        Closed += (_, _) => ViewModel?.OnClosed();
        btnClose.Click += (s, e) => Close();

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.ExitNode, v => v.exitNodeField.DataContext).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.FinalMask, v => v.presetFinalMask.DataContext).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.DialMode, v => v.presetDialMode.DataContext).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Log, v => v.logPanel.DataContext).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.KindOptions, v => v.lstKinds.ItemsSource).DisposeWith(disposables);
            this.WhenAnyValue(v => v.ViewModel)
                .KeepNotNull()
                .Subscribe(vm =>
                {
                    foreach (var apiField in new[] { cmbApiAddress, cmbApiSni, cmbApiHost })
                    {
                        apiField.DisplayMemberBinding = new Binding(nameof(ApiNameOption.Display));
                        TextSearch.SetTextBinding(apiField, new Binding(nameof(ApiNameOption.Value)));
                        apiField.ItemsSource = vm.ApiNameOptions;
                    }
                    cmbEchDns.ItemsSource = vm.EchDnsOptions;
                    cmbEchDomain.ItemsSource = vm.EchDomainOptions;
                    cmbFingerprint.ItemsSource = vm.FingerprintLabels;
                })
                .DisposeWith(disposables);

            this.Bind(ViewModel, vm => vm.ApiAddress, v => v.cmbApiAddress.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ApiSni, v => v.cmbApiSni.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ApiHost, v => v.cmbApiHost.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ApiAddressHeldName, v => v.txtApiAddressHeld.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ApiAddressHeldName, v => v.txtApiAddressHeld.IsVisible, name => !string.IsNullOrEmpty(name)).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ApiSniHeldName, v => v.txtApiSniHeld.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ApiSniHeldName, v => v.txtApiSniHeld.IsVisible, name => !string.IsNullOrEmpty(name)).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ApiHostHeldName, v => v.txtApiHostHeld.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ApiHostHeldName, v => v.txtApiHostHeld.IsVisible, name => !string.IsNullOrEmpty(name)).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Fragment, v => v.togFragment.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentSize, v => v.txtFragmentSize.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FragmentDelay, v => v.txtFragmentDelay.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.Ech, v => v.togEch.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EchDns, v => v.cmbEchDns.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.EchDomain, v => v.cmbEchDomain.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FingerprintIndex, v => v.cmbFingerprint.SelectedIndex).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.DialMode, v => v.presetDialMode.DataContext).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.CommandText, v => v.txtCommand.Text).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.Fragment, v => v.rowFragmentSize.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Fragment, v => v.rowFragmentDelay.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Ech, v => v.rowEchDns.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Ech, v => v.rowEchDomain.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ExitNode.IsFreedom, v => v.presetFinalMask.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.ExitNode.IsFreedom, v => v.presetDialMode.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotRenewing, v => v.panelSettings.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.NotRenewing, v => v.txtCommand.IsEnabled).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.GetKeysText, v => v.btnGetKeys.Content).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.IsRenewing, v => v.barRenewing.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.IsRenewing, v => v.btnCancelRenew.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Blocked, v => v.rowBlocked.IsVisible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.CoreAvailable, v => v.rowCoreUnavailable.IsVisible, available => !available).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.CommandIsCustom, v => v.panelCommandCustom.IsVisible).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.GetKeysCmd, v => v.btnGetKeys).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CancelCmd, v => v.btnCancelRenew).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.UseSettingsCmd, v => v.btnUseSettings).DisposeWith(disposables);
        });
    }
}
