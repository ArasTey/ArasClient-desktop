using ArasClient.Desktop.Common;
using ArasClient.Desktop.Views;

namespace ArasClient.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        DesktopConnectionPolicy.UseExplicitConnect = true;
        AvaloniaXamlLoader.Load(this);
        // The desktop lifetime applies the persisted palette before building its first window.
        // Keep the default for designer/standalone initialization without retaining an unused palette.
        if (Design.IsDesignMode || ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime)
            ArasThemeManager.ApplyTheme(ArasThemeManager.DefaultThemeKey, notify: false);

        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var viewLocator = SimpleViewLocator.Instance;
        DataTemplates.Add(viewLocator);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (Design.IsDesignMode)
            {
                InitializeMainWindow(desktop, viewLocator);
            }
            else
            {
                // Config migrations never change the persisted theme. The UI can prepare
                // the theme while the worker finishes, without constructing DB-reading VMs.
                ArasThemeManager.ApplyTheme(ConfigTextHandler.Config.UiItem.CurrentTheme, notify: false);
                var components = Program.ComponentSetup ?? Task.Run(AppManager.Instance.InitComponentsAsync);
                if (components.IsCompletedSuccessfully)
                {
                    InitializeMainWindow(desktop, viewLocator);
                }
                else
                {
                    // The lifetime raises Startup just before its first Show/MainLoop.
                    // Post to that loop so a completion cannot accidentally double-Show
                    // or construct an Avalonia view off the dispatcher.
                    desktop.Startup += StartWhenReady;
                    void StartWhenReady(object? sender, ControlledApplicationLifetimeStartupEventArgs args)
                    {
                        desktop.Startup -= StartWhenReady;
                        Dispatcher.UIThread.Post(() => _ = CompleteDesktopStartupAsync(desktop, viewLocator, components));
                    }
                }
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task CompleteDesktopStartupAsync(IClassicDesktopStyleApplicationLifetime desktop,
        SimpleViewLocator viewLocator, Task components)
    {
        var exited = false;
        desktop.Exit += OnExit;
        try
        {
            await components;
            if (exited) return; // nothing to resurrect after an OS/app shutdown
            InitializeMainWindow(desktop, viewLocator);
            desktop.MainWindow!.Show(); // the lifetime's automatic Show has already run
        }
        catch (Exception ex)
        {
            Logging.SaveLog("ArasClient_FatalStartup", ex);
            if (!exited) desktop.Shutdown(1);
        }
        finally
        {
            desktop.Exit -= OnExit;
        }

        void OnExit(object? sender, ControlledApplicationLifetimeExitEventArgs args) => exited = true;
    }

    private void InitializeMainWindow(IClassicDesktopStyleApplicationLifetime desktop, SimpleViewLocator viewLocator)
    {
        Dispatcher.UIThread.VerifyAccess();
        if (!Design.IsDesignMode) DataContext = StatusBarViewModel.Instance;
        var mainWindowViewModel = new MainWindowViewModel();
        var mainWindow = (MainWindow)viewLocator.Build(mainWindowViewModel);
        mainWindow.ViewModel = mainWindowViewModel;
        desktop.MainWindow = mainWindow;
        DesktopSessionTrace.Mark("desktop-main-window-ready");

        if (OperatingSystem.IsMacOS())
            Current?.TryGetFeature<IActivatableLifetime>()?.Activated += OnMacOSActivated;
    }

    #region MacOS Activation

    private void OnMacOSActivated(object? sender, ActivatedEventArgs args)
    {
        if (args.Kind != ActivationKind.Reopen)
        {
            return;
        }

        if ((ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow is not MainWindow mainWindow)
        {
            return;
        }

        var isMiniaturized = MacAppUtils.IsWindowMiniaturized(mainWindow);

        Dispatcher.UIThread.Post(() =>
        {
            if (isMiniaturized)
            {
                RestoreMacOSAccessoryPolicyAfterMiniaturize(mainWindow);
                mainWindow.ShowHideWindow(true);
                return;
            }

            if (!ConfigTextHandler.Config.UiItem.MacOSShowInDock)
            {
                MacAppUtils.SetActivationPolicyAccessory();
            }

            mainWindow.ShowHideWindow(true);
        });
    }

    private static void RestoreMacOSAccessoryPolicyAfterMiniaturize(MainWindow mainWindow)
    {
        if (ConfigTextHandler.Config.UiItem.MacOSShowInDock)
        {
            return;
        }

        mainWindow
            .GetObservable(Window.WindowStateProperty)
            .Skip(1)
            .Where(state => state != WindowState.Minimized)
            .Take(1)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => QueueMacOSAccessoryPolicyRestore(mainWindow));
    }

    private static void QueueMacOSAccessoryPolicyRestore(MainWindow mainWindow)
    {
        DispatcherTimer.RunOnce(() => RestoreMacOSAccessoryPolicy(mainWindow), TimeSpan.FromMilliseconds(300));
    }

    private static void RestoreMacOSAccessoryPolicy(MainWindow mainWindow)
    {
        if (ConfigTextHandler.Config.UiItem.MacOSShowInDock || MacAppUtils.IsWindowMiniaturized(mainWindow))
        {
            return;
        }

        MacAppUtils.SetActivationPolicyAccessory();
        mainWindow.Activate();
        mainWindow.Focus();
    }

    #endregion MacOS Activation

    #region App Event

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject != null)
        {
            Logging.SaveLog("CurrentDomain_UnhandledException", (Exception)e.ExceptionObject);
        }
    }

    private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Logging.SaveLog("TaskScheduler_UnobservedTaskException", e.Exception);
    }

    private async void MenuProxyClearClick(object? sender, EventArgs e)
        => await PattnConnectionPresentation.Instance.SetProxyModeAsync(ESysProxyType.ForcedClear);

    private async void MenuProxySetClick(object? sender, EventArgs e)
        => await PattnConnectionPresentation.Instance.SetProxyModeAsync(ESysProxyType.ForcedChange);

    private async void MenuProxyManualClick(object? sender, EventArgs e)
        => await PattnConnectionPresentation.Instance.SetProxyModeAsync(ESysProxyType.Unchanged);

    private async void MenuProxyPacClick(object? sender, EventArgs e)
        => await PattnConnectionPresentation.Instance.SetProxyModeAsync(ESysProxyType.Pac);

    private async void MenuAddServerViaClipboardClick(object? sender, EventArgs e)
    {
        try
        {
            if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null })
            {
                AppEvents.AddServerViaClipboardRequested.Publish();
                await Task.Delay(1000);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("MenuAddServerViaClipboardClick", ex);
        }
    }

    private async void MenuExit_Click(object? sender, EventArgs e)
    {
        await ArasThemeManager.FlushSelectionAsync();
        await AppManager.Instance.AppExitAsync(false);
        AppManager.Instance.Shutdown(true);
    }

    #endregion App Event
}
