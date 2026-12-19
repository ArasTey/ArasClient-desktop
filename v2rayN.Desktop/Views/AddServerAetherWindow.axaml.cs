using ArasClient.Desktop.Base;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Manager;

namespace ArasClient.Desktop.Views;

public partial class AddServerAetherWindow : WindowBase<AddServerAetherViewModel>
{
    public AddServerAetherWindow()
    {
        InitializeComponent();

        Closed += (_, _) => ViewModel?.OnClosed();

        this.WhenActivated(disposables =>
        {
            this.Bind(ViewModel, vm => vm.TcpUserTimeout, v => v.txtTcpUserTimeout.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.CoreAvailable, v => v.txtCoreUnavailable.IsVisible, available => !available)
                .DisposeWith(disposables);

            ViewModel.KeysMissingInteraction.RegisterHandler(async interaction =>
            {
                var dialog = new AetherKeysMissingDialog(interaction.Input);
                var choice = await dialog.ShowDialog<EAetherKeysChoice>(this);
                interaction.SetOutput(choice);
            }).DisposeWith(disposables);

            ViewModel.OpenKeysInteraction.RegisterHandler(async interaction =>
            {
                await AppManager.Instance.WindowDialog.ShowDialogAsync(new AetherKeysViewModel());
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });
    }

    private void BtnCancel_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
