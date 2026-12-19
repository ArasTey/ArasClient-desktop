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
        => FitToWorkingArea(restoreSavedSize: true);

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        // ShowDialog assigns the owner during native realization. One later pass sees both
        // the owner monitor and the realized client size if the platform superseded Loaded.
        Dispatcher.UIThread.Post(() =>
        {
            if (IsVisible && Owner is Window)
                FitToWorkingArea(restoreSavedSize: false);
        }, DispatcherPriority.Background);
    }

    private void FitToWorkingArea(bool restoreSavedSize)
    {
        try
        {
            var isMainWindow = GetType().Name == "MainWindow";
            var sizeKey = isMainWindow ? "MainWindowCompact" : GetType().Name;
            var sizeItem = restoreSavedSize ? ConfigTextHandler.GetWindowSizeItem(sizeKey) : null;
            if (WindowState != WindowState.Normal) return;
            var owner = WindowStartupLocation == WindowStartupLocation.CenterOwner ? Owner as Window : null;
            var screen = (owner is not null
                ? Screens.ScreenFromWindow(owner)
                : Screens.ScreenFromWindow(this)) ?? Screens.ScreenFromWindow(this) ?? Screens.Primary;
            if (screen is null) return;
            var workingArea = screen.WorkingArea;
            if (workingArea.Width <= 0 || workingArea.Height <= 0) return;

            // Work areas are physical pixels; window sizes and native frame trim are logical.
            // Apply the same cap even when there is no saved size on the first launch.
            var desktopScaling = owner?.DesktopScaling ?? DesktopScaling;
            var scaling = double.IsFinite(desktopScaling) && desktopScaling > 0
                ? desktopScaling : (screen.Scaling > 0 ? screen.Scaling : 1);
            var client = ClientSize;
            var frame = FrameSize ?? client;
            var trimX = Math.Max(0, frame.Width - client.Width);
            var trimY = Math.Max(0, frame.Height - client.Height);
            var availableWidth = Math.Max(1, Math.Floor(workingArea.Width / scaling - trimX));
            var usablePixelHeight = workingArea.Height;
            if (isMainWindow && OperatingSystem.IsMacOS())
            {
                // An auto-hidden Dock can be absent from visibleFrame. Reserve the
                // upstream Dock inset only for the main window, leaving modals owner-clamped.
                var dockInset = Math.Min(76, Math.Max(0, usablePixelHeight / scaling - 520));
                usablePixelHeight -= (int)Math.Ceiling(dockInset * scaling);
            }
            var availableHeight = Math.Max(1, Math.Floor(usablePixelHeight / scaling - trimY));
            if (MinWidth > availableWidth) MinWidth = availableWidth;
            if (MinHeight > availableHeight) MinHeight = availableHeight;

            var requestedWidth = sizeItem?.Width ?? (!restoreSavedSize || double.IsNaN(Width) ? client.Width : Width);
            var requestedHeight = sizeItem?.Height ?? (!restoreSavedSize || double.IsNaN(Height) ? client.Height : Height);
            if (isMainWindow)
            {
                // Upstream fallback if the saved/default size has not yet been measured.
                if (!double.IsFinite(requestedWidth) || requestedWidth <= 0) requestedWidth = 430;
                if (!double.IsFinite(requestedHeight) || requestedHeight <= 0) requestedHeight = 720;
            }
            if (!double.IsFinite(requestedWidth) || !double.IsFinite(requestedHeight) ||
                requestedWidth <= 0 || requestedHeight <= 0) return;
            var width = Math.Clamp(requestedWidth, MinWidth, Math.Min(availableWidth, Math.Max(MaxWidth, MinWidth)));
            var height = Math.Clamp(requestedHeight, MinHeight, Math.Min(availableHeight, Math.Max(MaxHeight, MinHeight)));
            var position = Position;
            if (sizeItem is not null || width != requestedWidth) Width = width;
            if (sizeItem is not null || height != requestedHeight) Height = height;
            if (!restoreSavedSize && (width < client.Width || height < client.Height))
            {
                // The protected Avalonia ClientSize setter requests a native application resize
                // even if the desired Width and Height already came from the initial pass.
                ClientSize = new Size(Math.Min(client.Width, width), Math.Min(client.Height, height));
            }

            // Preserve Avalonia's center-owner/center-screen position where it already fits.
            // Clamp only the edges that would otherwise fall outside the chosen work area.
            var totalWidth = (int)Math.Ceiling((width + trimX) * scaling);
            var totalHeight = (int)Math.Ceiling((height + trimY) * scaling);
            var x = Math.Clamp(position.X, workingArea.X, workingArea.X + Math.Max(0, workingArea.Width - totalWidth));
            var latestY = workingArea.Y + Math.Max(0, usablePixelHeight - totalHeight);
            var requestedY = isMainWindow && OperatingSystem.IsMacOS()
                ? workingArea.Y + Math.Max(0, (usablePixelHeight - totalHeight) / 2)
                : position.Y;
            var y = Math.Clamp(requestedY, workingArea.Y, latestY);
            if (x != position.X || y != position.Y) Position = new PixelPoint(x, y);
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
