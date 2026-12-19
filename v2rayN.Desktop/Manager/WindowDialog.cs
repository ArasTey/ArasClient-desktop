using ArasClient.Desktop.Base;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Views;

namespace ArasClient.Desktop.Manager;

public class WindowDialog : IWindowDialog
{
    public async Task<bool> ShowDialogAsync<TViewModel>(TViewModel vm)
        where TViewModel : class
    {
        if (vm is OptionSettingViewModel settingsViewModel)
        {
            return await ShowInAppSheetAsync(settingsViewModel);
        }

        var owner = TryGetOwnerWindow();

        var view = SimpleViewLocator.Instance.Build(vm);

        if (view is not WindowBase<TViewModel> window)
        {
            return false;
        }

        window.ViewModel = vm;

        if (vm is ServiceLib.Base.ICloseable closeable)
        {
            closeable.RequestClose += (_, _) => Dispatch(() => window.Close(true));
        }

        var result = await window.ShowDialog<bool>(owner);
        return result;
    }

    private static async Task<bool> ShowInAppSheetAsync(OptionSettingViewModel vm)
    {
        var view = new OptionSettingView { ViewModel = vm };
        void OnRequestClose(object? sender, EventArgs e) =>
            Dispatcher.UIThread.Post(() => DialogHostAvalonia.DialogHost.Close(null, true));
        vm.RequestClose += OnRequestClose;
        try
        {
            var result = await DialogHostAvalonia.DialogHost.Show(view);
            return result is true;
        }
        finally
        {
            vm.RequestClose -= OnRequestClose;
        }
    }

    public static Window TryGetOwnerWindow()
    {
        var desktop = Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime
            ?? throw new InvalidOperationException("Application lifetime is not of type IClassicDesktopStyleApplicationLifetime.");
        var openWindows = desktop.Windows
            .Where(w => w.IsVisible)
            .ToArray();
        if (openWindows.Length == 0)
        {
            return desktop.MainWindow
                ?? throw new InvalidOperationException("No open windows and no main window found.");
        }

        if (openWindows.Length == 1)
        {
            return openWindows[0];
        }

        try
        {
            Window.SortWindowsByZOrder(openWindows);

            var activeTopmost = openWindows.Reverse().FirstOrDefault(w => w.IsActive);
            return activeTopmost ?? openWindows[^1];
        }
        catch
        {
            return desktop.Windows.FirstOrDefault(w => w.IsActive)
                   ?? desktop.MainWindow
                   ?? openWindows[0];
        }
    }

    private static void Dispatch(Action action)
    {
        Dispatcher.UIThread.InvokeAsync(action);
    }
}
