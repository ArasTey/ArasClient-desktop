using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace ArasClient.Desktop.Common;

// These stable keys belong to the Aras presentation, not PattN's unrelated ETheme choices.
internal enum ArasThemeKey
{
    CrystalGlass,
    OledBlack,
    MidnightViolet,
    ObsidianSlate,
    EmeraldNoir,
    CrimsonNoir,
    PureWhite,
    WarmCream,
    SoftVanilla,
}

public sealed record ArasThemeInfo(
    string Key,
    string DisplayName,
    string Tagline,
    bool IsLight,
    string WindowBgHex,
    string WindowBgGlowHex,
    string GlassTopHex,
    string GlassBotHex,
    string GlassRimHex,
    string GlassHiHex,
    string OrbBezelHex,
    string InputBgHex,
    string HoverBgHex,
    string AccentHex,
    string AccentHoverHex,
    string AccentFgHex,
    string AccentSoftHex,
    string RxHex,
    string TxHex,
    string ConnectedStartHex,
    string ConnectedEndHex,
    string TextPrimaryHex,
    string TextSecondaryHex)
{
    public string SelectorLabel => Key == ArasThemeManager.MaterialKey ? DisplayName : Key;
}

public static partial class ArasThemeManager
{
    public const string DefaultThemeKey = nameof(ArasThemeKey.CrystalGlass);

    // A desktop presentation option, not a core/backend enum or a new configuration format.
    public const string MaterialKey = "material-3-expressive";
    public static bool IsMaterialActive { get; private set; }

    public static event Action<string>? ThemeChanged;

