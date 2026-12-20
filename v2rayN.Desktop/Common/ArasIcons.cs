using Avalonia.Layout;

namespace ArasClient.Desktop.Common;

internal enum ArasGlyph
{
    Check, Close, Info, Success, Warning, Error, Copy, Tuning, Search, Settings, Server, Lan, Route, Chart, Wifi, Layers, Logs, Public, Security, Refresh, Import
}

/// <summary>Semantic, local vector icons; parse each requested shape at most once.</summary>
internal static partial class ArasIcons
{
    // These are deliberately not app fonts. PathIcon can reuse the same immutable drawing
    // geometry across controls, with each control still inheriting its live theme foreground.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(ArasGlyph, bool), Lazy<Geometry>> Parsed = new();

    public static Geometry Shape(ArasGlyph glyph, bool? material = null)
    {
        bool rounded = material ?? ArasThemeManager.IsMaterialActive;
        if (!rounded && LegacyResource(glyph) is { } key && Application.Current is { } app &&
            app.TryFindResource(key, app.ActualThemeVariant, out var existing) && existing is Geometry geometry)
            return geometry;
        return Parsed.GetOrAdd((glyph, rounded), static k => new Lazy<Geometry>(() => StreamGeometry.Parse(
            !k.Item2 && LegacyPath(k.Item1) is { } legacy ? legacy : RoundedPath(k.Item1)))).Value;
    }

    public static PathIcon Create(ArasGlyph glyph, double size = 16, bool? material = null) => new()
    {
        Data = Shape(glyph, material),
        Width = size,
        Height = size,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false,
        Focusable = false,
        // Checkmarks, locks and severity marks are not directional navigation arrows.
        FlowDirection = FlowDirection.LeftToRight,
    };

    public static (StackPanel Panel, TextBlock Text) CreateLabel(string label, ArasGlyph glyph, double size = 15, bool? material = null)
    {
        var text = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        panel.Children.Add(Create(glyph, size, material));
        panel.Children.Add(text);
        return (panel, text);
    }

    private static string? LegacyResource(ArasGlyph glyph) => glyph switch
    {
        ArasGlyph.Check => "aras_check",
        ArasGlyph.Close => "aras_close",
        ArasGlyph.Copy => "aras_copy",
        ArasGlyph.Tuning => "aras_sliders",
        ArasGlyph.Search => "aras_search",
        ArasGlyph.Settings => "aras_settings",
        ArasGlyph.Server => "aras_server",
        ArasGlyph.Lan => "aras_share",
        ArasGlyph.Route => "aras_route",
        ArasGlyph.Chart => "aras_activity",
        ArasGlyph.Wifi => "aras_wifi",
        ArasGlyph.Layers => "aras_configs",
        ArasGlyph.Logs => "aras_logs",
        ArasGlyph.Public => "aras_globe",
        ArasGlyph.Security => "aras_shield",
        ArasGlyph.Refresh => "building_refresh",
        ArasGlyph.Import => "building_add",
        _ => null,
    };

    private static string? LegacyPath(ArasGlyph glyph) => glyph switch
    {
        ArasGlyph.Info => "M11 10h2v8h-2z M11 6h2v2h-2z",
        ArasGlyph.Success => "M3 12l5.3 5.3L21 5.8 19.3 4 8.5 14.1 4.8 10.2z",
        ArasGlyph.Warning => "F0 M12 2 1 21h22z M11 8h2v7h-2z M11 17h2v2h-2z",
        ArasGlyph.Error => "F0 M9 2h6l7 7v6l-7 7H9l-7-7V9z M11 6h2v8h-2z M11 16h2v2h-2z",
        _ => null,
    };
}
