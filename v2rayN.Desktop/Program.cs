using LiquidGlassAvaloniaUI;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Manager;

namespace ArasClient.Desktop;

internal class Program
{
    public static EventWaitHandle ProgramStarted;
    private static Mutex? _instanceMutex;
    internal static Task? ComponentSetup { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            if (OnStartup(args) == false)
            {
                Environment.Exit(0);
                return;
            }

            // Config/preferences and tables exist now. The desktop may initialize its
            // platform, fonts and theme alongside migrations but may not observe
            // profiles, bind app commands or show the window before they finish.
            ComponentSetup = Task.Run(AppManager.Instance.InitComponentsAsync);
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            try
            {
                Logging.SaveLog("ArasClient_FatalStartup", ex);
            }
            catch { }
            throw;
        }
    }

    private static bool OnStartup(string[]? Args)
    {
        if (Utils.IsWindows())
        {
            var exePathKey = Utils.GetMd5(Utils.GetExePath());
            var rebootas = (Args ?? []).Any(t => t == Global.RebootAs);
            ProgramStarted = new EventWaitHandle(false, EventResetMode.AutoReset, exePathKey, out var bCreatedNew);
            if (!rebootas && !bCreatedNew)
            {
                ProgramStarted.Set();
                return false;
            }
        }
        else
        {
            _instanceMutex = new Mutex(true, "ArasClient", out var bOnlyOneInstance);
            if (!bOnlyOneInstance)
            {
                return false;
            }
        }

        if (!AppManager.Instance.InitApp())
        {
            return false;
        }

        AppManager.Instance.WindowDialog = new WindowDialog();
        return true;
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>()
           .UsePlatformDetect()
           .UseLiquidGlassPerformanceDefaults()
           .WithFontByDefault()
#if DEBUG
           .WithDeveloperTools()
#endif
           .LogToTrace()
           .UseReactiveUI(_ => { });

        // Explicit fallback for a software-only X11 session. Keep the existing GLX/hardware
        // preference by default; a remote or virtual session alone does not imply no GPU.
        if (OperatingSystem.IsLinux() &&
            Environment.GetEnvironmentVariable("ARAS_X11_DIRECT_SOFTWARE") == "1")
        {
            builder = builder.With(new X11PlatformOptions
            {
                RenderingMode = [X11RenderingMode.Software]
            });
        }

        if (OperatingSystem.IsWindows())
        {
            builder = builder.With(new Win32PlatformOptions
            {
                RenderingMode = [Win32RenderingMode.AngleEgl, Win32RenderingMode.Software],
                CompositionMode = [Win32CompositionMode.WinUIComposition, Win32CompositionMode.DirectComposition, Win32CompositionMode.RedirectionSurface]
            });
        }

        if (OperatingSystem.IsMacOS())
        {
            var showInDock = Design.IsDesignMode || ConfigTextHandler.Config.UiItem.MacOSShowInDock;
            builder = builder.With(new MacOSPlatformOptions { ShowInDock = showInDock });
        }

        return builder;
    }
}