    public static IReadOnlyList<ArasThemeInfo> Themes { get; } =
    [
        // 0. Crystal Glass (Default): original opaque iOS canvas; keep the default palette and surface hierarchy stable
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.CrystalGlass),
            DisplayName: "iOS Glass",
            Tagline: "Calm iOS dark surfaces, hairline separators and system blue accents",
            IsLight: false,
            WindowBgHex: "#0B0C0F",
            WindowBgGlowHex: "#111218",
            GlassTopHex: "#1B1C22",
            GlassBotHex: "#15161B",
            GlassRimHex: "#12FFFFFF",
            GlassHiHex: "#24FFFFFF",
            OrbBezelHex: "#3D0A84FF",
            InputBgHex: "#1F2026",
            HoverBgHex: "#16FFFFFF",
            AccentHex: "#0A84FF",
            AccentHoverHex: "#3B9BFF",
            AccentFgHex: "#FFFFFF",
            AccentSoftHex: "#260A84FF",
            RxHex: "#30D158",
            TxHex: "#0A84FF",
            ConnectedStartHex: "#30D158",
            ConnectedEndHex: "#248A3D",
            TextPrimaryHex: "#FFFFFF",
            TextSecondaryHex: "#A0A0A8"),

        // 1. OLED Black: Pitch-black OLED monochrome with crystalline silver-ice Liquid Glass
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.OledBlack),
            DisplayName: "OLED Black",
            Tagline: "True black glass with a silver-pewter accent",
            IsLight: false,
            WindowBgHex: "#000000",
            WindowBgGlowHex: "#0B0F17",
            GlassTopHex: "#D11B1D24",
            GlassBotHex: "#EB07080C",
            GlassRimHex: "#30FFFFFF",
            GlassHiHex: "#5CFFFFFF",
            OrbBezelHex: "#4094A3B8",
            InputBgHex: "#E60B0C11",
            HoverBgHex: "#24FFFFFF",
            AccentHex: "#C2CCDC",
            AccentHoverHex: "#D6DEEC",
            AccentFgHex: "#04070D",
            AccentSoftHex: "#28C2CCDC",
            RxHex: "#E2E8F0",
            TxHex: "#C2CCDC",
            ConnectedStartHex: "#C2CCDC",
            ConnectedEndHex: "#78889D",
            TextPrimaryHex: "#F8FAFC",
            TextSecondaryHex: "#94A3B8"),

        // 2. Midnight Violet: Deep royal amethyst obsidian with luminous violet Liquid Glass
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.MidnightViolet),
            DisplayName: "Midnight Violet",
            Tagline: "Ink-violet surfaces and a soft orchid accent",
            IsLight: false,
            WindowBgHex: "#04020A",
            WindowBgGlowHex: "#160A2B",
            GlassTopHex: "#E4251D34",
            GlassBotHex: "#EB0A0515",
            GlassRimHex: "#42C084FC",
            GlassHiHex: "#6BE9D5FF",
            OrbBezelHex: "#48C084FC",
            InputBgHex: "#E6110821",
            HoverBgHex: "#2AA855F7",
            AccentHex: "#BC8EEE",
            AccentHoverHex: "#C084FC",
            AccentFgHex: "#FFFFFF",
            AccentSoftHex: "#30BC8EEE",
            RxHex: "#D8B4FE",
            TxHex: "#818CF8",
            ConnectedStartHex: "#C084FC",
            ConnectedEndHex: "#6D28D9",
            TextPrimaryHex: "#FAF5FF",
            TextSecondaryHex: "#BDB1CC"),

        // 3. Obsidian Slate: Deep architectural graphite with glacier cyan & teal Liquid Glass
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.ObsidianSlate),
            DisplayName: "Obsidian Slate",
            Tagline: "Blue graphite surfaces and a glacial accent",
            IsLight: false,
            WindowBgHex: "#05080D",
            WindowBgGlowHex: "#0E1A2D",
            GlassTopHex: "#E41D2633",
            GlassBotHex: "#EB080C14",
            GlassRimHex: "#387DD3FC",
            GlassHiHex: "#5CE0F2FE",
            OrbBezelHex: "#4238BDF8",
            InputBgHex: "#E60B111E",
            HoverBgHex: "#2838BDF8",
            AccentHex: "#67B8D7",
            AccentHoverHex: "#7DD3FC",
            AccentFgHex: "#030914",
            AccentSoftHex: "#2E67B8D7",
            RxHex: "#7DD3FC",
            TxHex: "#2DD4BF",
            ConnectedStartHex: "#67B8D7",
            ConnectedEndHex: "#0369A1",
            TextPrimaryHex: "#F0F9FF",
            TextSecondaryHex: "#94A3B8"),

        // 4. Emerald Noir: Pitch black-malachite with radiant jade Liquid Glass
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.EmeraldNoir),
            DisplayName: "Emerald Noir",
            Tagline: "Blackened fern surfaces with a clean jade accent",
            IsLight: false,
            WindowBgHex: "#020604",
            WindowBgGlowHex: "#071F16",
            GlassTopHex: "#E41B2B24",
            GlassBotHex: "#EB040D09",
            GlassRimHex: "#3D34D399",
            GlassHiHex: "#60D1FAE5",
            OrbBezelHex: "#4434D399",
            InputBgHex: "#E607140E",
            HoverBgHex: "#2610B981",
            AccentHex: "#5BCAAD",
            AccentHoverHex: "#34D399",
            AccentFgHex: "#022C22",
            AccentSoftHex: "#2E5BCAAD",
            RxHex: "#6EE7B7",
            TxHex: "#22D3EE",
            ConnectedStartHex: "#34D399",
            ConnectedEndHex: "#047857",
            TextPrimaryHex: "#ECFDF5",
            TextSecondaryHex: "#AEBCB2"),

        // 5. Crimson Noir: Volcanic obsidian with glowing rose-crimson Liquid Glass
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.CrimsonNoir),
            DisplayName: "Crimson Noir",
            Tagline: "Red-ink surfaces with a restrained rose accent",
            IsLight: false,
            WindowBgHex: "#070204",
            WindowBgGlowHex: "#200912",
            GlassTopHex: "#E42D2028",
            GlassBotHex: "#EB100409",
            GlassRimHex: "#42FB7185",
            GlassHiHex: "#62FECDD3",
            OrbBezelHex: "#48FB7185",
            InputBgHex: "#E616070D",
            HoverBgHex: "#2AF43F5E",
            AccentHex: "#EE8DA9",
            AccentHoverHex: "#FB7185",
            AccentFgHex: "#FFFFFF",
            AccentSoftHex: "#30EE8DA9",
            RxHex: "#CFB3BD",
            TxHex: "#F472B6",
            ConnectedStartHex: "#FB7185",
            ConnectedEndHex: "#BE123C",
            TextPrimaryHex: "#FFF1F2",
            TextSecondaryHex: "#CFB3BD"),

        // 6. Pearl White: Frosted porcelain-pearl Liquid Glass with sapphire-slate clarity (zero harsh glare)
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.PureWhite),
            DisplayName: "Pearl White",
            Tagline: "Frosted porcelain-pearl glass with calm sapphire-slate clarity",
            IsLight: true,
            WindowBgHex: "#F1F4F8",
            WindowBgGlowHex: "#E6EBF3",
            GlassTopHex: "#E8FFFFFF",
            GlassBotHex: "#DCF3F6FA",
            GlassRimHex: "#2C0F172A",
            GlassHiHex: "#EBFFFFFF",
            OrbBezelHex: "#38475569",
            InputBgHex: "#EBF8FAFC",
            HoverBgHex: "#140F172A",
            AccentHex: "#285EAB",
            AccentHoverHex: "#1D4ED8",
            AccentFgHex: "#FFFFFF",
            AccentSoftHex: "#1F285EAB",
            RxHex: "#0F766E",
            TxHex: "#285EAB",
            ConnectedStartHex: "#3B82F6",
            ConnectedEndHex: "#1D4ED8",
            TextPrimaryHex: "#0F172A",
            TextSecondaryHex: "#475569"),

        // 7. Warm Cream: Travertine-linen Liquid Glass with burnished bronze-espresso accents
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.WarmCream),
            DisplayName: "Warm Cream",
            Tagline: "Warm travertine-cream glass with burnished bronze-espresso depth",
            IsLight: true,
            WindowBgHex: "#F5EEE4",
            WindowBgGlowHex: "#EAE0D2",
            GlassTopHex: "#EBFFFDF9",
            GlassBotHex: "#DEF2E9DC",
            GlassRimHex: "#304A3828",
            GlassHiHex: "#ECFFFBF4",
            OrbBezelHex: "#3D785B40",
            InputBgHex: "#EFFAF6F0",
            HoverBgHex: "#164A3828",
            AccentHex: "#915431",
            AccentHoverHex: "#7C4724",
            AccentFgHex: "#FFFDF9",
            AccentSoftHex: "#22915431",
            RxHex: "#6B4F3B",
            TxHex: "#915431",
            ConnectedStartHex: "#B87344",
            ConnectedEndHex: "#854D27",
            TextPrimaryHex: "#261C15",
            TextSecondaryHex: "#6E5D4F"),

        // 8. Soft Vanilla: Silky French-vanilla cashmere Liquid Glass with champagne-amber accents
        new ArasThemeInfo(
            Key: nameof(ArasThemeKey.SoftVanilla),
            DisplayName: "Soft Vanilla",
            Tagline: "Buttercream surfaces and a fig-ink accent",
            IsLight: true,
            WindowBgHex: "#FAF4DE",
            WindowBgGlowHex: "#EFE6C9",
            GlassTopHex: "#EBFFFEFA",
            GlassBotHex: "#DEF6EFD9",
            GlassRimHex: "#2E524531",
            GlassHiHex: "#ECFFFDF7",
            OrbBezelHex: "#3D8C6D46",
            InputBgHex: "#F0FBF8F1",
            HoverBgHex: "#16524531",
            AccentHex: "#755376",
            AccentHoverHex: "#614561",
            AccentFgHex: "#FFFEFA",
            AccentSoftHex: "#22755376",
            RxHex: "#5C5042",
            TxHex: "#755376",
            ConnectedStartHex: "#976B90",
            ConnectedEndHex: "#6E4C6F",
            TextPrimaryHex: "#241E17",
            TextSecondaryHex: "#665E50"),

        new ArasThemeInfo(
            Key: MaterialKey, DisplayName: "Material 3 Expressive",
            Tagline: "Tonal surfaces, expressive shapes and responsive motion",
            IsLight: false,
            WindowBgHex: "#180B19", WindowBgGlowHex: "#180B19",
            GlassTopHex: "#2B1B2B", GlassBotHex: "#2B1B2B",
            GlassRimHex: "#5F4C60", GlassHiHex: "#402C41",
            OrbBezelHex: "#241224", InputBgHex: "#342136",
            HoverBgHex: "#402C41", AccentHex: "#DDB6FF",
            AccentHoverHex: "#E5C9FF", AccentFgHex: "#30163D",
            AccentSoftHex: "#4C3354", RxHex: "#A8FAC2", TxHex: "#E2B9FB",
            ConnectedStartHex: "#A8FAC2", ConnectedEndHex: "#A8FAC2",
            TextPrimaryHex: "#FFF5FA", TextSecondaryHex: "#DDCFDF")
    ];

    public static string NormalizeThemeKey(string? themeName)
    {
        if (!string.IsNullOrWhiteSpace(themeName))
        {
            var value = themeName.Trim();
            var match = Themes.FirstOrDefault(t => string.Equals(t.Key, value, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match.Key;
            }

            // Earlier display labels or appearance choices read from a PattN preference
            // file. Canonical saved Aras keys above remain one-to-one and take precedence.
            var displayMatch = Themes.FirstOrDefault(t => string.Equals(t.DisplayName, value, StringComparison.OrdinalIgnoreCase));
            if (displayMatch is not null)
                return displayMatch.Key;
            return value.ToLowerInvariant() switch
            {
                "light" => nameof(ArasThemeKey.PureWhite),
                "aquatic" => nameof(ArasThemeKey.EmeraldNoir),
                "desert" => nameof(ArasThemeKey.WarmCream),
                "dusk" => nameof(ArasThemeKey.MidnightViolet),
                "nightsky" => nameof(ArasThemeKey.ObsidianSlate),
                _ => DefaultThemeKey,
            };
        }
        return DefaultThemeKey;
    }

    public static ArasThemeInfo GetTheme(string? themeName)
    {
        var key = NormalizeThemeKey(themeName);
        var t = Themes.First(t => t.Key == key);
        if (key != MaterialKey) return t;
        var r = MaterialPalette.ColorRoles();
        return t with { IsLight = MaterialPalette.Light, WindowBgHex = r["Background"], WindowBgGlowHex = r["Surface"],
            GlassTopHex = r["SurfaceContainer"], GlassBotHex = r["SurfaceContainer"], GlassRimHex = r["OutlineVariant"],
            GlassHiHex=r["SurfaceContainerHighest"], OrbBezelHex=r["Transparent"], InputBgHex=r["SurfaceContainerHigh"],
            HoverBgHex=r["HoverLayer"], AccentHex=r["Primary"], AccentHoverHex=r["PrimaryHover"], AccentFgHex=r["OnPrimary"],
            AccentSoftHex=r["PrimaryContainer"], RxHex=r["Download"], TxHex=r["Upload"], ConnectedStartHex=r["Connected"],
            ConnectedEndHex=r["Connected"], TextPrimaryHex=r["OnSurface"], TextSecondaryHex=r["OnSurfaceVariant"] };
    }

    private static Color BlendColor(Color fg, Color bg, double t)
    {
        var r = (byte)Math.Clamp(Math.Round(bg.R + (fg.R - bg.R) * t), 0, 255);
        var g = (byte)Math.Clamp(Math.Round(bg.G + (fg.G - bg.G) * t), 0, 255);
        var b = (byte)Math.Clamp(Math.Round(bg.B + (fg.B - bg.B) * t), 0, 255);
        var a = (byte)Math.Clamp(Math.Round(bg.A + (fg.A - bg.A) * t), 0, 255);
        return Color.FromArgb(a, r, g, b);
    }

    public static void ApplyTheme(string? themeName, bool notify = true)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var material = NormalizeThemeKey(themeName) == MaterialKey;
        if (material) MaterialPalette.ObserveSystem();
        else if (IsMaterialActive) MaterialPalette.DiscardPreview();
        var theme = GetTheme(themeName);
        var layers = app.Resources.MergedDictionaries;
        var previousIndex = installedPalette is null ? -1 : layers.IndexOf(installedPalette);
        var subkey = material ? MaterialPalette.CacheKey : null;
        // User-entered seeds cannot grow this cache: keep just the latest Material dictionary.
        if (material && installedMaterialKey != subkey) { Palettes.Remove(MaterialKey); installedMaterialKey = subkey; }
        if (!Palettes.TryGetValue(theme.Key, out var next))
        {
            next = BuildPalette(theme);
            Palettes.Add(theme.Key, next);
        }

        // Expose the destination to controls before Avalonia re-evaluates their resources.
        // Notify their listeners only after both the new palette and native styles are live.
        IsMaterialActive = theme.Key == MaterialKey;

        if (previousIndex < 0)
            layers.Add(next);
        else if (!ReferenceEquals(next, installedPalette))
            layers[previousIndex] = next;
        installedPalette = next;
        SetScope(app, "ArasScopeMaterial", IsMaterialActive);
        RefreshInteractionMotion();
        app.RequestedThemeVariant = theme.IsLight ? ThemeVariant.Light : ThemeVariant.Dark;
        if (notify)
            ThemeChanged?.Invoke(theme.Key);
    }

    // Selecting a card immediately acknowledges focus/selection in that view. Replacing
    // a whole design system inside PointerReleased, however, forces a heavy re-layout
    // before already-queued clicks can be hit-tested. Keep one UI-thread timer/one
    // pending destination, not one timer, write or global rebuild per click. Original
    // legacy-to-legacy selection retains its immediate behavior when no batch is pending.
    private static readonly System.Threading.SemaphoreSlim ThemeSaveGate = new(1, 1);
    private static long _selectionRevision;
    private static string? _pendingKey;
    private static Avalonia.Threading.DispatcherTimer? _selectionTimer;
    private static System.Threading.Tasks.TaskCompletionSource? _pendingCompletion;

    internal static string SelectedOrPendingKey =>
        _pendingKey ?? NormalizeThemeKey(ServiceLib.Handler.Data.ConfigTextHandler.Config.UiItem.CurrentTheme);

    internal static System.Threading.Tasks.Task SelectAndSaveAsync(string? requestedKey)
    {
        var key = NormalizeThemeKey(requestedKey);
        if (_pendingKey == key && _pendingCompletion is { } existing)
            return existing.Task;
        var revision = ++_selectionRevision;
        if (!IsMaterialActive && key != MaterialKey && _pendingCompletion is null)
            return ApplySelectionAsync(key, revision);

        _pendingKey = key;
        _pendingCompletion ??= new(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        if (_selectionTimer is null)
        {
            _selectionTimer = new Avalonia.Threading.DispatcherTimer(Avalonia.Threading.DispatcherPriority.Background)
                { Interval = TimeSpan.FromMilliseconds(150) };
            _selectionTimer.Tick += (_, _) => { _ = PublishPendingAsync(); };
        }
        _selectionTimer.Stop();
        _selectionTimer.Start();
        return _pendingCompletion.Task;
    }

    private static async System.Threading.Tasks.Task PublishPendingAsync()
    {
        _selectionTimer?.Stop();
        if (_pendingKey is not { } key || _pendingCompletion is not { } completion)
            return;
        _pendingKey = null;
        _pendingCompletion = null;
        try
        {
            await ApplySelectionAsync(key, _selectionRevision);
            completion.TrySetResult();
        }
        catch (Exception ex) { completion.TrySetException(ex); }
    }

    private static async System.Threading.Tasks.Task ApplySelectionAsync(string key, long revision)
    {
        var ui = ServiceLib.Handler.Data.ConfigTextHandler.Config.UiItem;
        if (ui.CurrentTheme != key)
        {
            ui.CurrentTheme = key;
            ApplyTheme(key);
        }
        await ThemeSaveGate.WaitAsync();
        try
        {
            if (revision == _selectionRevision)
                await ServiceLib.Handler.Data.ConfigTextHandler.SaveConfig();
        }
        finally { ThemeSaveGate.Release(); }
    }

    // The explicit desktop/tray Exit paths commit the most recent pending destination
    // immediately, even if the 150 ms quiet window has not yet elapsed.
    internal static async System.Threading.Tasks.Task FlushSelectionAsync()
    {
        await PublishPendingAsync();
        await ThemeSaveGate.WaitAsync();
        ThemeSaveGate.Release();
    }

    // Application resource updates re-evaluate only the class-qualified setters above.
    // Structural add/remove of app styles would reapply unrelated control templates, and
    // can attempt to parent an open settings tab's view twice.
    private static void SetScope(Application app, string name, bool value)
    {
        if (!app.Resources.TryGetValue(name, out var current) || current is not bool actual || actual != value)
            app.Resources[name] = value;
    }

    private static bool watchingMotion;
    internal static void RefreshInteractionMotion()
    {
        if (Application.Current is not { } app) return;
        if (!watchingMotion)
        {
            watchingMotion = true;
            Motion.ArasMotionPreferences.Changed += RefreshInteractionMotion;
        }
        SetScope(app, "ArasScopeReduced", Motion.ArasMotionPreferences.IsReduced());
    }

    // UI-thread-owned; one bounded cache entry per known palette. A complete dictionary replaces the
    // previous one, leaving language, fonts and other application resources in place.
    private static readonly Dictionary<string, ResourceDictionary> Palettes = new();
    private static ResourceDictionary? installedPalette;
    private static string? installedMaterialKey;

    internal static ResourceDictionary BuildPalette(ArasThemeInfo theme)
    {
        var res = new ResourceDictionary();
        var bgBase = Color.Parse(theme.WindowBgHex);
        var bgGlow = Color.Parse(theme.WindowBgGlowHex);
        var glassTop = Color.Parse(theme.GlassTopHex);
        var glassBot = Color.Parse(theme.GlassBotHex);
        var glassMid = BlendColor(glassTop, glassBot, 0.55);
        var glassRim = Color.Parse(theme.GlassRimHex);
        var glassHi = Color.Parse(theme.GlassHiHex);
        var orbBezel = Color.Parse(theme.OrbBezelHex);
        var inputBg = Color.Parse(theme.InputBgHex);
        var hoverBg = Color.Parse(theme.HoverBgHex);
        var accent = Color.Parse(theme.AccentHex);
        var accentHover = Color.Parse(theme.AccentHoverHex);
        var accentFg = Color.Parse(theme.AccentFgHex);
        var accentSoft = Color.Parse(theme.AccentSoftHex);
        var rxColor = Color.Parse(theme.RxHex);
        var txColor = Color.Parse(theme.TxHex);
        var connStart = Color.Parse(theme.ConnectedStartHex);
        var connEnd = Color.Parse(theme.ConnectedEndHex);
        var textPrimary = Color.Parse(theme.TextPrimaryHex);
        var textSecondary = Color.Parse(theme.TextSecondaryHex);

        var isIos = theme.Key == nameof(ArasThemeKey.CrystalGlass);
        // The default theme is now the opaque, calm iOS dark surface (no legacy acrylic transparency).
        var isCrystal = false;

        // Solid window canvas for the redesigned iOS theme; solid for all other themes too
        res["ArasWindowBgBrush"] = isCrystal ? Brushes.Transparent : new SolidColorBrush(bgBase);
        res["ArasIsCrystalTheme"] = isCrystal;

        // True multi-layer Liquid Glass frosted surface with luminous top specular refraction
        var glassSpecTop = isCrystal
            ? Color.FromArgb(46, 16, 30, 56)
            : theme.IsLight
                ? Color.FromArgb(245, glassTop.R, glassTop.G, glassTop.B)
                : Color.FromArgb(204, BlendColor(Colors.White, glassTop, 0.14).R, BlendColor(Colors.White, glassTop, 0.14).G, BlendColor(Colors.White, glassTop, 0.14).B);
        var glassFrostMid = isCrystal
            ? Color.FromArgb(34, 10, 20, 40)
            : theme.IsLight
                ? Color.FromArgb(224, glassMid.R, glassMid.G, glassMid.B)
                : Color.FromArgb(182, glassMid.R, glassMid.G, glassMid.B);
        var glassDeepBot = isCrystal
            ? Color.FromArgb(48, 6, 13, 28)
            : theme.IsLight
                ? Color.FromArgb(236, glassBot.R, glassBot.G, glassBot.B)
                : Color.FromArgb(222, glassBot.R, glassBot.G, glassBot.B);

        res["ArasGlassCardBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.05, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.95, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(glassSpecTop, 0.0),
                new GradientStop(glassFrostMid, 0.36),
                new GradientStop(glassDeepBot, 1.0)
            }
        };

        var popupOpaque = isCrystal
            ? Color.FromArgb(236, 7, 14, 28)
            : Color.FromArgb(theme.IsLight ? (byte)250 : (byte)246, glassBot.R, glassBot.G, glassBot.B);
        var elevatedOpaque = isCrystal
            ? Color.FromArgb(228, 14, 26, 48)
            : Color.FromArgb(theme.IsLight ? (byte)248 : (byte)242, glassTop.R, glassTop.G, glassTop.B);

        res["ArasGlassPopupBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(elevatedOpaque, 0.0),
                new GradientStop(popupOpaque, 1.0)
            }
        };

        res["ArasGlassElevatedBrush"] = new SolidColorBrush(glassTop);

        // 4-stop directional Liquid Glass specular rim (bright top-left catch + subtle bottom bounce)
        var rimSoft = Color.FromArgb((byte)Math.Max(18, glassRim.A * 2 / 3), glassRim.R, glassRim.G, glassRim.B);
        var rimBounce = Color.FromArgb((byte)Math.Min(255, glassRim.A + 28), glassHi.R, glassHi.G, glassHi.B);
        res["ArasGlassBorderBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.12, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.88, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(glassHi, 0.0),
                new GradientStop(glassRim, 0.28),
                new GradientStop(rimSoft, 0.72),
                new GradientStop(rimBounce, 1.0)
            }
        };

        res["ArasGlassHighlightBrush"] = new SolidColorBrush(glassHi);
        res["ArasInputBgBrush"] = new SolidColorBrush(inputBg);
        res["ArasHoverBgBrush"] = new SolidColorBrush(hoverBg);

        var accentBrush = new SolidColorBrush(accent);
        var accentHoverBrush = new SolidColorBrush(accentHover);
        var accentPressedBrush = new SolidColorBrush(connEnd);
        var accentFgBrush = new SolidColorBrush(accentFg);
        var accentSoftBrush = new SolidColorBrush(accentSoft);
        var textPriBrush = new SolidColorBrush(textPrimary);
        var textSecBrush = new SolidColorBrush(textSecondary);

        res["ArasAccentBrush"] = accentBrush;
        res["ArasAccentHoverBrush"] = accentHoverBrush;
        res["ArasAccentFgBrush"] = accentFgBrush;
        res["ArasAccentSoftBrush"] = accentSoftBrush;
        res["ArasRxBrush"] = new SolidColorBrush(rxColor);
        res["ArasTxBrush"] = new SolidColorBrush(txColor);
        // Real LiquidGlassAvaloniaUI Skia Shader Tokens (Dynamic across all 9 Crystal, Dark & Light Themes)
        var lgTint = isCrystal
            ? Colors.Transparent
            : theme.IsLight
                ? Color.FromArgb(16, accent.R, accent.G, accent.B)
                : Colors.Transparent;
        var lgSurface = isCrystal
            ? Color.FromArgb(42, 12, 24, 48)
            : theme.IsLight
                ? Color.FromArgb(128, glassTop.R, glassTop.G, glassTop.B)
                : Color.FromArgb(136, glassTop.R, glassTop.G, glassTop.B);
        var lgBarSurface = isCrystal
            ? Color.FromArgb(56, 10, 20, 42)
            : theme.IsLight
                ? Color.FromArgb(148, glassTop.R, glassTop.G, glassTop.B)
                : Color.FromArgb(158, glassTop.R, glassTop.G, glassTop.B);
        var lgAccentTint = isCrystal
            ? Color.FromArgb(108, accent.R, accent.G, accent.B)
            : theme.IsLight
                ? Color.FromArgb(175, accent.R, accent.G, accent.B)
                : Color.FromArgb(165, accent.R, accent.G, accent.B);
        var lgShadow = isCrystal
            ? Color.FromArgb(32, 0, 10, 28)
            : theme.IsLight
                ? Color.FromArgb(18, 15, 23, 42)
                : Color.FromArgb(64, 0, 0, 0);

        res["ArasLgTintColor"] = lgTint;
        res["ArasLgSurfaceColor"] = lgSurface;
        res["ArasLgBarSurfaceColor"] = lgBarSurface;
        res["ArasLgAccentTintColor"] = lgAccentTint;
        res["ArasLgShadowColor"] = lgShadow;
        res["ArasLgHighlightOpacity"] = isCrystal ? 0.78 : theme.IsLight ? 0.72 : 0.56;
        res["ArasTimerFgBrush"] = new SolidColorBrush(Color.Parse(theme.IsLight ? "#047857" : "#6EE7B7"));

        // Theme-aware BoxShadows (eliminates fake dark/clipped shadow artifacts on Light & Dark themes)
        if (theme.IsLight)
        {
            res["ArasSubCardShadow"] = BoxShadows.Parse("0 1 4 0 #0B0F172A, inset 0 1 0 0 #E6FFFFFF");
            res["ArasGlassBarShadow"] = BoxShadows.Parse("0 2 10 0 #100F172A, inset 0 1 0 0 #E6FFFFFF");
            res["ArasSidebarShadow"] = BoxShadows.Parse("0 4 14 0 #120F172A, inset 0 1 0 0 #E6FFFFFF");
            res["ArasActivityPanelShadow"] = BoxShadows.Parse("0 2 10 0 #100F172A, inset 0 1 0 0 #E6FFFFFF");
            res["ArasEmptyStateShadow"] = BoxShadows.Parse("0 4 16 0 #120F172A, inset 0 1 0 0 #E6FFFFFF");
            res["ArasBottomNavShadow"] = BoxShadows.Parse("0 3 12 0 #120F172A, inset 0 1 0 0 #E6FFFFFF");
            res["ArasServerBubbleShadow"] = BoxShadows.Parse("0 1 5 0 #0D0F172A, inset 0 1 0 0 #E6FFFFFF");
            res["ArasServerBubbleHoverShadow"] = BoxShadows.Parse("0 3 10 0 #160F172A, inset 0 1 0 0 #F2FFFFFF");
            res["ArasServerBubbleSelectedShadow"] = BoxShadows.Parse("0 2 10 0 #200284C7, inset 0 1 0 0 #F2FFFFFF");
            res["ArasV2BoxRowShadow"] = BoxShadows.Parse("0 1 4 0 #0B0F172A, inset 0 1 0 0 #E0FFFFFF");
            res["ArasV2BoxRowHoverShadow"] = BoxShadows.Parse("0 2 8 0 #140F172A, inset 0 1 0 0 #F0FFFFFF");
            res["ArasV2BoxRowSelectedShadow"] = BoxShadows.Parse("0 2 8 0 #1E0284C7, inset 0 1 0 0 #F0FFFFFF");
        }
        else
        {
            res["ArasSubCardShadow"] = BoxShadows.Parse("0 2 8 0 #28000000, inset 0 1 0 0 #2AFFFFFF, inset 0 -1 0 0 #10FFFFFF");
            res["ArasGlassBarShadow"] = BoxShadows.Parse("0 4 14 0 #3C000000, inset 0 1 0 0 #3CFFFFFF, inset 0 -1 0 0 #14FFFFFF");
            res["ArasSidebarShadow"] = BoxShadows.Parse("0 6 18 0 #48000000, inset 0 1 0 0 #40FFFFFF, inset 0 -1 0 0 #16FFFFFF");
            res["ArasActivityPanelShadow"] = BoxShadows.Parse("0 4 14 0 #3C000000, inset 0 1 0 0 #34FFFFFF, inset 0 -1 0 0 #12FFFFFF");
            res["ArasEmptyStateShadow"] = BoxShadows.Parse("0 6 18 0 #48000000, inset 0 1 0 0 #2CFFFFFF");
            res["ArasBottomNavShadow"] = BoxShadows.Parse("0 4 16 0 #44000000, inset 0 1 0 0 #3EFFFFFF, inset 0 -1 0 0 #14FFFFFF");
            res["ArasServerBubbleShadow"] = BoxShadows.Parse("0 3 10 0 #36000000, inset 0 1 0 0 #36FFFFFF, inset 0 -1 0 0 #12FFFFFF");
            res["ArasServerBubbleHoverShadow"] = BoxShadows.Parse("0 6 16 0 #4C000000, inset 0 1 0 0 #52FFFFFF, inset 0 -1 0 0 #1AFFFFFF");
            res["ArasServerBubbleSelectedShadow"] = BoxShadows.Parse("0 5 14 0 #46000000, inset 0 1 0 0 #4EFFFFFF, inset 0 -1 0 0 #1EFFFFFF");
            res["ArasV2BoxRowShadow"] = BoxShadows.Parse("0 2 8 0 #2E000000, inset 0 1 0 0 #30FFFFFF, inset 0 -1 0 0 #10FFFFFF");
            res["ArasV2BoxRowHoverShadow"] = BoxShadows.Parse("0 4 12 0 #3C000000, inset 0 1 0 0 #4CFFFFFF");
            res["ArasV2BoxRowSelectedShadow"] = BoxShadows.Parse("0 4 12 0 #42000000, inset 0 1 0 0 #4AFFFFFF");
        }

        // iOS 26 Ambient Aurora Orbs behind the glass (gives LiquidGlassSurface real color/light to refract!)
        var orb1Core = theme.IsLight
            ? Color.FromArgb(72, accent.R, accent.G, accent.B)
            : Color.FromArgb(92, accent.R, accent.G, accent.B);
        var orb2Core = theme.IsLight
            ? Color.FromArgb(58, txColor.R, txColor.G, txColor.B)
            : Color.FromArgb(76, txColor.R, txColor.G, txColor.B);
        var orb3Core = theme.IsLight
            ? Color.FromArgb(46, connStart.R, connStart.G, connStart.B)
            : Color.FromArgb(62, connEnd.R, connEnd.G, connEnd.B);

        res["ArasAmbientOrb1Brush"] = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.5, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(orb1Core, 0.0),
                new GradientStop(Color.FromArgb(0, orb1Core.R, orb1Core.G, orb1Core.B), 1.0)
            }
        };
        res["ArasAmbientOrb2Brush"] = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.5, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(orb2Core, 0.0),
                new GradientStop(Color.FromArgb(0, orb2Core.R, orb2Core.G, orb2Core.B), 1.0)
            }
        };
        res["ArasAmbientOrb3Brush"] = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.5, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(orb3Core, 0.0),
                new GradientStop(Color.FromArgb(0, orb3Core.R, orb3Core.G, orb3Core.B), 1.0)
            }
        };

        res["ArasTextPrimaryBrush"] = textPriBrush;
        res["ArasTextSecondaryBrush"] = textSecBrush;

        // Multi-stop Liquid Glass Orb bezel, body, specular reflection & shadows
        res["ArasOrbBezelBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.15, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.85, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(glassHi, 0.0),
                new GradientStop(orbBezel, 0.45),
                new GradientStop(glassRim, 1.0)
            }
        };

        res["ArasOrbDisconnectedBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.15, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.85, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(glassTop, 0.0),
                new GradientStop(glassMid, 0.55),
                new GradientStop(glassBot, 1.0)
            }
        };

        res["ArasOrbConnectedBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.15, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.85, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(connStart, 0.0),
                new GradientStop(accent, 0.5),
                new GradientStop(connEnd, 1.0)
            }
        };

        res["ArasOrbSpecularBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.25, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.5, 0.65, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.FromArgb(theme.IsLight ? (byte)155 : (byte)85, 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb(theme.IsLight ? (byte)36 : (byte)18, 255, 255, 255), 0.55),
                new GradientStop(Color.FromArgb(0, 255, 255, 255), 1.0)
            }
        };

        res["ArasOrbConnectedShadow"] = new BoxShadows(
            new BoxShadow
            {
                Blur = theme.IsLight ? 20 : 24,
                Spread = theme.IsLight ? 1 : 2,
                OffsetX = 0,
                OffsetY = theme.IsLight ? 4 : 0,
                Color = Color.FromArgb(theme.IsLight ? (byte)96 : (byte)156, accent.R, accent.G, accent.B)
            });

        res["ArasOrbDisconnectedShadow"] = new BoxShadows(
            new BoxShadow
            {
                Blur = theme.IsLight ? 16 : 14,
                Spread = 0,
                OffsetX = 0,
                OffsetY = theme.IsLight ? 4 : 2,
                Color = theme.IsLight
                    ? Color.FromArgb(34, textPrimary.R, textPrimary.G, textPrimary.B)
                    : Color.FromArgb(170, 0, 0, 0)
            });

        // Comprehensive Semi.Avalonia Color + Brush overrides so EVERY window, dialog, menu, grid, and input matches
        res["SemiColorBackground0"] = bgBase;
        res["SemiColorBackground1"] = bgGlow;
        res["SemiColorBackground2"] = popupOpaque;
        res["SemiColorBackground3"] = elevatedOpaque;
        res["SemiColorBackground4"] = bgGlow;
        res["SemiColorFill0"] = glassTop;
        res["SemiColorFill1"] = hoverBg;
        res["SemiColorFill2"] = accentSoft;
        res["SemiColorBorder"] = glassRim;
        res["SemiColorPrimary"] = accent;
        res["SemiColorPrimaryPointerover"] = accentHover;
        res["SemiColorPrimaryActive"] = connEnd;
        res["SemiColorFocusBorder"] = accent;
        res["SemiColorText0"] = textPrimary;
        res["SemiColorText1"] = textPrimary;
        res["SemiColorText2"] = textSecondary;
        res["SemiColorText3"] = textSecondary;

        // Eliminate ALL hardcoded Semi.Avalonia green Success colors -> map to active theme accent palette
        res["SemiColorSuccess"] = accent;
        res["SemiColorSuccessPointerover"] = accentHover;
        res["SemiColorSuccessActive"] = connEnd;
        res["SemiColorSuccessDisabled"] = Color.FromArgb(110, accent.R, accent.G, accent.B);
        res["SemiColorSuccessLight"] = accentSoft;
        res["SemiColorSuccessLightPointerover"] = accentSoft;
        res["SemiColorSuccessLightActive"] = accentSoft;
        res["SemiColorSuccessBrush"] = accentBrush;
        res["SemiColorSuccessPointeroverBrush"] = accentHoverBrush;
        res["SemiColorSuccessActiveBrush"] = accentPressedBrush;

        // Direct Brush overrides for Semi.Avalonia & Avalonia controls across all windows
        var bgBaseBrush = new SolidColorBrush(bgBase);
        var bgPopupBrush = new SolidColorBrush(popupOpaque);
        var bgElevatedBrush = new SolidColorBrush(elevatedOpaque);
        var rimBrush = new SolidColorBrush(glassRim);
        var hoverBrush = new SolidColorBrush(hoverBg);

        res["SemiColorBackground0Brush"] = bgBaseBrush;
        res["SemiColorBackground1Brush"] = bgPopupBrush;
        res["SemiColorBackground2Brush"] = bgPopupBrush;
        res["SemiColorBackground3Brush"] = bgElevatedBrush;
        res["SemiColorFill0Brush"] = bgElevatedBrush;
        res["SemiColorFill1Brush"] = hoverBrush;
        res["SemiColorBorderBrush"] = rimBrush;
        res["SemiColorPrimaryBrush"] = accentBrush;
        res["SemiColorText0Brush"] = textPriBrush;
        res["SemiColorText1Brush"] = textPriBrush;
        res["SemiColorText2Brush"] = textSecBrush;

        res["DataGridBackground"] = Brushes.Transparent;
        res["DataGridColumnHeaderBackground"] = bgPopupBrush;
        res["DataGridColumnHeaderHoveredBackground"] = hoverBrush;
        res["DataGridRowSelectedBackground"] = accentSoftBrush;
        res["DataGridRowHoveredBackground"] = hoverBrush;
        res["DataGridGridLinesBrush"] = rimBrush;
        res["MenuFlyoutBackground"] = bgPopupBrush;
        res["FlyoutBackground"] = bgPopupBrush;
        res["ComboBoxPopupBackground"] = bgPopupBrush;

        var inputBgBrush = new SolidColorBrush(inputBg);
        res["TextBoxDefaultBackground"] = inputBgBrush;
        res["TextBoxPointeroverBackground"] = bgElevatedBrush;
        res["TextBoxFocusBackground"] = bgElevatedBrush;
        res["ComboBoxSelectorBackground"] = inputBgBrush;
        res["ComboBoxSelectorPointeroverBackground"] = bgElevatedBrush;
        res["ButtonDefaultBackground"] = bgElevatedBrush;
        res["ButtonDefaultPointeroverBackground"] = hoverBrush;
        res["ButtonDefaultPressedBackground"] = accentSoftBrush;
        res["ButtonDefaultForeground"] = textPriBrush;
        res["ListBoxItemSelectedBackground"] = accentSoftBrush;
        res["ListBoxItemPointeroverBackground"] = hoverBrush;

        // Complete ToggleSwitch / SimpleToggleSwitch overrides (zero hardcoded green anywhere)
        var switchOffBg = theme.IsLight
            ? new SolidColorBrush(Color.FromArgb(44, textPrimary.R, textPrimary.G, textPrimary.B))
            : new SolidColorBrush(Color.FromArgb(50, 255, 255, 255));
        var switchOffHoverBg = theme.IsLight
            ? new SolidColorBrush(Color.FromArgb(64, textPrimary.R, textPrimary.G, textPrimary.B))
            : new SolidColorBrush(Color.FromArgb(74, 255, 255, 255));
        var switchKnobUnchecked = new SolidColorBrush(Colors.White);

        res["ToggleSwitchCheckedBackground"] = accentBrush;
        res["ToggleSwitchCheckedPointeroverBackground"] = accentHoverBrush;
        res["ToggleSwitchCheckedPressedBackground"] = accentPressedBrush;
        res["ToggleSwitchUncheckedBackground"] = switchOffBg;
        res["ToggleSwitchUncheckedPointeroverBackground"] = switchOffHoverBg;
        res["ToggleSwitchUncheckedPressedBackground"] = accentSoftBrush;
        res["ToggleSwitchKnobFill"] = switchKnobUnchecked;
        res["ToggleSwitchCheckedKnobFill"] = accentFgBrush;

        if (isIos)
        {
            ApplyIosThemeOverrides(res);
        }

        ApplySemanticRoles(res, theme, isIos);
        // The upstream dashboard's names share our palette objects, not a second hardcoded skin.
        res["ArasHeroCardBrush"] = res["ArasHeroSurfaceBrush"];
        res["ArasHeroCardBorderBrush"] = res["ArasHairlineBrush"];

        // The selected text can sit over either the rail or the moving highlight while the pill
        // catches up. Keep it legible in both positions without interpolating its foreground.
        var railPaint = ((ISolidColorBrush)res["ArasInputBgBrush"]!).Color;
        var highlightPaint = ((ISolidColorBrush)res["ArasNavActiveBgBrush"]!).Color;
        var baseCard = ((ISolidColorBrush)res["ArasCardBgBrush"]!).Color;
        var railOnWindow = Over(railPaint, bgBase);
        var railOnCard = Over(railPaint, baseCard);
        var pillText = ((ISolidColorBrush)res["ArasNavActiveFgBrush"]!).Color;
        res["ArasPillActiveFgBrush"] = new SolidColorBrush(Accessible(pillText, 4.55,
            railOnWindow, railOnCard, Over(highlightPaint, railOnWindow), Over(highlightPaint, railOnCard)));
        // Apply the opt-in surface and semantic aliases last. Previously cached theme
        // dictionaries are never mutated, including when switching away from Material.
        if (theme.Key == MaterialKey) ApplyMaterialRoles(res);
        return res;
    }

    /// <summary>
    /// Calm iOS 26 design tokens layered over the default theme: flat grouped surfaces, hairline
    /// separators, restrained shadows, system blue accent and iOS semantic colors.
    /// </summary>
    private static void ApplyIosThemeOverrides(IResourceDictionary res)
    {
        var accent = Color.Parse("#0A84FF");
        var accentHover = Color.Parse("#3B9BFF");
        var accentSoft = Color.Parse("#260A84FF");
        var green = Color.Parse("#30D158");
        var red = Color.Parse("#FF453A");
        var orange = Color.Parse("#FF9F0A");
        var textPrimary = Color.Parse("#FFFFFF");
        var textSecondary = Color.Parse("#A0A0A8");
        var textTertiary = Color.Parse("#6E6E76");

        var cardBrush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#FF1B1C22"), 0.0),
                new GradientStop(Color.Parse("#FF15161B"), 1.0)
            }
        };
        var popupBrush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#FF24252B"), 0.0),
                new GradientStop(Color.Parse("#FF1B1C21"), 1.0)
            }
        };
        var hairline = new SolidColorBrush(Color.Parse("#12FFFFFF"));
        var separator = new SolidColorBrush(Color.Parse("#16FFFFFF"));
        var accentBrush = new SolidColorBrush(accent);
        var accentHoverBrush = new SolidColorBrush(accentHover);
        var accentSoftBrush = new SolidColorBrush(accentSoft);
        var inputBrush = new SolidColorBrush(Color.Parse("#FF1F2026"));
        var elevatedBrush = new SolidColorBrush(Color.Parse("#FF26272E"));
        var hoverBrush = new SolidColorBrush(Color.Parse("#16FFFFFF"));
        var primaryBrush = new SolidColorBrush(textPrimary);
        var secondaryBrush = new SolidColorBrush(textSecondary);
        var greenBrush = new SolidColorBrush(green);

        res["ArasWindowBgBrush"] = new SolidColorBrush(Color.Parse("#0B0C0F"));
        res["ArasGlassCardBrush"] = cardBrush;
        res["ArasGlassPopupBrush"] = popupBrush;
        res["ArasGlassElevatedBrush"] = elevatedBrush;
        res["ArasGlassBorderBrush"] = hairline;
        res["ArasGlassHighlightBrush"] = new SolidColorBrush(Color.Parse("#24FFFFFF"));
        res["ArasInputBgBrush"] = inputBrush;
        res["ArasHoverBgBrush"] = hoverBrush;
        res["ArasAccentBrush"] = accentBrush;
        res["ArasAccentHoverBrush"] = accentHoverBrush;
        res["ArasAccentFgBrush"] = Brushes.White;
        res["ArasAccentSoftBrush"] = accentSoftBrush;
        res["ArasTextPrimaryBrush"] = primaryBrush;
        res["ArasTextSecondaryBrush"] = secondaryBrush;
        res["ArasRxBrush"] = greenBrush;
        res["ArasTxBrush"] = accentBrush;
        res["ArasTimerFgBrush"] = greenBrush;

        // Extra iOS tokens consumed by IosStyles.axaml and the redesigned views
        res["ArasCardBgBrush"] = new SolidColorBrush(Color.Parse("#FF17181D"));
        res["ArasCardHoverBrush"] = new SolidColorBrush(Color.Parse("#FF202127"));
        res["ArasSecondarySurfaceBrush"] = new SolidColorBrush(Color.Parse("#FF1F2026"));
        res["ArasTertiarySurfaceBrush"] = new SolidColorBrush(Color.Parse("#FF26272E"));
        res["ArasSeparatorBrush"] = separator;
        res["ArasHairlineBrush"] = hairline;
        res["ArasTextTertiaryBrush"] = new SolidColorBrush(textTertiary);
        res["ArasGreenBrush"] = greenBrush;
        res["ArasRedBrush"] = new SolidColorBrush(red);
        res["ArasOrangeBrush"] = new SolidColorBrush(orange);

        // Liquid glass surfaces -> calm dark glass rather than bright rimmed chrome
        res["ArasLgTintColor"] = Colors.Transparent;
        res["ArasLgSurfaceColor"] = Color.FromArgb(232, 28, 29, 35);
        res["ArasLgBarSurfaceColor"] = Color.FromArgb(236, 28, 29, 35);
        res["ArasLgAccentTintColor"] = Color.FromArgb(96, accent.R, accent.G, accent.B);
        res["ArasLgShadowColor"] = Color.FromArgb(38, 0, 0, 0);
        res["ArasLgHighlightOpacity"] = 0.34;
        res["ArasLgConnectedTintColor"] = Color.FromArgb(84, green.R, green.G, green.B);
        res["ArasLgConnectedSurfaceColor"] = Color.FromArgb(70, 48, 209, 88);

        // Restrained, modern shadows (no neon halo, no inset mirror rims)
        res["ArasSubCardShadow"] = BoxShadows.Parse("0 0 0 0 #00000000");
        res["ArasGlassBarShadow"] = BoxShadows.Parse("0 8 24 0 #38000000");
        res["ArasSidebarShadow"] = BoxShadows.Parse("0 8 24 0 #38000000");
        res["ArasActivityPanelShadow"] = BoxShadows.Parse("0 0 0 0 #00000000");
        res["ArasEmptyStateShadow"] = BoxShadows.Parse("0 0 0 0 #00000000");
        res["ArasBottomNavShadow"] = BoxShadows.Parse("0 10 28 0 #59000000");
        res["ArasServerBubbleShadow"] = BoxShadows.Parse("0 1 2 0 #1F000000");
        res["ArasServerBubbleHoverShadow"] = BoxShadows.Parse("0 4 14 0 #33000000");
        res["ArasServerBubbleSelectedShadow"] = BoxShadows.Parse("0 4 14 0 #33000000");
        res["ArasV2BoxRowShadow"] = BoxShadows.Parse("0 1 2 0 #1F000000");
        res["ArasV2BoxRowHoverShadow"] = BoxShadows.Parse("0 2 8 0 #26000000");
        res["ArasV2BoxRowSelectedShadow"] = BoxShadows.Parse("0 2 8 0 #26000000");

        // Server card / navigation tokens
        res["ArasServerCardBgBrush"] = new SolidColorBrush(Color.Parse("#FF17181D"));
        res["ArasServerCardBorderBrush"] = hairline;
        res["ArasServerCardHoverBgBrush"] = new SolidColorBrush(Color.Parse("#FF202127"));
        res["ArasServerCardHoverBorderBrush"] = new SolidColorBrush(Color.Parse("#1EFFFFFF"));
        res["ArasServerCardPressedBgBrush"] = new SolidColorBrush(Color.Parse("#FF26272E"));
        res["ArasServerCardSelectedTitleBrush"] = Brushes.White;
        res["ArasServerCardSelectedBgBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#FF182840"), 0.0),
                new GradientStop(Color.Parse("#FF132033"), 1.0)
            }
        };
        res["ArasServerCardSelectedBorderBrush"] = new SolidColorBrush(Color.Parse("#800A84FF"));
        res["ArasServerCardSelectedHoverBgBrush"] = new SolidColorBrush(Color.Parse("#FF1B2D49"));
        res["ArasServerCardSelectedHoverBorderBrush"] = new SolidColorBrush(Color.Parse("#B30A84FF"));
        res["ArasServerCardSelectSheenBrush"] = new SolidColorBrush(Colors.Transparent);

        res["ArasNavFgBrush"] = new SolidColorBrush(Color.Parse("#8E8E93"));
        res["ArasNavHoverFgBrush"] = primaryBrush;
        res["ArasNavHoverBgBrush"] = new SolidColorBrush(Color.Parse("#12FFFFFF"));
        res["ArasNavHoverBorderBrush"] = Brushes.Transparent;
        res["ArasNavActiveFgBrush"] = accentBrush;
        res["ArasNavActiveIconBrush"] = accentBrush;
        res["ArasNavActiveBorderBrush"] = Brushes.Transparent;
        res["ArasNavActiveBgBrush"] = new SolidColorBrush(Color.Parse("#260A84FF"));

        // Calm blue/green orb gradients (no washed-out glass rims)
        res["ArasOrbBezelBrush"] = new SolidColorBrush(Color.Parse("#260A84FF"));
        res["ArasOrbDisconnectedBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.1, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.9, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#FF2C2D36"), 0.0),
                new GradientStop(Color.Parse("#FF1E1F26"), 0.55),
                new GradientStop(Color.Parse("#FF16171C"), 1.0)
            }
        };
        res["ArasOrbConnectedBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.12, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.88, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#FF5BE37A"), 0.0),
                new GradientStop(Color.Parse("#FF30D158"), 0.5),
                new GradientStop(Color.Parse("#FF248A3D"), 1.0)
            }
        };
        res["ArasOrbConnectedShadow"] = BoxShadows.Parse("0 10 28 0 #3D30D158");
        res["ArasOrbDisconnectedShadow"] = BoxShadows.Parse("0 8 22 0 #47000000");

        // Semi.Avalonia control tokens used by popups, lists and textboxes
        res["SemiColorPrimary"] = accent;
        res["SemiColorPrimaryPointerover"] = accentHover;
        res["SemiColorPrimaryActive"] = Color.Parse("#0071E3");
        res["SemiColorFocusBorder"] = accent;
        res["SemiColorBorder"] = Color.Parse("#1FFFFFFF");
        res["SemiColorFill0"] = Color.Parse("#FF1F2026");
        res["SemiColorFill1"] = Color.Parse("#FF26272E");
        res["SemiColorFill2"] = accentSoft;
        res["SemiColorText0"] = textPrimary;
        res["SemiColorText1"] = textPrimary;
        res["SemiColorText2"] = textSecondary;
        res["SemiColorText3"] = textSecondary;
        res["SemiColorBackground0"] = Color.Parse("#0B0C0F");
        res["SemiColorBackground1"] = Color.Parse("#111218");
        res["SemiColorBackground2"] = Color.Parse("#1B1C21");
        res["SemiColorBackground3"] = Color.Parse("#24252B");
        res["SemiColorBackground0Brush"] = new SolidColorBrush(Color.Parse("#0B0C0F"));
        res["SemiColorBackground1Brush"] = new SolidColorBrush(Color.Parse("#111218"));
        res["SemiColorBackground2Brush"] = new SolidColorBrush(Color.Parse("#1B1C21"));
        res["SemiColorBackground3Brush"] = new SolidColorBrush(Color.Parse("#24252B"));
        res["SemiColorBorderBrush"] = new SolidColorBrush(Color.Parse("#1FFFFFFF"));
        res["SemiColorPrimaryBrush"] = accentBrush;
        res["SemiColorPrimaryPointeroverBrush"] = accentHoverBrush;
        res["SemiColorPrimaryActiveBrush"] = new SolidColorBrush(Color.Parse("#0071E3"));
        res["SemiColorSuccess"] = accent;
        res["SemiColorSuccessBrush"] = accentBrush;
        res["SemiColorSuccessPointeroverBrush"] = accentHoverBrush;
        res["SemiColorSuccessActiveBrush"] = new SolidColorBrush(Color.Parse("#0071E3"));
        res["SemiColorSuccessLight"] = accentSoft;
        res["SemiColorSuccessLightBrush"] = accentSoftBrush;
        res["SemiColorText0Brush"] = primaryBrush;
        res["SemiColorText1Brush"] = primaryBrush;
        res["SemiColorText2Brush"] = secondaryBrush;

        res["ToggleSwitchCheckedBackground"] = accentBrush;
        res["ToggleSwitchCheckedPointeroverBackground"] = accentHoverBrush;
        res["ToggleSwitchCheckedPressedBackground"] = new SolidColorBrush(Color.Parse("#0071E3"));
        res["ToggleSwitchCheckedKnobFill"] = Brushes.White;
        res["ToggleSwitchUncheckedBackground"] = new SolidColorBrush(Color.Parse("#3A3A3F"));
        res["ToggleSwitchUncheckedPointeroverBackground"] = new SolidColorBrush(Color.Parse("#48484F"));

        res["ButtonDefaultBackground"] = elevatedBrush;
        res["ButtonDefaultPointeroverBackground"] = hoverBrush;
        res["ButtonDefaultPressedBackground"] = accentSoftBrush;
        res["ButtonDefaultForeground"] = primaryBrush;
        res["TextBoxDefaultBackground"] = inputBrush;
        res["TextBoxPointeroverBackground"] = inputBrush;
        res["TextBoxFocusBackground"] = inputBrush;
        res["ComboBoxSelectorBackground"] = inputBrush;
        res["ComboBoxSelectorPointeroverBackground"] = elevatedBrush;
        res["ListBoxItemSelectedBackground"] = accentSoftBrush;
        res["ListBoxItemPointeroverBackground"] = hoverBrush;
        res["DataGridBackground"] = Brushes.Transparent;
        res["DataGridColumnHeaderBackground"] = new SolidColorBrush(Color.Parse("#FF1B1C21"));
        res["DataGridColumnHeaderHoveredBackground"] = new SolidColorBrush(Color.Parse("#FF26272E"));
        res["DataGridRowSelectedBackground"] = accentSoftBrush;
        res["DataGridRowHoveredBackground"] = hoverBrush;
        res["DataGridGridLinesBrush"] = separator;
        res["MenuFlyoutBackground"] = popupBrush;
        res["FlyoutBackground"] = popupBrush;
        res["ComboBoxPopupBackground"] = popupBrush;
    }
}
