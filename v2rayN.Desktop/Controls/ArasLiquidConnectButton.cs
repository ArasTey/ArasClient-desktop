using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.VisualTree;
using ArasClient.Desktop.Motion;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using ArasClient.Desktop.Common;
using SkiaSharp;

namespace ArasClient.Desktop.Controls;

/// <summary>
/// Button-backed, state-driven Skia rendering of the Aras mark. Only visual properties
/// are animated. Button owns pointer, keyboard and automation activation semantics.
/// </summary>
public sealed partial class ArasLiquidConnectButton : Button
{
    public static readonly StyledProperty<bool> IsConnectedProperty =
        AvaloniaProperty.Register<ArasLiquidConnectButton, bool>(nameof(IsConnected));

    public static readonly StyledProperty<bool> IsConnectingProperty =
        AvaloniaProperty.Register<ArasLiquidConnectButton, bool>(nameof(IsConnecting));

    public bool IsConnected
    {
        get => GetValue(IsConnectedProperty);
        set => SetValue(IsConnectedProperty, value);
    }

    public bool IsConnecting
    {
        get => GetValue(IsConnectingProperty);
        set => SetValue(IsConnectingProperty, value);
    }

    public event EventHandler? Clicked;

    private readonly record struct LogoPal(
        SKColor A1, SKColor A2, SKColor A3,
        SKColor S1, SKColor S2,
        SKColor W1, SKColor W2, SKColor W3,
        SKColor Ob1, SKColor Ob2, SKColor Ob3,
        float AccR, float AccG, float AccB);

    private sealed record OrbTheme(
        bool IsLight,
        bool IsEmerald,
        SKColor CoreLight, SKColor CoreDark,
        SKColor RimBase, SKColor ShadowTint,
        SKColor GapStroke, SKColor ShadowColor, byte ShadowAlpha,
        LogoPal Idle);

    private static readonly string APathSvg =
        "M 228 109 C 242 90, 260 85, 276 86 C 292 87, 301 94, 308 106 L 474 408 C 479 417, 476 423, 466 423 L 424 421 C 402 418, 385 405, 374 388 L 273 199 C 269 192, 262 192, 257 200 L 143 388 C 128 411, 108 422, 86 423 L 58 424 C 49 424, 47 418, 52 410 Z";

    private static readonly string SwooshPathSvg =
        "M 35 403 C 27 397, 25 388, 29 378 C 36 361, 58 346, 118 324 C 178 302, 256 283, 337 268 L 299 307 C 350 293, 405 268, 439 238 C 452 225, 453 208, 436 192 C 424 183, 412 180, 398 177 C 428 177, 456 183, 470 193 C 484 205, 486 225, 475 246 C 460 272, 424 298, 368 323 C 314 346, 254 362, 193 373 L 236 327 C 176 341, 112 362, 68 378 C 48 383, 36 391, 35 403 Z";

    private static readonly string ShadowFacetSvg =
        "M 268 193 C 234 186, 174 236, 102 321 L 207 286 L 260 198 Z";

    private static readonly string AHighlightSvg =
        "M 235 107 C 247 93, 263 89, 276 90 C 289 91, 297 97, 304 109 L 368 225";

    private static readonly string SwooshHighlightSvg =
        "M 34 380 C 44 360, 74 342, 122 325 C 180 304, 256 285, 332 271";

    private static readonly SKPath CachedAPath = SKPath.ParseSvgPathData(APathSvg);
    private static readonly SKPath CachedSwooshPath = SKPath.ParseSvgPathData(SwooshPathSvg);
    private static readonly SKPath CachedShadowFacetPath = SKPath.ParseSvgPathData(ShadowFacetSvg);
    private static readonly SKPath CachedAHighlightPath = SKPath.ParseSvgPathData(AHighlightSvg);
    private static readonly SKPath CachedSwooshHighlightPath = SKPath.ParseSvgPathData(SwooshHighlightSvg);

    private static SKColor F(float r, float g, float b, byte a = 255) =>
        new((byte)Math.Clamp(Math.Round(r * 255f), 0, 255),
            (byte)Math.Clamp(Math.Round(g * 255f), 0, 255),
            (byte)Math.Clamp(Math.Round(b * 255f), 0, 255), a);

    private static SKColor H(string hex) => SKColor.Parse(hex);

    private static readonly LogoPal ConnectedPal = new(
        H("#A7F3D0"), H("#34D399"), H("#10B981"),
        H("#059669"), H("#047857"),
        H("#ECFDF5"), H("#6EE7B7"), H("#10B981"),
        H("#047857"), H("#10B981"), H("#065F46"),
        0.16f, 0.90f, 0.62f);

    private static readonly LogoPal ConnectingPal = new(
        H("#FDE68A"), H("#F59E0B"), H("#D97706"),
        H("#B45309"), H("#78350F"),
        H("#FEF3C7"), H("#FBBF24"), H("#D97706"),
        H("#78350F"), H("#B45309"), H("#451A03"),
        0.96f, 0.68f, 0.14f);

    private static readonly LogoPal ConnectedAquaPal = new(
        H("#99F6E4"), H("#14B8A6"), H("#0F766E"),
        H("#115E59"), H("#042F2E"),
        H("#CCFBF1"), H("#2DD4BF"), H("#0D9488"),
        H("#042F2E"), H("#115E59"), H("#02201F"),
        0.16f, 0.88f, 0.76f);

