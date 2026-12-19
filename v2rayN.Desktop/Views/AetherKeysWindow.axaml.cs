using ArasClient.Desktop.Base;

namespace ArasClient.Desktop.Views;

public partial class AetherKeysWindow : WindowBase<AetherKeysViewModel>
{
    public AetherKeysWindow()
    {
        InitializeComponent();

        Closed += (_, _) => ViewModel?.OnClosed();

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.CoreAvailable, v => v.txtCoreUnavailable.IsVisible, available => !available)
                .DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Blocked, v => v.txtBlocked.IsVisible).DisposeWith(disposables);
        });
    }

    private void BtnClose_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
