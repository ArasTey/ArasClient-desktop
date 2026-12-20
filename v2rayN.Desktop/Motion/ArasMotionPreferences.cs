using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace ArasClient.Desktop.Motion;

/// <summary>Presentation only. Native preferences are sampled on demand; there is no idle polling timer.</summary>
internal static class ArasMotionPreferences
{
    private const string Marker = "aras-reduced-motion";
    private static readonly bool EnvironmentReduced = Environment.GetEnvironmentVariable("ARAS_REDUCED_MOTION")
        is "1" or "true" or "on";
    private static bool? _userReduced;
    private static bool _platformReduced, _platformUnsupported;
    private static long _lastPlatformRead;
    public static event Action? Changed;
    public static bool UserReduced => _userReduced ??= ReadMarker();

    private static bool ReadMarker()
    {
        try { return File.Exists(Path.Combine(ServiceLib.Common.Utils.StartupPath(), "guiConfigs", Marker)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    // No schema changes or writes to ServiceLib's configuration. The marker is created only
    // on an explicit user action. A read-only volume still changes motion for this session.
    public static bool SetUserReduced(bool value)
    {
        _userReduced = value;
        var saved = true;
        try
        {
            var path = ServiceLib.Common.Utils.GetConfigPath(Marker);
            if (value) { using var marker = File.Open(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read); }
            else File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { saved = false; }
        Changed?.Invoke();
        return saved;
    }

    public static bool IsReduced(Control? owner = null)
    {
        if (EnvironmentReduced || UserReduced) return true;
        var now = Stopwatch.GetTimestamp();
        if (!_platformUnsupported && (_lastPlatformRead == 0 || Stopwatch.GetElapsedTime(_lastPlatformRead, now).TotalMilliseconds >= 250))
        {
            _lastPlatformRead = now;
            try
            {
                if (OperatingSystem.IsWindows())
                    _platformReduced = SystemParametersInfoW(0x1042 /* SPI_GETCLIENTAREAANIMATION */, 0, out var animate, 0) != 0 && animate == 0;
                else if (OperatingSystem.IsMacOS())
                    _platformReduced = MacPrefersReduction();
                else if (OperatingSystem.IsLinux())
                    _platformReduced = LinuxPrefersReduction();
                else _platformUnsupported = true;
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                _platformUnsupported = true;
            }
        }
        return _platformReduced;
    }

    public static bool CanAnimate(Control owner) => CanAnimate(owner, TopLevel.GetTopLevel(owner));

    internal static bool CanAnimate(Control owner, TopLevel? top) => owner.IsEffectivelyVisible &&
        top is { IsVisible: true } && top is not Window { WindowState: WindowState.Minimized } && !IsReduced(owner);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int SystemParametersInfoW(uint action, uint param, out int output, uint flags);

    private const string ObjC = "/usr/lib/libobjc.A.dylib";
    [DllImport(ObjC)] private static extern nint objc_getClass(string name);
    [DllImport(ObjC)] private static extern nint sel_registerName(string name);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern nint SendObject(nint obj, nint sel);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern byte SendBool(nint obj, nint sel);

    private static bool MacPrefersReduction()
    {
        var workspace = SendObject(objc_getClass("NSWorkspace"), sel_registerName("sharedWorkspace"));
        return workspace != 0 && SendBool(workspace, sel_registerName("accessibilityDisplayShouldReduceMotion")) != 0;
    }

    private const string Gio = "libgio-2.0.so.0";
    [DllImport(Gio)] private static extern nint g_settings_schema_source_get_default();
    [DllImport(Gio)] private static extern nint g_settings_schema_source_lookup(nint source, string id, int recursive);
    [DllImport(Gio)] private static extern int g_settings_schema_has_key(nint schema, string key);
    [DllImport(Gio)] private static extern void g_settings_schema_unref(nint schema);
    [DllImport(Gio)] private static extern nint g_settings_new_full(nint schema, nint backend, nint path);
    [DllImport(Gio)] private static extern int g_settings_get_boolean(nint settings, string key);
    [DllImport("libgobject-2.0.so.0")] private static extern void g_object_unref(nint instance);

    private static bool LinuxPrefersReduction()
    {
        var source = g_settings_schema_source_get_default();
        var schema = source == 0 ? 0 : g_settings_schema_source_lookup(source, "org.gnome.desktop.interface", 1);
        if (schema == 0) { _platformUnsupported = true; return false; }
        try
        {
            if (g_settings_schema_has_key(schema, "enable-animations") == 0)
            { _platformUnsupported = true; return false; }
            var settings = g_settings_new_full(schema, 0, 0);
            if (settings == 0) return false;
            try { return g_settings_get_boolean(settings, "enable-animations") == 0; }
            finally { g_object_unref(settings); }
        }
        finally { g_settings_schema_unref(schema); }
    }
}
