using Avalonia.Controls;
using Avalonia.Interactivity;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Controls;

public partial class PresetFieldControl : UserControl
{
    private PresetFieldViewModel? _registered;
    private IDisposable? _handler;

    public PresetFieldControl()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as PresetFieldViewModel);
    }

    private void Attach(PresetFieldViewModel? vm)
    {
        if (ReferenceEquals(_registered, vm))
        {
            return;
        }
        _handler?.Dispose();
        _handler = null;
        _registered = vm;
        if (vm == null)
        {
            return;
        }
        _handler = vm.ReplaceInteraction.RegisterHandler(async interaction =>
        {
            var (setting, pick) = interaction.Input;
            var result = await UI.ShowYesNo(string.Format(ResUI.TbPresetReplaceMessage, setting, pick));
            interaction.SetOutput(result == ButtonResult.Yes);
        });
    }

    private void BtnChoose_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PresetFieldViewModel vm)
        {
            return;
        }
        var flyout = new MenuFlyout();
        for (var index = 0; index < vm.PickNames.Count; index++)
        {
            var pick = index;
            var item = new MenuItem { Header = vm.PickNames[index] };
            item.Click += async (_, _) => await vm.ChooseAtAsync(pick);
            flyout.Items.Add(item);
        }
        flyout.ShowAt(btnChoose);
    }
}
