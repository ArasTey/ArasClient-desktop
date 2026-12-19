using System.Runtime.InteropServices;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Base;

internal static class WindowsDwmHelper
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWA_TEXT_COLOR = 36;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMSBT_NONE = 1;
    private const int DWMSBT_TRANSIENTWINDOW = 3; // Windows 11 Native Frosted Acrylic Blur
    private const int DWMWA_COLOR_DEFAULT = unchecked((int)0xFFFFFFFF);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void ApplyDarkTitlebar(Window window) => ApplyThemeTitlebar(window);

    public static void ApplyThemeTitlebar(Window window)
    {
        var theme = ArasThemeManager.GetTheme(ConfigTextHandler.Config?.UiItem?.CurrentTheme);
        // Default theme now renders its own solid rounded iOS surface.
        var isCrystal = false;

        // Apply Avalonia window-level transparency & background dynamically
        if (isCrystal)
        {
            window.TransparencyLevelHint =
            [
                WindowTransparencyLevel.AcrylicBlur,
                WindowTransparencyLevel.Mica,
                WindowTransparencyLevel.Blur,
                WindowTransparencyLevel.Mica,
                WindowTransparencyLevel.None
            ];
            window.Background = Brushes.Transparent;
        }
        else
        {
            window.TransparencyLevelHint = [WindowTransparencyLevel.None];
            if (Application.Current?.Resources.TryGetResource("ArasWindowBgBrush", null, out var bgObj) == true && bgObj is IBrush bgBrush)
            {
                window.Background = bgBrush;
            }
        }

        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            var handle = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            var dark = theme.IsLight ? 0 : 1;
            _ = DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
            var cornerPref = DWMWCP_ROUND;
            _ = DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

            if (isCrystal)
            {
                // Let Avalonia WinUIComposition AcrylicBlur control the backdrop cleanly (avoid DWMWA_SYSTEMBACKDROP_TYPE conflict)

                var defaultColor = DWMWA_COLOR_DEFAULT;
                _ = DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref defaultColor, sizeof(int));

                var text = Color.Parse(theme.TextPrimaryHex);
                var textRef = (text.B << 16) | (text.G << 8) | text.R;
                _ = DwmSetWindowAttribute(handle, DWMWA_TEXT_COLOR, ref textRef, sizeof(int));

                var rimRef = (0x70 << 16) | (0x5A << 8) | 0x48;
                _ = DwmSetWindowAttribute(handle, DWMWA_BORDER_COLOR, ref rimRef, sizeof(int));
            }
            else
            {
                var bg = Color.Parse(theme.WindowBgHex);
                var colorRef = (bg.B << 16) | (bg.G << 8) | bg.R;
                _ = DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref colorRef, sizeof(int));

                var text = Color.Parse(theme.TextPrimaryHex);
                var textRef = (text.B << 16) | (text.G << 8) | text.R;
                _ = DwmSetWindowAttribute(handle, DWMWA_TEXT_COLOR, ref textRef, sizeof(int));

                var rim = Color.Parse(theme.GlassRimHex);
                var alpha = rim.A / 255.0;
                var br = (byte)Math.Clamp(Math.Round(rim.R * alpha + bg.R * (1.0 - alpha)), 0, 255);
                var bgc = (byte)Math.Clamp(Math.Round(rim.G * alpha + bg.G * (1.0 - alpha)), 0, 255);
                var bb = (byte)Math.Clamp(Math.Round(rim.B * alpha + bg.B * (1.0 - alpha)), 0, 255);
                var borderRef = (bb << 16) | (bgc << 8) | br;
                _ = DwmSetWindowAttribute(handle, DWMWA_BORDER_COLOR, ref borderRef, sizeof(int));
            }
        }
        catch
        {
            // Ignore on older Windows builds
        }
    }
}

public class WindowBase<TViewModel> : ReactiveWindow<TViewModel> where TViewModel : class
{
    public WindowBase()
    {
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.SubpixelAntialias);
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        Loaded += OnLoaded;
        Loaded += (s, e) =>
        {
            if (Owner != null && !ShowInTaskbar)
            {
                CanMinimize = false;
            }
            WindowsDwmHelper.ApplyThemeTitlebar(this);
        };

        ArasThemeManager.ThemeChanged += OnArasThemeChanged;
    }

    private void OnArasThemeChanged(string _)
    {
        Dispatcher.UIThread.Post(() => WindowsDwmHelper.ApplyThemeTitlebar(this));
    }

    protected virtual void OnLoaded(object? sender, RoutedEventArgs e)
    {
        try
        {
            var isMainWindow = GetType().Name == "MainWindow";
            var sizeKey = isMainWindow ? "MainWindowCompact" : GetType().Name;
            var sizeItem = ConfigTextHandler.GetWindowSizeItem(sizeKey);
            if (sizeItem is null && !isMainWindow)
            {
                return;
            }

            var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
            var scaling = screen.Scaling > 0 ? screen.Scaling : 1.0;
            var workingArea = screen.WorkingArea;

            // First launch (or reset): clamp the default window size to the usable desktop area
            // so the floating bottom tab bar never hides behind the macOS Dock / Windows taskbar.
            var requestedWidth = sizeItem?.Width ?? (Bounds.Width > 0 ? Bounds.Width : Width);
            var requestedHeight = sizeItem?.Height ?? (Bounds.Height > 0 ? Bounds.Height : Height);
            if (double.IsNaN(requestedWidth) || requestedWidth <= 0) requestedWidth = 430;
            if (double.IsNaN(requestedHeight) || requestedHeight <= 0) requestedHeight = 720;

            var usableWidth = Math.Max(240, workingArea.Width / scaling);
            var usableHeight = Math.Max(240, workingArea.Height / scaling);
            if (isMainWindow && OperatingSystem.IsMacOS())
            {
                // macOS auto-hide Dock is not always subtracted from NSScreen.visibleFrame;
                // reserve the Dock strip so the floating bottom tab bar stays reachable.
                var dockInset = Math.Min(76, Math.Max(0, usableHeight - 520));
                usableHeight -= dockInset;
            }
            var width = Math.Min(requestedWidth, usableWidth);
            var height = Math.Min(requestedHeight, usableHeight);

            Width = width;
            Height = height;

            var frameDiff = (FrameSize ?? ClientSize) - ClientSize;
            var totalWidth = (width + frameDiff.Width) * scaling;
            var totalHeight = (height + frameDiff.Height) * scaling;

            var x = workingArea.X + ((workingArea.Width - totalWidth) / 2);
            var usablePixelHeight = usableHeight * scaling;
            var y = workingArea.Y + ((usablePixelHeight - totalHeight) / 2);
            Position = new PixelPoint((int)x, (int)y);
        }
        catch { }
    }

    protected override void OnClosed(EventArgs e)
    {
        ArasThemeManager.ThemeChanged -= OnArasThemeChanged;
        base.OnClosed(e);
        try
        {
            var sizeKey = GetType().Name == "MainWindow" ? "MainWindowCompact" : GetType().Name;
            ConfigTextHandler.SaveWindowSizeItem(sizeKey, Width, Height);
        }
        catch { }
    }
}
