using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using ArasClient.Desktop.Common;
using ServiceLib.Enums;
using SkiaSharp;

namespace ArasClient.Desktop.Controls;

/// <summary>
/// Native 60fps SkiaSharp Liquid Glass Connect Orb ported 1:1 from aron_vpn_liquid_glass_all_9_themes.html.
/// Includes all 9 harmonized themes, glass bevel/rim/dome optical rendering, 3D-projected orbital ribbon,
/// rim spinner arc, shimmer sweep, spring scale + magnetic pointer drag, and real VPN state sync.
/// </summary>
public sealed class ArasLiquidConnectButton : Control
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

    private sealed record LogoPal(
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

    private static readonly LogoPal DisconnectHoverPal = new(
        H("#FDA4AF"), H("#F43F5E"), H("#9F1239"),
        H("#881337"), H("#4C0519"),
        H("#FFE4E6"), H("#FB7185"), H("#E11D48"),
        H("#4C0519"), H("#881337"), H("#3B0414"),
        0.95f, 0.25f, 0.37f);

    private static readonly Dictionary<string, OrbTheme> ThemeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(ETheme.CrystalGlass)] = new OrbTheme(
            false, false,
            F(0.075f, 0.135f, 0.235f, 168), F(0.042f, 0.082f, 0.155f, 185),
            F(0.90f, 0.96f, 1.0f), F(0.02f, 0.06f, 0.14f),
            new SKColor(13, 25, 45, 215), H("#020814"), 158,
            new LogoPal(H("#38F2FF"), H("#0EA5E9"), H("#1D4ED8"), H("#0369A1"), H("#0C4A6E"),
                H("#A5F3FC"), H("#38BDF8"), H("#0284C7"), H("#082F49"), H("#0369A1"), H("#041C32"),
                0.14f, 0.72f, 0.98f)),

        [nameof(ETheme.OledBlack)] = new OrbTheme(
            false, false,
            F(0.052f, 0.058f, 0.068f), F(0.024f, 0.027f, 0.033f),
            F(0.95f, 0.97f, 1.0f), F(0.0f, 0.02f, 0.08f),
            new SKColor(6, 8, 12, 235), H("#000514"), 166,
            new LogoPal(H("#00EEFF"), H("#0094FF"), H("#0F35FF"), H("#0044E8"), H("#0824B8"),
                H("#00F6FF"), H("#00A3FF"), H("#0B4BFF"), H("#062A8A"), H("#0A45B8"), H("#041E66"),
                0.0f, 0.68f, 1.0f)),

        [nameof(ETheme.MidnightViolet)] = new OrbTheme(
            false, false,
            F(0.115f, 0.062f, 0.195f), F(0.068f, 0.032f, 0.130f),
            F(0.92f, 0.86f, 1.0f), F(0.06f, 0.01f, 0.12f),
            new SKColor(18, 9, 34, 235), H("#090218"), 173,
            new LogoPal(H("#D8B4FE"), H("#9333EA"), H("#4C1D95"), H("#581C87"), H("#2E1065"),
                H("#E9D5FF"), H("#A855F7"), H("#6D28D9"), H("#2E1065"), H("#4C1D95"), H("#1B073D"),
                0.62f, 0.30f, 0.96f)),

        [nameof(ETheme.ObsidianSlate)] = new OrbTheme(
            false, false,
            F(0.095f, 0.118f, 0.165f), F(0.058f, 0.074f, 0.108f),
            F(0.88f, 0.92f, 0.98f), F(0.02f, 0.03f, 0.08f),
            new SKColor(16, 22, 33, 235), H("#050810"), 163,
            new LogoPal(H("#93C5FD"), H("#3B82F6"), H("#1E40AF"), H("#1D4ED8"), H("#172554"),
                H("#DBEAFE"), H("#60A5FA"), H("#2563EB"), H("#172554"), H("#1E40AF"), H("#0F172A"),
                0.32f, 0.56f, 0.96f)),

        [nameof(ETheme.EmeraldNoir)] = new OrbTheme(
            false, true,
            F(0.044f, 0.135f, 0.102f), F(0.022f, 0.082f, 0.060f),
            F(0.84f, 0.98f, 0.92f), F(0.01f, 0.07f, 0.04f),
            new SKColor(7, 24, 18, 235), H("#02120B"), 168,
            new LogoPal(H("#6EE7B7"), H("#10B981"), H("#047857"), H("#065F46"), H("#022C22"),
                H("#A7F3D0"), H("#34D399"), H("#059669"), H("#022C22"), H("#065F46"), H("#011C15"),
                0.12f, 0.78f, 0.54f)),

        [nameof(ETheme.CrimsonNoir)] = new OrbTheme(
            false, false,
            F(0.155f, 0.044f, 0.072f), F(0.092f, 0.024f, 0.042f),
            F(1.0f, 0.88f, 0.90f), F(0.08f, 0.01f, 0.03f),
            new SKColor(26, 7, 13, 235), H("#140207"), 173,
            new LogoPal(H("#FDA4AF"), H("#E11D48"), H("#881337"), H("#9F1239"), H("#4C0519"),
                H("#FFE4E6"), H("#FB7185"), H("#BE123C"), H("#4C0519"), H("#881337"), H("#2E0310"),
                0.90f, 0.18f, 0.34f)),

        [nameof(ETheme.PureWhite)] = new OrbTheme(
            true, false,
            F(0.994f, 0.996f, 1.0f), F(0.924f, 0.938f, 0.962f),
            F(0.76f, 0.80f, 0.86f), F(0.11f, 0.13f, 0.18f),
            new SKColor(241, 244, 249, 245), H("#0F172A"), 61,
            new LogoPal(H("#00D4FF"), H("#0284C7"), H("#1D4ED8"), H("#1E40AF"), H("#1E3A8A"),
                H("#38BDF8"), H("#0EA5E9"), H("#1D4ED8"), H("#1E3A8A"), H("#2563EB"), H("#172554"),
                0.05f, 0.56f, 0.95f)),

        [nameof(ETheme.WarmCream)] = new OrbTheme(
            true, false,
            F(0.996f, 0.986f, 0.966f), F(0.934f, 0.900f, 0.844f),
            F(0.80f, 0.74f, 0.66f), F(0.22f, 0.16f, 0.10f),
            new SKColor(243, 236, 224, 245), H("#451A03"), 56,
            new LogoPal(H("#FBBF24"), H("#D97706"), H("#92400E"), H("#B45309"), H("#78350F"),
                H("#FDE68A"), H("#F59E0B"), H("#B45309"), H("#78350F"), H("#B45309"), H("#451A03"),
                0.85f, 0.52f, 0.08f)),

        [nameof(ETheme.SoftVanilla)] = new OrbTheme(
            true, false,
            F(1.0f, 0.995f, 0.976f), F(0.954f, 0.928f, 0.858f),
            F(0.82f, 0.78f, 0.68f), F(0.20f, 0.17f, 0.10f),
            new SKColor(249, 244, 230, 245), H("#312E81"), 51,
            new LogoPal(H("#60A5FA"), H("#4F46E5"), H("#312E81"), H("#3730A3"), H("#1E1B4B"),
                H("#93C5FD"), H("#6366F1"), H("#4338CA"), H("#1E1B4B"), H("#3730A3"), H("#151338"),
                0.34f, 0.32f, 0.88f)),
    };

    // Real-time spring & orbital animation state
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastSec;
    private OrbTheme _theme;
    private LogoPal _curPal;
    private bool _isHover;
    private bool _isDown;
    private float _dragX, _dragY;
    private float _s = 1f, _vs;
    private float _ox, _vox, _oy, _voy;
    private float _headAngle = 0.22f;
    private float _orbitBlend;
    private float _angVel;
    private float _ringAngle = -90f;
    private float _ringLen;
    private bool _wasConnected;

    public ArasLiquidConnectButton()
    {
        Cursor = new Cursor(StandardCursorType.Hand);
        ClipToBounds = false;
        _theme = ResolveTheme();
        _curPal = _theme.Idle;

        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _timer.Tick += OnTick;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ArasThemeManager.ThemeChanged += OnThemeChanged;
        _theme = ResolveTheme();
        _curPal = GetTargetPal();
        _lastSec = _clock.Elapsed.TotalSeconds;
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _timer.Stop();
        ArasThemeManager.ThemeChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(string _)
    {
        Dispatcher.UIThread.Post(() => _theme = ResolveTheme());
    }

    private static OrbTheme ResolveTheme()
    {
        var key = ArasThemeManager.NormalizeThemeKey(ConfigTextHandler.Config?.UiItem?.CurrentTheme);
        return ThemeMap.TryGetValue(key, out var t) ? t : ThemeMap[nameof(ETheme.CrystalGlass)];
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _isHover = true;
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _isHover = false;
        _isDown = false;
        _dragX = 0;
        _dragY = 0;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (Bounds.Width <= 1 || Bounds.Height <= 1) return;
        var pt = e.GetPosition(this);
        var dx = (float)((pt.X - Bounds.Width * 0.5) / (Bounds.Width * 0.5));
        var dy = (float)((pt.Y - Bounds.Height * 0.5) / (Bounds.Height * 0.5));
        var pull = _isDown ? 5.0f : 2.2f;
        _dragX = Math.Clamp(dx, -1f, 1f) * pull;
        _dragY = Math.Clamp(dy, -1f, 1f) * pull;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isDown = true;
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_isDown)
        {
            _isDown = false;
            var pt = e.GetPosition(this);
            if (pt.X >= -8 && pt.Y >= -8 && pt.X <= Bounds.Width + 8 && pt.Y <= Bounds.Height + 8)
            {
                _vs += 1.25f;
                if (!IsConnected && !IsConnecting)
                {
                    _headAngle = 0.22f;
                }
                Clicked?.Invoke(this, EventArgs.Empty);
            }
            e.Handled = true;
        }
    }

    private LogoPal GetTargetPal()
    {
        if (IsConnecting) return ConnectingPal;
        if (IsConnected && _isHover) return DisconnectHoverPal;
        if (IsConnected) return _theme.IsEmerald ? ConnectedAquaPal : ConnectedPal;
        return _theme.Idle;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static SKColor LerpCol(SKColor a, SKColor b, float t) =>
        new((byte)Math.Round(a.Red + (b.Red - a.Red) * t),
            (byte)Math.Round(a.Green + (b.Green - a.Green) * t),
            (byte)Math.Round(a.Blue + (b.Blue - a.Blue) * t),
            (byte)Math.Round(a.Alpha + (b.Alpha - a.Alpha) * t));

    private void OnTick(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed.TotalSeconds;
        var dt = (float)Math.Clamp(now - _lastSec, 0.001, 0.04);
        _lastSec = now;

        if (IsConnected && !_wasConnected)
        {
            _vs += 1.4f;
        }
        _wasConnected = IsConnected;

        // Spring scale + magnetic pointer drag
        var targetS = _isDown ? 0.962f : (_isHover ? 1.018f : 1.0f);
        _vs += ((targetS - _s) * 320f - _vs * 26f) * dt;
        _s += _vs * dt;

        _vox += ((_dragX - _ox) * 220f - _vox * 22f) * dt;
        _voy += ((_dragY - _oy) * 220f - _voy * 22f) * dt;
        _ox += _vox * dt;
        _oy += _voy * dt;

        // Smooth palette interpolation
        var tp = GetTargetPal();
        var ce = Math.Min(1f, dt * 5.5f);
        _curPal = new LogoPal(
            LerpCol(_curPal.A1, tp.A1, ce), LerpCol(_curPal.A2, tp.A2, ce), LerpCol(_curPal.A3, tp.A3, ce),
            LerpCol(_curPal.S1, tp.S1, ce), LerpCol(_curPal.S2, tp.S2, ce),
            LerpCol(_curPal.W1, tp.W1, ce), LerpCol(_curPal.W2, tp.W2, ce), LerpCol(_curPal.W3, tp.W3, ce),
            LerpCol(_curPal.Ob1, tp.Ob1, ce), LerpCol(_curPal.Ob2, tp.Ob2, ce), LerpCol(_curPal.Ob3, tp.Ob3, ce),
            Lerp(_curPal.AccR, tp.AccR, ce), Lerp(_curPal.AccG, tp.AccG, ce), Lerp(_curPal.AccB, tp.AccB, ce));

        // 3D orbital ribbon kinematics
        var isActive = IsConnecting || IsConnected;
        _orbitBlend = Lerp(_orbitBlend, isActive ? 1f : 0f, Math.Min(1f, dt * 6.0f));
        var targetVel = IsConnecting ? -6.2f : (IsConnected ? -2.2f : 0f);
        _angVel = Lerp(_angVel, targetVel, Math.Min(1f, dt * 3.6f));
        _headAngle += _angVel * dt;

        // Rim spinner arc kinematics
        var targetRingLen = IsConnecting ? 145f : (IsConnected ? 506f : 0f);
        _ringLen = Lerp(_ringLen, targetRingLen, Math.Min(1f, dt * 4.5f));
        _ringAngle = (_ringAngle + (IsConnecting ? 240f : 28f) * dt) % 360f;

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= 2 || Bounds.Height <= 2) return;
        var snapshot = new DrawSnapshot(
            Bounds, _theme, _curPal,
            _s, _ox, _oy,
            _orbitBlend, _headAngle,
            IsConnecting, IsConnected,
            _ringAngle, _ringLen,
            (float)(_clock.Elapsed.TotalMilliseconds));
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
        bool IsConnecting,
        bool IsConnected,
        float RingAngle,
        float RingLen,
        float ElapsedMs);

    private sealed class OrbDrawOp(DrawSnapshot s) : ICustomDrawOperation
    {
        private const float OrbitCx = 258f, OrbitCy = 296f, OrbitRx = 224f, OrbitRy = 62f;
        private static readonly float CosT = MathF.Cos(-0.35f);
        private static readonly float SinT = MathF.Sin(-0.35f);

        public Rect Bounds => s.Bounds.Inflate(24);
        public void Dispose() { }
        public bool Equals(ICustomDrawOperation? other) => false;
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
                using var shPaint = new SKPaint
                {
                    IsAntialias = true,
                    Color = s.Theme.ShadowTint.WithAlpha(34),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.16f)
                };
                canvas.DrawCircle(cx, cy + rad * 0.12f, rad * 0.96f, shPaint);

                using var accGlow = new SKPaint
                {
                    IsAntialias = true,
                    Color = accent.WithAlpha((byte)(22 + 32 * active)),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.22f)
                };
                canvas.DrawCircle(cx, cy + rad * 0.16f, rad * 0.88f, accGlow);
            }
            else
            {
                using var darkShadow = new SKPaint
                {
                    IsAntialias = true,
                    Color = new SKColor(0, 0, 0, 110),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.18f)
                };
                canvas.DrawCircle(cx, cy + rad * 0.10f, rad * 0.95f, darkShadow);

                if (active > 0.02f)
                {
                    using var accHalo = new SKPaint
                    {
                        IsAntialias = true,
                        Color = accent.WithAlpha((byte)(42 * active)),
                        MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, rad * 0.28f)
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
                using (var corePaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = SKShader.CreateRadialGradient(
                        new SKPoint(cx, cy), rad,
                        [s.Theme.CoreLight, s.Theme.CoreDark],
                        [0f, 1f], SKShaderTileMode.Clamp)
                })
                {
                    canvas.DrawCircle(cx, cy, rad, corePaint);
                }

                // Bottom internal caustic bounce
                using (var bouncePaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = SKShader.CreateRadialGradient(
                        new SKPoint(cx, cy + rad * 0.72f), rad * 0.78f,
                        [accent.WithAlpha((byte)(s.Theme.IsLight ? (32 + 34 * active) : (26 + 34 * active))), accent.WithAlpha(0)],
                        [0f, 1f], SKShaderTileMode.Clamp)
                })
                {
                    canvas.DrawCircle(cx, cy, rad, bouncePaint);
                }

                // Top specular glass dome reflection
                canvas.Save();
                canvas.Translate(cx - rad * 0.08f, cy - rad * 0.52f);
                canvas.Scale(1.0f, 0.52f);
                using (var domePaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = SKShader.CreateRadialGradient(
                        new SKPoint(0, 0), rad * 0.68f,
                        [s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)64 : (byte)28), s.Theme.RimBase.WithAlpha(0)],
                        [0f, 1f], SKShaderTileMode.Clamp)
                })
                {
                    canvas.DrawCircle(0, 0, rad * 0.68f, domePaint);
                }
                canvas.Restore();

                // Inner specular bevel ring
                using (var bevelPaint = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = Math.Max(4f, rad * 0.14f),
                    Shader = SKShader.CreateLinearGradient(
                        new SKPoint(cx - rad * 0.6f, cy - rad * 0.85f),
                        new SKPoint(cx + rad * 0.55f, cy + rad * 0.85f),
                        [
                            s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)55 : (byte)32),
                            SKColors.Transparent,
                            accent.WithAlpha((byte)(s.Theme.IsLight ? 24 : (22 + 30 * active)))
                        ],
                        [0f, 0.52f, 1f], SKShaderTileMode.Clamp)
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
            using (var rimPaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.35f,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(cx - rad * 0.65f, cy - rad * 0.85f),
                    new SKPoint(cx + rad * 0.65f, cy + rad * 0.85f),
                    [
                        s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)220 : (byte)165),
                        s.Theme.RimBase.WithAlpha(s.Theme.IsLight ? (byte)90 : (byte)45),
                        accent.WithAlpha((byte)(70 + 85 * active))
                    ],
                    [0f, 0.48f, 1f], SKShaderTileMode.Clamp)
            })
            {
                canvas.DrawCircle(cx, cy, rad - 0.7f, rimPaint);
            }

            // 3. RIM SPINNER ARC (r = 80.5/86)
            if (active > 0.01f && s.RingLen > 1f)
            {
                var ringRad = rad * (80.5f / 86f);
                var sweepDeg = Math.Clamp((s.RingLen / 506f) * 360f, 1f, 360f);
                var arcAlpha = (byte)Math.Clamp(Math.Round(active * (s.IsConnecting ? 230 : 108)), 0, 255);
                using var arcPaint = new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1.6f,
                    StrokeCap = SKStrokeCap.Round,
                    Shader = SKShader.CreateSweepGradient(
                        new SKPoint(cx, cy),
                        [s.Pal.W1.WithAlpha(arcAlpha), s.Pal.A2.WithAlpha((byte)(arcAlpha * 0.3f)), s.Pal.A2.WithAlpha(0)],
                        [0f, 0.55f, 1f])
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
            canvas.Translate(cx - logoSize * 0.5f, cy - logoSize * 0.5f);
            canvas.Scale(scale, scale);

            SKPath? orbitFrontFill = null, orbitFrontSpec = null, orbitBackFill = null, orbitBackSpec = null;
            if (active > 0.01f)
            {
                var arcSpan = s.IsConnecting ? 3.55f : 3.15f;
                BuildRibbonPaths(s.HeadAngle, arcSpan, out orbitFrontFill, out orbitFrontSpec, out orbitBackFill, out orbitBackSpec);
            }

            try
            {
                // 4a. Orbit Back (behind 'A')
                if (orbitBackFill is not null && active > 0.01f)
                {
                    var backAlpha = (byte)Math.Clamp(Math.Round(active * 0.88f * 255f), 0, 255);
                    using var obPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = SKShader.CreateLinearGradient(
                            new SKPoint(76f, 128f), new SKPoint(435f, 384f),
                            [s.Pal.Ob1.WithAlpha(backAlpha), s.Pal.Ob2.WithAlpha(backAlpha), s.Pal.Ob3.WithAlpha(backAlpha)],
                            [0f, 0.55f, 1f], SKShaderTileMode.Clamp)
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
                using (var aPaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = SKShader.CreateLinearGradient(
                        new SKPoint(348f, 72f), new SKPoint(133f, 450f),
                        [s.Pal.A1, s.Pal.A2, s.Pal.A3],
                        [0f, 0.46f, 1f], SKShaderTileMode.Clamp),
                    ImageFilter = SKImageFilter.CreateDropShadow(0, 12, 10, 10,
                        s.Theme.IsLight ? new SKColor(15, 23, 42, 36) : new SKColor(0, 0, 0, 145))
                })
                {
                    canvas.DrawPath(CachedAPath, aPaint);
                }

                canvas.Save();
                canvas.ClipPath(CachedAPath, SKClipOperation.Intersect, true);

                using (var sfPaint = new SKPaint
                {
                    IsAntialias = true,
                    Shader = SKShader.CreateLinearGradient(
                        new SKPoint(333f, 164f), new SKPoint(102f, 384f),
                        [s.Pal.S1.WithAlpha(184), s.Pal.S2.WithAlpha(118), s.Pal.S2.WithAlpha(0)],
                        [0f, 0.60f, 1f], SKShaderTileMode.Clamp)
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
                    using (var swPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = SKShader.CreateLinearGradient(
                            new SKPoint(450f, 154f), new SKPoint(51f, 420f),
                            [s.Pal.W1.WithAlpha(dByte), s.Pal.W2.WithAlpha(dByte), s.Pal.W3.WithAlpha(dByte)],
                            [0f, 0.52f, 1f], SKShaderTileMode.Clamp),
                        ImageFilter = SKImageFilter.CreateDropShadow(0, 8, 5.5f, 5.5f,
                            s.Theme.ShadowColor.WithAlpha((byte)(s.Theme.ShadowAlpha * dockedAlpha)))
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

                    // Shimmer sweep clipped to swoosh
                    var shimmerX = ((s.ElapsedMs * 0.11f) % 980f) - 260f;
                    canvas.Save();
                    canvas.ClipPath(CachedSwooshPath, SKClipOperation.Intersect, true);
                    canvas.Skew(-0.404f, 0f);
                    using var shimPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = SKShader.CreateLinearGradient(
                            new SKPoint(shimmerX, 0f), new SKPoint(shimmerX + 200f, 0f),
                            [
                                new SKColor(255, 255, 255, 0),
                                new SKColor(255, 255, 255, (byte)(178 * dockedAlpha)),
                                new SKColor(255, 255, 255, 0)
                            ],
                            [0.42f, 0.50f, 0.58f], SKShaderTileMode.Clamp)
                    };
                    canvas.DrawRect(shimmerX, 150f, 200f, 280f, shimPaint);
                    canvas.Restore();
                }

                // 4d. Orbit Front (in front of 'A')
                if (orbitFrontFill is not null && active > 0.01f)
                {
                    var fAlpha = (byte)Math.Clamp(Math.Round(active * 255f), 0, 255);
                    using var ofPaint = new SKPaint
                    {
                        IsAntialias = true,
                        Shader = SKShader.CreateLinearGradient(
                            new SKPoint(440f, 113f), new SKPoint(61f, 399f),
                            [s.Pal.W1.WithAlpha(fAlpha), s.Pal.W2.WithAlpha(fAlpha), s.Pal.W3.WithAlpha(fAlpha)],
                            [0f, 0.48f, 1f], SKShaderTileMode.Clamp),
                        ImageFilter = SKImageFilter.CreateDropShadow(0, 8, 5.5f, 5.5f,
                            s.Theme.ShadowColor.WithAlpha((byte)(s.Theme.ShadowAlpha * active)))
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
            var samples = new SamplePt[n + 1];
            for (var i = 0; i <= n; i++)
            {
                var u = (float)i / n;
                var ang = headAngle - arcSpan * (1f - u);
                var taper = MathF.Pow(MathF.Sin(u * MathF.PI), 0.72f);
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

        private static void BuildSeg(SamplePt[] samples, Func<SamplePt, bool> pred, out SKPath fill, out SKPath spec)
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