    private static readonly Dictionary<string, OrbTheme> ThemeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(ArasThemeKey.CrystalGlass)] = new OrbTheme(
            false, false,
            F(0.105f, 0.115f, 0.145f, 235), F(0.060f, 0.066f, 0.086f, 240),
            F(0.90f, 0.94f, 1.0f), F(0.0f, 0.02f, 0.06f),
            new SKColor(20, 22, 28, 232), H("#05070C"), 150,
            new LogoPal(H("#7CC4FF"), H("#3B9BFF"), H("#0A84FF"), H("#0A70D6"), H("#064A92"),
                H("#BFE0FF"), H("#5EB0FF"), H("#0A84FF"), H("#082B55"), H("#0A5FB8"), H("#052655"),
                0.28f, 0.62f, 0.98f)),

        [nameof(ArasThemeKey.OledBlack)] = new OrbTheme(
            false, false,
            F(0.052f, 0.058f, 0.068f), F(0.024f, 0.027f, 0.033f),
            F(0.95f, 0.97f, 1.0f), F(0.0f, 0.02f, 0.08f),
            new SKColor(6, 8, 12, 235), H("#000514"), 166,
            new LogoPal(H("#00EEFF"), H("#0094FF"), H("#0F35FF"), H("#0044E8"), H("#0824B8"),
                H("#00F6FF"), H("#00A3FF"), H("#0B4BFF"), H("#062A8A"), H("#0A45B8"), H("#041E66"),
                0.0f, 0.68f, 1.0f)),

        [nameof(ArasThemeKey.MidnightViolet)] = new OrbTheme(
            false, false,
            F(0.115f, 0.062f, 0.195f), F(0.068f, 0.032f, 0.130f),
            F(0.92f, 0.86f, 1.0f), F(0.06f, 0.01f, 0.12f),
            new SKColor(18, 9, 34, 235), H("#090218"), 173,
            new LogoPal(H("#D8B4FE"), H("#9333EA"), H("#4C1D95"), H("#581C87"), H("#2E1065"),
                H("#E9D5FF"), H("#A855F7"), H("#6D28D9"), H("#2E1065"), H("#4C1D95"), H("#1B073D"),
                0.62f, 0.30f, 0.96f)),

        [nameof(ArasThemeKey.ObsidianSlate)] = new OrbTheme(
            false, false,
            F(0.095f, 0.118f, 0.165f), F(0.058f, 0.074f, 0.108f),
            F(0.88f, 0.92f, 0.98f), F(0.02f, 0.03f, 0.08f),
            new SKColor(16, 22, 33, 235), H("#050810"), 163,
            new LogoPal(H("#93C5FD"), H("#3B82F6"), H("#1E40AF"), H("#1D4ED8"), H("#172554"),
                H("#DBEAFE"), H("#60A5FA"), H("#2563EB"), H("#172554"), H("#1E40AF"), H("#0F172A"),
                0.32f, 0.56f, 0.96f)),

        [nameof(ArasThemeKey.EmeraldNoir)] = new OrbTheme(
            false, true,
            F(0.044f, 0.135f, 0.102f), F(0.022f, 0.082f, 0.060f),
            F(0.84f, 0.98f, 0.92f), F(0.01f, 0.07f, 0.04f),
            new SKColor(7, 24, 18, 235), H("#02120B"), 168,
            new LogoPal(H("#6EE7B7"), H("#10B981"), H("#047857"), H("#065F46"), H("#022C22"),
                H("#A7F3D0"), H("#34D399"), H("#059669"), H("#022C22"), H("#065F46"), H("#011C15"),
                0.12f, 0.78f, 0.54f)),

        [nameof(ArasThemeKey.CrimsonNoir)] = new OrbTheme(
            false, false,
            F(0.155f, 0.044f, 0.072f), F(0.092f, 0.024f, 0.042f),
            F(1.0f, 0.88f, 0.90f), F(0.08f, 0.01f, 0.03f),
            new SKColor(26, 7, 13, 235), H("#140207"), 173,
            new LogoPal(H("#FDA4AF"), H("#E11D48"), H("#881337"), H("#9F1239"), H("#4C0519"),
                H("#FFE4E6"), H("#FB7185"), H("#BE123C"), H("#4C0519"), H("#881337"), H("#2E0310"),
                0.90f, 0.18f, 0.34f)),

        [nameof(ArasThemeKey.PureWhite)] = new OrbTheme(
            true, false,
            F(0.994f, 0.996f, 1.0f), F(0.924f, 0.938f, 0.962f),
            F(0.76f, 0.80f, 0.86f), F(0.11f, 0.13f, 0.18f),
            new SKColor(241, 244, 249, 245), H("#0F172A"), 61,
            new LogoPal(H("#00D4FF"), H("#0284C7"), H("#1D4ED8"), H("#1E40AF"), H("#1E3A8A"),
                H("#38BDF8"), H("#0EA5E9"), H("#1D4ED8"), H("#1E3A8A"), H("#2563EB"), H("#172554"),
                0.05f, 0.56f, 0.95f)),

        [nameof(ArasThemeKey.WarmCream)] = new OrbTheme(
            true, false,
            F(0.996f, 0.986f, 0.966f), F(0.934f, 0.900f, 0.844f),
            F(0.80f, 0.74f, 0.66f), F(0.22f, 0.16f, 0.10f),
            new SKColor(243, 236, 224, 245), H("#451A03"), 56,
            new LogoPal(H("#FBBF24"), H("#D97706"), H("#92400E"), H("#B45309"), H("#78350F"),
                H("#FDE68A"), H("#F59E0B"), H("#B45309"), H("#78350F"), H("#B45309"), H("#451A03"),
                0.85f, 0.52f, 0.08f)),

        [nameof(ArasThemeKey.SoftVanilla)] = new OrbTheme(
            true, false,
            F(1.0f, 0.995f, 0.976f), F(0.954f, 0.928f, 0.858f),
            F(0.82f, 0.78f, 0.68f), F(0.20f, 0.17f, 0.10f),
            new SKColor(249, 244, 230, 245), H("#312E81"), 51,
            new LogoPal(H("#60A5FA"), H("#4F46E5"), H("#312E81"), H("#3730A3"), H("#1E1B4B"),
                H("#93C5FD"), H("#6366F1"), H("#4338CA"), H("#1E1B4B"), H("#3730A3"), H("#151338"),
                0.34f, 0.32f, 0.88f)),
    };

    // All interaction springs share one demand-driven render callback. The decorative
    // progress phase has no operational meaning: it runs only while the VM reports busy.
    private ArasSpring _scale = new(1), _dx = new(0), _dy = new(0);
    private ArasSpring _glassBlend = new(1);
    private ArasOrbMotion _pose;
    private bool _applyingPresentation;
    private OrbTheme _theme;
    private LogoPal _idleFrom;
    private float _pointerX, _pointerY;
    private float _heading = .22f, _ringAngle = -90f;
    private double _sweep = 1;
    private const double SweepSeconds = .30;
    private TopLevel? _top;
    private long _lastSample;
    private bool _hasMouse, _focusRing, _enterHeld;
    private ArasFrameLease? _frame;
    private readonly List<Visual> _ancestors = new();

    public ArasLiquidConnectButton()
    {
        Cursor = new Cursor(StandardCursorType.Hand);
        Focusable = true;
        ClipToBounds = false;
        // Native Button supplies its automation peer and click semantics; the entire
        // visible surface is rendered below, not by the platform's rectangular template.
        Template = null;
        _theme = ResolveTheme();
        _idleFrom = _theme.Idle;
        AutomationProperties.SetName(this, "Connection");
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        _frame = new ArasFrameLease(OnFrame);
        foreach (var ancestor in this.GetVisualAncestors())
        {
            ancestor.PropertyChanged += OnAncestorChanged;
            _ancestors.Add(ancestor);
        }
        ArasThemeManager.ThemeChanged += OnThemeChanged;
        ArasMotionPreferences.Changed += PreferencesChanged;
        _theme = ResolveTheme();
        _idleFrom = _theme.Idle;
        _materialActive = ArasThemeManager.IsMaterialActive;
        _materialPalette = null;
        _materialRipple = 1;
        Sync(true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ArasThemeManager.ThemeChanged -= OnThemeChanged;
        ArasMotionPreferences.Changed -= PreferencesChanged;
        foreach (var ancestor in _ancestors) ancestor.PropertyChanged -= OnAncestorChanged;
        _ancestors.Clear();
        _frame?.Cancel();
        _top = null;
        _frame = null;
        _hasMouse = _focusRing = _enterHeld = false;
        _lastSample = 0;
        _pointerX = _pointerY = 0;
        _sweep = 1;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnAncestorChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty || e.Property == Window.WindowStateProperty)
            Sync(!ArasMotionPreferences.CanAnimate(this));
    }

    private void PreferencesChanged()
    {
        if (Dispatcher.UIThread.CheckAccess()) Sync(true);
        else Dispatcher.UIThread.Post(() => Sync(true));
    }

    private void OnThemeChanged(string key)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => OnThemeChanged(key));
            return;
        }
        if (_top is null) return;
        var wasMaterial = _materialActive;
        _materialPalette = null;
        _materialActive = string.Equals(key, ArasThemeManager.MaterialKey, StringComparison.OrdinalIgnoreCase);
        if (_materialActive && wasMaterial) InvalidateVisual(); // same parent theme, different live Material palette
        if (_materialActive != wasMaterial)
        {
            _materialRipple = 1;
            Sync(true);
        }
        var normalized = ArasThemeManager.NormalizeThemeKey(key);
        var next = ThemeMap.GetValueOrDefault(normalized) ?? ThemeMap[nameof(ArasThemeKey.CrystalGlass)];
        if (ReferenceEquals(next, _theme)) return;
        SampleElapsed();
        _idleFrom = Blend(_idleFrom, _theme.Idle, Unit(_glassBlend.Value));
        _theme = next;
        _glassBlend.Snap(0);
        Sync();
    }

    private static OrbTheme ResolveTheme()
    {
        var key = ArasThemeManager.NormalizeThemeKey(ConfigTextHandler.Config?.UiItem?.CurrentTheme);
        return ThemeMap.GetValueOrDefault(key) ?? ThemeMap[nameof(ArasThemeKey.CrystalGlass)];
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _hasMouse = e.Pointer.Type == PointerType.Mouse;
        Sync();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hasMouse = false;
        _pointerX = _pointerY = 0;
        Sync();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_hasMouse || Bounds.Width < 1 || Bounds.Height < 1) return;
        var p = e.GetPosition(this);
        _pointerX = (float)Math.Clamp(2 * p.X / Bounds.Width - 1, -1, 1);
        _pointerY = (float)Math.Clamp(2 * p.Y / Bounds.Height - 1, -1, 1);
        // Material's flat monogram has no cursor parallax. Storing the tap
        // location does not warrant additional renders as the pointer moves.
        if (!_materialActive) Sync();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (_materialActive && Bounds.Width >= 1 && Bounds.Height >= 1)
        {
            var p = e.GetPosition(this);
            // Map into the circular ink plane, not the surrounding landscape
            // layout box. Outer ornaments still activate the accessible button.
            var radius = Math.Max(1d, Math.Min(Bounds.Width, Bounds.Height) * MaterialRadius * _scale.Value);
            var x = (p.X - Bounds.Width * .5) / radius;
            var y = (p.Y - Bounds.Height * .5) / radius;
            var inverse = 1 / Math.Max(1, Math.Sqrt(x*x + y*y) / .93);
            _materialHitX = (float)(x * inverse); _materialHitY = (float)(y * inverse);
        }
        base.OnPointerPressed(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_materialActive && e.Key is Key.Enter or Key.Space) _materialHitX = _materialHitY = 0;
        if (e.Key == Key.Enter && _enterHeld) { e.Handled = true; return; }
        if (e.Key == Key.Enter) _enterHeld = true;
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Enter) _enterHeld = false;
        base.OnKeyUp(e);
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        _focusRing = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
        InvalidateVisual();
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _enterHeld = _focusRing = false;
        InvalidateVisual();
    }

    protected override void OnClick()
    {
        if (!IsEffectivelyEnabled || IsConnecting) return;
        base.OnClick();
        Clicked?.Invoke(this, EventArgs.Empty);
    }

    internal void ApplyConnectionPresentation(bool enabled, bool working, bool verified, bool failed)
    {
        if (IsEnabled == enabled && IsConnecting == working && IsConnected == verified &&
            _materialError == failed) return;

        // State/enablement is published atomically to the visual tracks. Avalonia's own
        // property notifications and the native button's activation guard remain immediate.
        _applyingPresentation = true;
        try
        {
            _materialError = failed;
            SetCurrentValue(IsEnabledProperty, enabled);
            SetCurrentValue(IsConnectingProperty, working);
            SetCurrentValue(IsConnectedProperty, verified);
        }
        finally { _applyingPresentation = false; }
        Sync();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_top is null || _applyingPresentation) return;
        if (change.Property == IsPressedProperty && _materialActive && IsPressed && IsEffectivelyEnabled)
            _materialRipple = ArasMotionPreferences.CanAnimate(this) ? 0 : 1;

        if (change.Property == IsConnectedProperty || change.Property == IsConnectingProperty ||
            change.Property == IsPressedProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == IsVisibleProperty)
            Sync();
    }

    private static float Unit(double value) => (float)Math.Clamp(value, 0, 1);
    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    private static SKColor LerpCol(SKColor a, SKColor b, float t) =>
        new((byte)Math.Round(a.Red + (b.Red - a.Red) * t),
            (byte)Math.Round(a.Green + (b.Green - a.Green) * t),
            (byte)Math.Round(a.Blue + (b.Blue - a.Blue) * t),
            (byte)Math.Round(a.Alpha + (b.Alpha - a.Alpha) * t));

    // Always interpolate from endpoints, never from already quantized RGB channels.
    private static LogoPal Blend(LogoPal a, LogoPal b, float t)
    {
        if (t <= 0) return a;
        if (t >= 1) return b;
        return new(
            LerpCol(a.A1,b.A1,t), LerpCol(a.A2,b.A2,t), LerpCol(a.A3,b.A3,t),
            LerpCol(a.S1,b.S1,t), LerpCol(a.S2,b.S2,t),
            LerpCol(a.W1,b.W1,t), LerpCol(a.W2,b.W2,t), LerpCol(a.W3,b.W3,t),
            LerpCol(a.Ob1,b.Ob1,t), LerpCol(a.Ob2,b.Ob2,t), LerpCol(a.Ob3,b.Ob3,t),
            Lerp(a.AccR,b.AccR,t), Lerp(a.AccG,b.AccG,t), Lerp(a.AccB,b.AccB,t));
    }

    private static void Aim(ref ArasSpring spring, double target, MotionSpec spec, bool snap)
    {
        if (snap) spring.Snap(target);
        else if (spring.Target != target) spring.To(target, spec);
    }

    private void Sync(bool reset = false)
    {
        if (_top is null) return;
        var animate = ArasMotionPreferences.CanAnimate(this);
        if (animate && !reset) SampleElapsed();
        bool snap = reset || !animate;
        bool hover = _hasMouse && IsEffectivelyEnabled;
        bool down = IsPressed && IsEffectivelyEnabled;
        var pull = down ? 2.2 : 1.3;
        Aim(ref _scale, !animate ? 1 : down ? .968 : hover ? 1.014 : 1,
            down ? ArasMotionTokens.Press : ArasMotionTokens.Release, snap);
        Aim(ref _dx, !_materialActive && hover && animate ? _pointerX * pull : 0, ArasMotionTokens.Hover, snap);
        Aim(ref _dy, !_materialActive && hover && animate ? _pointerY * pull : 0, ArasMotionTokens.Hover, snap);
        var target = IsConnecting ? OrbPose.Working : IsConnected ? OrbPose.Verified :
            _materialActive && _materialError ? OrbPose.Rejected : OrbPose.Idle;
        // In Classic a verification highlight finishes its one specular pass once
        // started; a quick retry cannot reset its position or cut it in mid-flight.
        if (!snap && !_materialActive && _pose.Pose != OrbPose.Verified &&
            target == OrbPose.Verified && _sweep >= 1)
            _sweep = 0;
        _pose.Retarget(target, _materialActive, IsEffectivelyEnabled, hover, down, snap);
        Aim(ref _glassBlend, 1, ArasMotionTokens.Theme, snap);
        if (snap) { _sweep = 1; _materialRipple = 1; _lastSample = 0; }
        if (snap && !animate) { _heading = .22f; _ringAngle = -90; }
        InvalidateVisual();
        if (animate && NeedsFrames) QueueFrame();
    }

    private bool NeedsFrames => IsConnecting || _scale.IsRunning || _dx.IsRunning ||
        _dy.IsRunning || _pose.IsRunning || _glassBlend.IsRunning || _sweep < 1 || (_materialActive && _materialRipple < 1);

    private void QueueFrame()
    {
        if (_top is null || _frame is not { } lease || !lease.TryQueue()) return;
        if (_lastSample == 0) _lastSample = Stopwatch.GetTimestamp();
        _top.RequestAnimationFrame(lease.Deliver);
    }

    private void SampleElapsed()
    {
        var now = Stopwatch.GetTimestamp();
        if (_lastSample == 0 || now <= _lastSample) return;
        var dt = Stopwatch.GetElapsedTime(_lastSample, now).TotalSeconds;
        _lastSample = now;
        var previousBusy = Unit(_pose.Value.Busy);
        _scale.Step(dt); _dx.Step(dt); _dy.Step(dt);
        _pose.Step(dt); _glassBlend.Step(dt);
        // Average the endpoint speeds, and cap only angular displacement after a long
        // compositor stall. Shape tracks still advance using the full measured time.
        var phaseDt = (float)Math.Min(dt, .05);
        var speed = .5f * (previousBusy + Unit(_pose.Value.Busy));
        _heading = (_heading - (1.85f * speed * phaseDt)) % (MathF.PI * 2);
        _ringAngle = (_ringAngle + 78 * speed * phaseDt) % 360;
        _sweep = Math.Min(1, _sweep + dt / SweepSeconds);
        if (_materialActive)
            _materialRipple = Math.Min(1, _materialRipple + dt / .28);
    }

    private void OnFrame()
    {
        if (!ArasMotionPreferences.CanAnimate(this)) { Sync(true); return; }
        SampleElapsed();
        InvalidateVisual();
        if (NeedsFrames) QueueFrame();
        else _lastSample = 0;
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= 2 || Bounds.Height <= 2) return;
        if (_materialActive) { DrawMaterial(context); return; }
        var pose = _pose.Value;
        var active = Unit(pose.Orbit);
        var busy = Unit(pose.Busy);
        var idle = Blend(_idleFrom, _theme.Idle, Unit(_glassBlend.Value));
        var connected = _theme.IsEmerald ? ConnectedAquaPal : ConnectedPal;
        var pal = Blend(Blend(idle, connected, Unit(pose.Online)), ConnectingPal, busy);
        var snapshot = new DrawSnapshot(
            new Rect(Bounds.Size), _theme, pal,
            (float)_scale.Value, (float)_dx.Value, (float)_dy.Value,
            active, _heading,
            busy, _focusRing,
            _ringAngle, active * Lerp(506, 145, busy),
            (float)_sweep, Unit(pose.Online));
        context.Custom(new OrbDrawOp(snapshot));
    }

    private readonly record struct DrawSnapshot(
        Rect Bounds,
        OrbTheme Theme,
        LogoPal Pal,
        float Scale,
        float Ox,
        float Oy,
        float OrbitBlend,
        float HeadAngle,
        float Busy,
        bool FocusRing,
        float RingAngle,
        float RingLen,
        float Sweep,
        float SweepPresence);

    private sealed class OrbDrawOp(DrawSnapshot s) : ICustomDrawOperation
    {
        private const float OrbitCx = 258f, OrbitCy = 296f, OrbitRx = 224f, OrbitRy = 62f;
        private static readonly float CosT = MathF.Cos(-0.35f);
        private static readonly float SinT = MathF.Sin(-0.35f);

        public Rect Bounds => s.Bounds.Inflate(24);
        public void Dispose() { }
        private DrawSnapshot Snapshot => s;
        public bool Equals(ICustomDrawOperation? other) => other is OrbDrawOp op && Snapshot == op.Snapshot;
        public bool HitTest(Point p) => s.Bounds.Contains(p);

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null) return;
            using var lease = leaseFeature.Lease();
            var canvas = lease.SkCanvas;

            var cx = (float)(s.Bounds.Width * 0.5) + s.Ox;
            var cy = (float)(s.Bounds.Height * 0.5) + s.Oy;
            var rad = (float)(Math.Min(s.Bounds.Width, s.Bounds.Height) * 0.5) * s.Scale;
            if (rad <= 4f) return;

            var accent = F(s.Pal.AccR, s.Pal.AccG, s.Pal.AccB);
            var active = s.OrbitBlend;

            canvas.Save();

            // 1. OUTER SHADOW / AMBIENT GLOW
            if (s.Theme.IsLight)
            {
                using var shPaintMaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.16f);
                using var shPaint = new SKPaint
                {
                    IsAntialias = true,
                    Color = s.Theme.ShadowTint.WithAlpha(34),
                    MaskFilter = shPaintMaskFilter
                };
                canvas.DrawCircle(cx, cy + rad * 0.12f, rad * 0.96f, shPaint);

                using var accGlowMaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.22f);
                using var accGlow = new SKPaint
                {
                    IsAntialias = true,
                    Color = accent.WithAlpha((byte)(22 + 32 * active)),
                    MaskFilter = accGlowMaskFilter
                };
                canvas.DrawCircle(cx, cy + rad * 0.16f, rad * 0.88f, accGlow);
            }
            else
            {
                using var darkShadowMaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.18f);
                using var darkShadow = new SKPaint
                {
                    IsAntialias = true,
                    Color = new SKColor(0, 0, 0, 110),
                    MaskFilter = darkShadowMaskFilter
                };
                canvas.DrawCircle(cx, cy + rad * 0.10f, rad * 0.95f, darkShadow);

                if (active > 0.02f)
                {
                    using var accHaloMaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.28f);
                    using var accHalo = new SKPaint
                    {
                        IsAntialias = true,
                        Color = accent.WithAlpha((byte)(42 * active)),
                        MaskFilter = accHaloMaskFilter
                    };
                    canvas.DrawCircle(cx, cy, rad * 1.02f, accHalo);
                }
            }

            // 2. GLASS ORB CORE + INTERNAL BOUNCE + BEVEL + GROOVE + SPECULAR DOME + RIM
            using (var orbClip = new SKPath())
            {
                orbClip.AddCircle(cx, cy, rad);
                canvas.Save();
                canvas.ClipPath(orbClip, SKClipOperation.Intersect, true);

                // Core radial gradient
                using var corePaintShader = SKShader.CreateRadialGradient(
                        new SKPoint(cx, cy), rad,
                        [s.Theme.CoreLight, s.Theme.CoreDark],
                        [0f, 1f], SKShaderTileMode.Clamp);
                using (var corePaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = corePaintShader
                })
                {
                    canvas.DrawCircle(cx, cy, rad, corePaint);
                }

                // Bottom internal caustic bounce
                using var bouncePaintShader = SKShader.CreateRadialGradient(
                        new SKPoint(cx, cy + rad * 0.72f), rad * 0.78f,
                        [accent.WithAlpha((byte)(s.Theme.IsLight ? (32 + 34 * active) : (26 + 34 * active))), accent.WithAlpha(0)],
                        [0f, 1f], SKShaderTileMode.Clamp);
                using (var bouncePaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = bouncePaintShader
                })
                {
                    canvas.DrawCircle(cx, cy, rad, bouncePaint);
                }

                // Top specular glass dome reflection
                canvas.Save();
                canvas.Translate(cx - rad * 0.08f, cy - rad * 0.52f);
                canvas.Scale(1.0f, 0.52f);
                using var domePaintShader = SKShader.CreateRadialGradient(
                        new SKPoint(s.Ox * .8f, s.Oy * .6f), rad * 0.68f,
                        [s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)64 : (byte)28), s.Theme.RimBase.WithAlpha(0)],
                        [0f, 1f], SKShaderTileMode.Clamp);
                using (var domePaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = domePaintShader
                })
                {
                    canvas.DrawCircle(0, 0, rad * 0.68f, domePaint);
                }
                canvas.Restore();

                // Inner specular bevel ring
                using var bevelPaintShader = SKShader.CreateLinearGradient(
                        new SKPoint(cx - rad * 0.6f, cy - rad * 0.85f),
                        new SKPoint(cx + rad * 0.55f, cy + rad * 0.85f),
                        [
                            s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)55 : (byte)32),
                            SKColors.Transparent,
                            accent.WithAlpha((byte)(s.Theme.IsLight ? 24 : (22 + 30 * active)))
                        ],
                        [0f, 0.52f, 1f], SKShaderTileMode.Clamp);
                using (var bevelPaint = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = Math.Max(4f, rad * 0.14f),
                    Shader = bevelPaintShader
                })
                {
                    canvas.DrawCircle(cx, cy, rad - bevelPaint.StrokeWidth * 0.45f, bevelPaint);
                }

                // Subtle recessed glass groove near edge
                using (var groovePaint = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 2.2f,
                    Color = s.Theme.IsLight ? s.Theme.ShadowTint.WithAlpha(52) : new SKColor(0, 0, 0, 75)
                })
                {
                    canvas.DrawCircle(cx, cy, rad - 2.6f, groovePaint);
                }

                canvas.Restore();
            }

            // Crisp directional glass specular rim line
            using var rimPaintShader = SKShader.CreateLinearGradient(
                    new SKPoint(cx - rad * 0.65f, cy - rad * 0.85f),
                    new SKPoint(cx + rad * 0.65f, cy + rad * 0.85f),
                    [
                        s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)220 : (byte)165),
                        s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)90 : (byte)45),
                        accent.WithAlpha((byte)(70 + 85 * active))
                    ],
                    [0f, 0.48f, 1f], SKShaderTileMode.Clamp);
            using (var rimPaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.35f,
                Shader = rimPaintShader
            })
            {
                canvas.DrawCircle(cx, cy, rad - 0.7f, rimPaint);
            }

            if (s.FocusRing)
            {
                using var focus = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke,
                    StrokeWidth = 2, Color = s.Theme.IsLight ? new SKColor(24, 43, 67) : new SKColor(224, 237, 252) };
                canvas.DrawCircle(cx, cy, rad + 3.2f, focus);
            }

            // 3. RIM SPINNER ARC (r = 80.5/86)
            if (active > 0.01f && s.RingLen > 1f)
            {
                var ringRad = rad * (80.5f / 86f);
                var sweepDeg = Math.Clamp((s.RingLen / 506f) * 360f, 1f, 360f);
                var arcAlpha = (byte)Math.Clamp(Math.Round(active * Lerp(108, 190, s.Busy)), 0, 255);
                using var arcPaintShader = SKShader.CreateSweepGradient(
                        new SKPoint(cx, cy),
                        [s.Pal.W1.WithAlpha(arcAlpha), s.Pal.A2.WithAlpha((byte)(arcAlpha * 0.3f)), s.Pal.A2.WithAlpha(0)],
                        [0f, 0.55f, 1f]);
                using var arcPaint = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1.6f,
                    StrokeCap = SKStrokeCap.Round,
                    Shader = arcPaintShader
                };
                canvas.Save();
                canvas.RotateDegrees(s.RingAngle, cx, cy);
                var oval = new SKRect(cx - ringRad, cy - ringRad, cx + ringRad, cy + ringRad);
                canvas.DrawArc(oval, 0f, sweepDeg, false, arcPaint);
                canvas.Restore();
            }

            // 4. ARON VECTOR LOGO + 3D ORBITAL RIBBON (60% of orb size, 512x512 viewBox)
            var logoSize = rad * 2f * 0.60f;
            var scale = logoSize / 512f;
            canvas.Save();
            // Glass and lighting retain their gentle cursor parallax; the branded mark's
            // anchor never follows it. Press scaling still occurs around the center.
            canvas.Translate(((float)s.Bounds.Width - logoSize) * .5f,
                ((float)s.Bounds.Height - logoSize) * .5f);
            canvas.Scale(scale, scale);

            SKPath? orbitFrontFill = null, orbitFrontSpec = null, orbitBackFill = null, orbitBackSpec = null;
            if (active > 0.01f)
            {
                var arcSpan = Lerp(3.15f, 3.55f, s.Busy);
                BuildRibbonPaths(s.HeadAngle, arcSpan, out orbitFrontFill, out orbitFrontSpec, out orbitBackFill, out orbitBackSpec);
            }

            try
            {
                // 4a. Orbit Back (behind 'A')
                if (orbitBackFill is not null && active > 0.01f)
                {
                    var backAlpha = (byte)Math.Clamp(Math.Round(active * 0.88f * 255f), 0, 255);
                    using var obPaintShader = SKShader.CreateLinearGradient(
                            new SKPoint(76f, 128f), new SKPoint(435f, 384f),
                            [s.Pal.Ob1.WithAlpha(backAlpha), s.Pal.Ob2.WithAlpha(backAlpha), s.Pal.Ob3.WithAlpha(backAlpha)],
                            [0f, 0.55f, 1f], SKShaderTileMode.Clamp);
                    using var obPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = obPaintShader
                    };
                    canvas.DrawPath(orbitBackFill, obPaint);

                    if (orbitBackSpec is not null)
                    {
                        using var obsPaint = new SKPaint
                        {
                            IsAntialias = true,
                            Style = SKPaintStyle.Stroke,
                            StrokeWidth = 1.6f,
                            StrokeCap = SKStrokeCap.Round,
                            Color = new SKColor(255, 255, 255, (byte)(40 * active))
                        };
                        canvas.DrawPath(orbitBackSpec, obsPaint);
                    }
                }

                // 4b. 'A' Body + Shadow Facet + Top Highlight
                using var aPaintShader = SKShader.CreateLinearGradient(
                        new SKPoint(348f, 72f), new SKPoint(133f, 450f),
                        [s.Pal.A1, s.Pal.A2, s.Pal.A3],
                        [0f, 0.46f, 1f], SKShaderTileMode.Clamp);
                using var aPaintImageFilter = SKImageFilter.CreateDropShadow(0, 12, 10, 10,
                        s.Theme.IsLight ? new SKColor(15, 23, 42, 36) : new SKColor(0, 0, 0, 145));
                using (var aPaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = aPaintShader,
                    ImageFilter = aPaintImageFilter
                })
                {
                    canvas.DrawPath(CachedAPath, aPaint);
                }

                canvas.Save();
                canvas.ClipPath(CachedAPath, SKClipOperation.Intersect, true);

                using var sfPaintShader = SKShader.CreateLinearGradient(
                        new SKPoint(333f, 164f), new SKPoint(102f, 384f),
                        [s.Pal.S1.WithAlpha(184), s.Pal.S2.WithAlpha(118), s.Pal.S2.WithAlpha(0)],
                        [0f, 0.60f, 1f], SKShaderTileMode.Clamp);
                using (var sfPaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = sfPaintShader
                })
                {
                    canvas.DrawPath(CachedShadowFacetPath, sfPaint);
                }

                using (var ahPaint = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 2.6f,
                    StrokeCap = SKStrokeCap.Round,
                    Color = new SKColor(255, 255, 255, 88)
                })
                {
                    canvas.DrawPath(CachedAHighlightPath, ahPaint);
                }

                // Docked gap cutout stroke
                var dockedAlpha = Math.Clamp(1f - active * 0.35f, 0.65f, 1f);
                if (dockedAlpha > 0.01f)
                {
                    using var gapPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = 14f,
                        StrokeJoin = SKStrokeJoin.Round,
                        Color = s.Theme.GapStroke.WithAlpha((byte)(s.Theme.GapStroke.Alpha * dockedAlpha))
                    };
                    canvas.DrawPath(CachedSwooshPath, gapPaint);
                }

                canvas.Restore();

                // 4c. Docked Swoosh + Specular Highlight + Shimmer Sweep
                if (dockedAlpha > 0.01f)
                {
                    var dByte = (byte)Math.Round(dockedAlpha * 255f);
                    using var swPaintShader = SKShader.CreateLinearGradient(
                            new SKPoint(450f, 154f), new SKPoint(51f, 420f),
                            [s.Pal.W1.WithAlpha(dByte), s.Pal.W2.WithAlpha(dByte), s.Pal.W3.WithAlpha(dByte)],
                            [0f, 0.52f, 1f], SKShaderTileMode.Clamp);
                    using var swPaintImageFilter = SKImageFilter.CreateDropShadow(0, 8, 5.5f, 5.5f,
                            s.Theme.ShadowColor.WithAlpha((byte)(s.Theme.ShadowAlpha * dockedAlpha)));
                    using (var swPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = swPaintShader,
                        ImageFilter = swPaintImageFilter
                    })
                    {
                        canvas.DrawPath(CachedSwooshPath, swPaint);
                    }

                    using (var swhPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = 2.4f,
                        StrokeCap = SKStrokeCap.Round,
                        Color = new SKColor(255, 255, 255, (byte)(108 * dockedAlpha))
                    })
                    {
                        canvas.DrawPath(CachedSwooshHighlightPath, swhPaint);
                    }

                }

                // One short specular pass after a real connected edge; settled states are still.
                if (s.Sweep > 0 && s.Sweep < 1 && s.SweepPresence > 0)
                {
                    var shimmerX = -230f + s.Sweep * 1000f;
                    canvas.Save();
                    canvas.ClipPath(CachedAPath, SKClipOperation.Intersect, true);
                    canvas.Skew(-0.404f, 0f);
                    using var shimPaintShader = SKShader.CreateLinearGradient(
                            new SKPoint(shimmerX, 0f), new SKPoint(shimmerX + 200f, 0f),
                            [
                                new SKColor(255, 255, 255, 0),
                                new SKColor(255, 255, 255, (byte)(100 * s.SweepPresence * MathF.Sin(s.Sweep * MathF.PI))),
                                new SKColor(255, 255, 255, 0)
                            ],
                            [0.42f, 0.50f, 0.58f], SKShaderTileMode.Clamp);
                    using var shimPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = shimPaintShader
                    };
                    canvas.DrawRect(shimmerX, 80f, 200f, 355f, shimPaint);
                    canvas.Restore();
                }

                // 4d. Orbit Front (in front of 'A')
                if (orbitFrontFill is not null && active > 0.01f)
                {
                    var fAlpha = (byte)Math.Clamp(Math.Round(active * 255f), 0, 255);
                    using var ofPaintShader = SKShader.CreateLinearGradient(
                            new SKPoint(440f, 113f), new SKPoint(61f, 399f),
                            [s.Pal.W1.WithAlpha(fAlpha), s.Pal.W2.WithAlpha(fAlpha), s.Pal.W3.WithAlpha(fAlpha)],
                            [0f, 0.48f, 1f], SKShaderTileMode.Clamp);
                    using var ofPaintImageFilter = SKImageFilter.CreateDropShadow(0, 8, 5.5f, 5.5f,
                            s.Theme.ShadowColor.WithAlpha((byte)(s.Theme.ShadowAlpha * active)));
                    using var ofPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = ofPaintShader,
                        ImageFilter = ofPaintImageFilter
                    };
                    canvas.DrawPath(orbitFrontFill, ofPaint);

                    if (orbitFrontSpec is not null)
                    {
                        using var ofsPaint = new SKPaint
                        {
                            IsAntialias = true,
                            Style = SKPaintStyle.Stroke,
                            StrokeWidth = 2.2f,
                            StrokeCap = SKStrokeCap.Round,
                            Color = new SKColor(255, 255, 255, (byte)(148 * active))
                        };
                        canvas.DrawPath(orbitFrontSpec, ofsPaint);
                    }
                }
            }
            finally
            {
                orbitFrontFill?.Dispose();
                orbitFrontSpec?.Dispose();
                orbitBackFill?.Dispose();
                orbitBackSpec?.Dispose();
            }

            canvas.Restore();
            canvas.Restore();
        }

        private readonly record struct SamplePt(float Z, float Ux, float Uy, float Lx, float Ly);

        private static (float X, float Y, float Z) Project3D(float angle, float extraY)
        {
            var x0 = MathF.Cos(angle) * OrbitRx;
            var z = MathF.Sin(angle);
            var y0 = z * OrbitRy + extraY;
            var persp = 1f + z * 0.085f;
            var px = x0 * persp;
            var py = y0 * persp;
            return (OrbitCx + px * CosT - py * SinT, OrbitCy + px * SinT + py * CosT, z);
        }

        private static void BuildRibbonPaths(
            float headAngle, float arcSpan,
            out SKPath frontFill, out SKPath frontSpec,
            out SKPath backFill, out SKPath backSpec)
        {
            const int n = 48;
            Span<SamplePt> samples = stackalloc SamplePt[n + 1];
            for (var i = 0; i <= n; i++)
            {
                var u = (float)i / n;
                var ang = headAngle - arcSpan * (1f - u);
                var taper = MathF.Pow(Math.Max(0, MathF.Sin(u * MathF.PI)), 0.72f);
                var dNotch = (u - 0.62f) / 0.075f;
                var notch = MathF.Exp(-(dNotch * dNotch)) * 9.0f;
                var pC = Project3D(ang, notch * 0.35f);
                var halfT = (1.5f + taper * 22.5f) * (0.76f + 0.24f * ((pC.Z + 1f) * 0.5f));
                var pN = Project3D(ang + 0.02f, notch * 0.35f);
                var tx = pN.X - pC.X;
                var ty = pN.Y - pC.Y;
                var tLen = MathF.Sqrt(tx * tx + ty * ty);
                if (tLen < 1e-4f) tLen = 1f;
                var nx = -ty / tLen;
                var ny = tx / tLen;
                samples[i] = new SamplePt(pC.Z, pC.X + nx * halfT, pC.Y + ny * halfT, pC.X - nx * halfT, pC.Y - ny * halfT);
            }

            BuildSeg(samples, p => p.Z >= -0.04f, out frontFill, out frontSpec);
            BuildSeg(samples, p => p.Z < 0.04f, out backFill, out backSpec);
        }

        private static void BuildSeg(ReadOnlySpan<SamplePt> samples, Func<SamplePt, bool> pred, out SKPath fill, out SKPath spec)
        {
            fill = new SKPath();
            spec = new SKPath();
            var start = -1;

            for (var i = 0; i <= samples.Length; i++)
            {
                var ok = i < samples.Length && pred(samples[i]);
                if (ok && start < 0)
                {
                    start = i;
                }
                else if (!ok && start >= 0)
                {
                    var len = i - start;
                    if (len >= 2)
                    {
                        fill.MoveTo(samples[start].Ux, samples[start].Uy);
                        for (var k = start + 1; k < i; k++) fill.LineTo(samples[k].Ux, samples[k].Uy);
                        for (var k = i - 1; k >= start; k--) fill.LineTo(samples[k].Lx, samples[k].Ly);
                        fill.Close();

                        spec.MoveTo(samples[start].Ux, samples[start].Uy);
                        for (var k = start + 1; k < i; k++) spec.LineTo(samples[k].Ux, samples[k].Uy);
                    }
                    start = -1;
                }
            }
        }
    }
}
