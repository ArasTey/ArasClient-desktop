using System.Collections.Specialized;
using ArasClient.Desktop.Common;
using Avalonia.Controls;
using ServiceLib.Manager;
using ServiceLib.Resx;

namespace ArasClient.Desktop.Controls;

public partial class AetherLogControl : UserControl
{
    private AetherLogViewModel? _vm;

    public AetherLogControl()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as AetherLogViewModel);
        btnCopy.Click += BtnCopy_Click;
    }

    private void Attach(AetherLogViewModel? vm)
    {
        if (ReferenceEquals(_vm, vm))
        {
            return;
        }
        if (_vm != null)
        {
            _vm.Entries.CollectionChanged -= EntriesChanged;
        }
        _vm = vm;
        if (_vm != null)
        {
            _vm.Entries.CollectionChanged += EntriesChanged;
        }
        UpdateEmpty();
    }

    private void EntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateEmpty();
        if (e.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Reset)
        {
            Dispatcher.UIThread.Post(() => scrollLog.ScrollToEnd());
        }
    }

    private async void BtnCopy_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_vm == null || _vm.Entries.Count == 0)
        {
            return;
        }
        await AvaUtils.SetClipboardData(this, _vm.Text);
        NoticeManager.Instance.Enqueue(ResUI.OperationSuccess);
    }

    private void UpdateEmpty()
    {
        var empty = _vm == null || _vm.Entries.Count == 0;
        txtEmpty.IsVisible = empty;
        lstLog.IsVisible = !empty;
        btnCopy.IsEnabled = !empty;
        if (!empty)
        {
            Dispatcher.UIThread.Post(() => scrollLog.ScrollToEnd());
        }
    }
}
