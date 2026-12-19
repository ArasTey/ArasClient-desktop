using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Controls;

public partial class PresetFieldControl : UserControl
{
    private bool _isMultiline;
    private bool _showsText = true;
    private PresetFieldViewModel? _registered;
    private IDisposable? _handler;

    public PresetFieldControl()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as PresetFieldViewModel);
        Attach(DataContext as PresetFieldViewModel);
    }

    public bool IsMultiline
    {
        get => _isMultiline;
        set
        {
            _isMultiline = value;
            txtValue.AcceptsReturn = value;
            txtValue.TextWrapping = value ? TextWrapping.Wrap : TextWrapping.NoWrap;
            txtValue.MinLines = value ? 3 : 1;
            txtValue.MaxLines = value ? 8 : 1;
            txtValue.Classes.Set("TextArea", value);
        }
    }

    public bool ShowsText
    {
        get => _showsText;
        set
        {
            _showsText = value;
            txtValue.IsVisible = value;
        }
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
        ToolTip.SetTip(btnChoose, vm.ChooseTip);
        AutomationProperties.SetName(btnChoose, vm.ChooseTip);
        _handler = vm.ReplaceInteraction.RegisterHandler(async interaction =>
        {
            var (setting, pick) = interaction.Input;
            var choice = await UI.ShowChoice(
                string.Format(ResUI.TbPresetReplaceTitle, setting),
                string.Format(ResUI.TbPresetReplaceMessage, setting, pick),
                [ResUI.TbPresetReplace, ResUI.TbCancel],
                cancelIndex: 1);
            interaction.SetOutput(choice == 0);
        });
    }

    private void BtnChoose_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not PresetFieldViewModel vm)
        {
            return;
        }
        var flyout = new MenuFlyout();
        for (var index = 0; index < vm.PickNames.Count; index++)
        {
            if (index == 1)
            {
                flyout.Items.Add(new Separator());
            }
            var pick = index;
            var item = new MenuItem { Header = vm.PickNames[index] };
            item.Click += async (_, _) => await vm.ChooseAtAsync(pick);
            flyout.Items.Add(item);
        }
        flyout.ShowAt(btnChoose);
    }
}
