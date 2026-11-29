using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Controls;

/// <summary>
/// Crisp vector-rendered SkiaSharp Country Flag squircle (with glowing Globe fallback when country is unknown).
/// Pure code-driven rendering — zero broken Windows emoji letters, infinite DPI sharpness.
/// </summary>
public class ArasCountryFlagControl : Control
{
    public static readonly StyledProperty<string?> RemarksProperty =
        AvaloniaProperty.Register<ArasCountryFlagControl, string?>(nameof(Remarks));

    public static readonly StyledProperty<string?> AddressProperty =
        AvaloniaProperty.Register<ArasCountryFlagControl, string?>(nameof(Address));

    public static readonly StyledProperty<string?> CountryCodeProperty =
        AvaloniaProperty.Register<ArasCountryFlagControl, string?>(nameof(CountryCode));

    public string? Remarks
    {
        get => GetValue(RemarksProperty);
        set => SetValue(RemarksProperty, value);
    }

    public string? Address
    {
        get => GetValue(AddressProperty);
        set => SetValue(AddressProperty, value);
    }

    public string? CountryCode
    {
        get => GetValue(CountryCodeProperty);
        set => SetValue(CountryCodeProperty, value);
    }

    private string? _resolvedCode;

    static ArasCountryFlagControl()
    {
        AffectsRender<ArasCountryFlagControl>(RemarksProperty, AddressProperty, CountryCodeProperty);
    }

    public ArasCountryFlagControl()
    {
        Width = 32;
        Height = 32;
        ArasCountryResolver.HostCountryResolved += OnHostCountryResolved;
        DetachedFromVisualTree += (_, _) => ArasCountryResolver.HostCountryResolved -= OnHostCountryResolved;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == RemarksProperty || change.Property == AddressProperty || change.Property == CountryCodeProperty)
        {
            _resolvedCode = !string.IsNullOrWhiteSpace(CountryCode)
                ? CountryCode.Trim().ToUpperInvariant()
                : ArasCountryResolver.Resolve(Remarks, Address, allowAsyncIpLookup: true);
            InvalidateVisual();
        }
    }

    private void OnHostCountryResolved(string host, string code)
    {
        if (string.IsNullOrEmpty(_resolvedCode) && !string.IsNullOrWhiteSpace(Address)
            && Address.Contains(host, StringComparison.OrdinalIgnoreCase))
        {
            _resolvedCode = code;
            Dispatcher.UIThread.Post(InvalidateVisual);
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var w = (float)Bounds.Width;
        var h = (float)Bounds.Height;
        if (w <= 2 || h <= 2) return;

        var code = _resolvedCode
            ?? (!string.IsNullOrWhiteSpace(CountryCode) ? CountryCode.Trim().ToUpperInvariant() : ArasCountryResolver.Resolve(Remarks, Address, allowAsyncIpLookup: false));

        context.Custom(new FlagDrawOp(new Rect(0, 0, w, h), code));
    }

    private sealed class FlagDrawOp : ICustomDrawOperation
    {
        private readonly Rect _bounds;
        private readonly string? _code;

        public FlagDrawOp(Rect bounds, string? code)
        {
            _bounds = bounds;
            _code = code;
        }

        public Rect Bounds => _bounds;
        public void Dispose() { }
        public bool Equals(ICustomDrawOperation? other) => false;
        public bool HitTest(Point p) => _bounds.Contains(p);

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null) return;
            using var lease = leaseFeature.Lease();
            var c = lease.SkCanvas;
            var w = (float)_bounds.Width;
            var h = (float)_bounds.Height;
            var rect = new SKRect(0.75f, 0.75f, w - 0.75f, h - 0.75f);
            var radius = Math.Min(w, h) * 0.22f; // Subtle Apple-style rounded square (~7px at 32x32)

            c.Save();
            using var clipPath = new SKPath();
            clipPath.AddRoundRect(rect, radius, radius);
            c.ClipPath(clipPath, antialias: true);

            // Preserve natural flag proportions inside a square 32x32 frame (zero stretching!)
            var drawRect = rect;
            if (!string.IsNullOrEmpty(_code) && Math.Abs(rect.Width - rect.Height) < 2f)
            {
                float targetW = rect.Height * 1.42f;
                switch (_code)
                {
                    // Left-canton flags: anchor top-left so stars/canton stay crisp and unclipped
                    case "US": case "SG": case "MY": case "GR": case "AU": case "NZ":
                    case "CN": case "TW": case "CL": case "LR": case "TG":
                        drawRect = new SKRect(rect.Left, rect.Top, rect.Left + targetW, rect.Bottom);
                        break;
                    // Centered emblem / Union Jack / cross flags: center-crop cleanly at true aspect ratio
                    case "CA": case "GB": case "KR": case "BR": case "TR": case "IL":
                    case "ZA": case "HK": case "VN": case "MX": case "PT": case "AR":
                    case "IN": case "IR": case "AZ": case "CZ": case "PH": case "PK":
                        float dx = (targetW - rect.Width) * 0.5f;
                        drawRect = new SKRect(rect.Left - dx, rect.Top, rect.Right + dx, rect.Bottom);
                        break;
                }
            }

            if (string.IsNullOrEmpty(_code) || !DrawCountryFlag(c, drawRect, _code))
            {
                if (!string.IsNullOrEmpty(_code))
                {
                    DrawIsoFallbackBadge(c, rect, _code);
                }
                else
                {
                    DrawGlowingGlobe(c, rect);
                }
            }

            // Delicate top glass reflection
            using var gloss = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
            gloss.Shader = SKShader.CreateLinearGradient(
                new SKPoint(rect.Left, rect.Top),
                new SKPoint(rect.Left, rect.Top + rect.Height * 0.25f),
                [new SKColor(255, 255, 255, 28), new SKColor(255, 255, 255, 0)],
                SKShaderTileMode.Clamp);
            c.DrawRect(rect, gloss);

            c.Restore();

            // Subtle 0.85px glass rim
            using var rim = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 0.85f,
                Color = new SKColor(255, 255, 255, 58)
            };
            c.DrawRoundRect(rect, radius, radius, rim);
        }

        private static void Fill(SKCanvas c, SKRect r, string hex)
        {
            using var p = new SKPaint { IsAntialias = true, Color = SKColor.Parse(hex) };
            c.DrawRect(r, p);
        }

        private static void HStripes(SKCanvas c, SKRect r, params string[] colors)
        {
            float sh = r.Height / colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                Fill(c, new SKRect(r.Left, r.Top + i * sh, r.Right, r.Top + (i + 1) * sh + 0.5f), colors[i]);
            }
        }

        private static void VStripes(SKCanvas c, SKRect r, params string[] colors)
        {
            float sw = r.Width / colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                Fill(c, new SKRect(r.Left + i * sw, r.Top, r.Left + (i + 1) * sw + 0.5f, r.Bottom), colors[i]);
            }
        }

        private static void NordicCross(SKCanvas c, SKRect r, string bg, string cross, string? inner = null)
        {
            Fill(c, r, bg);
            float cx = r.Left + r.Width * 0.36f;
            float cy = r.MidY;
            float cw = r.Width * (inner != null ? 0.22f : 0.16f);
            using var p = new SKPaint { IsAntialias = true, Color = SKColor.Parse(cross) };
            c.DrawRect(new SKRect(cx - cw / 2, r.Top, cx + cw / 2, r.Bottom), p);
            c.DrawRect(new SKRect(r.Left, cy - cw / 2, r.Right, cy + cw / 2), p);
            if (inner != null)
            {
                float iw = cw * 0.55f;
                p.Color = SKColor.Parse(inner);
                c.DrawRect(new SKRect(cx - iw / 2, r.Top, cx + iw / 2, r.Bottom), p);
                c.DrawRect(new SKRect(r.Left, cy - iw / 2, r.Right, cy + iw / 2), p);
            }
        }

        private static void DrawStar(SKCanvas c, float cx, float cy, float outerR, string hex)
        {
            using var path = new SKPath();
            float innerR = outerR * 0.42f;
            for (int i = 0; i < 10; i++)
            {
                double ang = -Math.PI / 2 + i * Math.PI / 5.0;
                float rad = i % 2 == 0 ? outerR : innerR;
                float x = cx + (float)(Math.Cos(ang) * rad);
                float y = cy + (float)(Math.Sin(ang) * rad);
                if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
            }
            path.Close();
            using var p = new SKPaint { IsAntialias = true, Color = SKColor.Parse(hex) };
            c.DrawPath(path, p);
        }

        private static bool DrawCountryFlag(SKCanvas c, SKRect r, string code)
        {
            switch (code)
            {
                // Horizontal tricolors & bicolors
                case "DE": HStripes(c, r, "#111115", "#F01824", "#FFD000"); return true;
                case "NL": HStripes(c, r, "#DC1C2E", "#FFFFFF", "#1D4ED8"); return true;
                case "RU": HStripes(c, r, "#FFFFFF", "#0039A6", "#D52B1E"); return true;
                case "AT": HStripes(c, r, "#ED2939", "#FFFFFF", "#ED2939"); return true;
                case "HU": HStripes(c, r, "#CE2939", "#FFFFFF", "#477050"); return true;
                case "BG": HStripes(c, r, "#FFFFFF", "#00966E", "#D62612"); return true;
                case "EE": HStripes(c, r, "#0072CE", "#111111", "#FFFFFF"); return true;
                case "LT": HStripes(c, r, "#FDB913", "#006A44", "#C1272D"); return true;
                case "LV": HStripes(c, r, "#9E3039", "#9E3039", "#FFFFFF", "#9E3039", "#9E3039"); return true;
                case "LU": HStripes(c, r, "#ED2939", "#FFFFFF", "#00A1DE"); return true;
                case "AM": HStripes(c, r, "#D90012", "#0033A0", "#F2A800"); return true;
                case "UA": HStripes(c, r, "#005BBB", "#FFD500"); return true;
                case "PL": HStripes(c, r, "#FFFFFF", "#DC143C"); return true;
                case "ID": case "MC": HStripes(c, r, "#CE1126", "#FFFFFF"); return true;
                case "ES": HStripes(c, r, "#AA151B", "#F1BF00", "#F1BF00", "#AA151B"); return true;
                case "CO": HStripes(c, r, "#FCD116", "#FCD116", "#003893", "#CE1126"); return true;
                case "AR":
                    HStripes(c, r, "#74ACDF", "#FFFFFF", "#74ACDF");
                    using (var sun = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#F6B40E") })
                        c.DrawCircle(r.MidX, r.MidY, r.Width * 0.11f, sun);
                    return true;
                case "IR":
                    HStripes(c, r, "#239F40", "#FFFFFF", "#DA0000");
                    using (var emb = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#DA0000") })
                        c.DrawCircle(r.MidX, r.MidY, r.Width * 0.08f, emb);
                    return true;
                case "IN":
                    HStripes(c, r, "#FF9933", "#FFFFFF", "#138808");
                    using (var wheel = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = SKColor.Parse("#000080") })
                        c.DrawCircle(r.MidX, r.MidY, r.Width * 0.10f, wheel);
                    return true;
                case "AZ":
                    HStripes(c, r, "#00B5E2", "#EF3340", "#509E2F");
                    using (var w = new SKPaint { IsAntialias = true, Color = SKColors.White })
                        c.DrawCircle(r.MidX, r.MidY, r.Width * 0.09f, w);
                    return true;
                case "EG": HStripes(c, r, "#CE1126", "#FFFFFF", "#111111"); return true;
                case "SI": HStripes(c, r, "#FFFFFF", "#005DA4", "#ED1C24"); return true;
                case "SK": HStripes(c, r, "#FFFFFF", "#0B4EA2", "#EE1C25"); return true;
                case "HR": HStripes(c, r, "#FF0000", "#FFFFFF", "#171796"); return true;
                case "RS": HStripes(c, r, "#C6363C", "#0C4076", "#FFFFFF"); return true;
                case "TH": HStripes(c, r, "#A51931", "#FFFFFF", "#2D2A4A", "#2D2A4A", "#FFFFFF", "#A51931"); return true;

                // Vertical tricolors
                case "FR": VStripes(c, r, "#0038B8", "#FFFFFF", "#F02438"); return true;
                case "IT": VStripes(c, r, "#009246", "#FFFFFF", "#CE2B37"); return true;
                case "BE": VStripes(c, r, "#141414", "#FAE042", "#ED2939"); return true;
                case "RO": case "TD": VStripes(c, r, "#002B7F", "#FCD116", "#CE1126"); return true;
                case "MD": VStripes(c, r, "#0046AE", "#FFD200", "#CC092F"); return true;
                case "IE": VStripes(c, r, "#169B62", "#FFFFFF", "#FF883E"); return true;
                case "PT": VStripes(c, r, "#006600", "#FF0000", "#FF0000"); return true;
                case "MX":
                    VStripes(c, r, "#006847", "#FFFFFF", "#CE1126");
                    using (var em = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#8B5A2B") })
                        c.DrawCircle(r.MidX, r.MidY, r.Width * 0.08f, em);
                    return true;
                case "PE": VStripes(c, r, "#D91023", "#FFFFFF", "#D91023"); return true;
                case "NG": VStripes(c, r, "#008751", "#FFFFFF", "#008751"); return true;
                case "CA":
                    VStripes(c, r, "#E6192E", "#FFFFFF", "#FFFFFF", "#E6192E");
                    using (var leaf = new SKPath())
                    {
                        float cx = r.MidX, cy = r.MidY, s = Math.Min(r.Width, r.Height) * 0.36f;
                        leaf.MoveTo(cx, cy - s * 1.05f);
                        leaf.LineTo(cx + s * 0.22f, cy - s * 0.55f);
                        leaf.LineTo(cx + s * 0.50f, cy - s * 0.65f);
                        leaf.LineTo(cx + s * 0.42f, cy - s * 0.18f);
                        leaf.LineTo(cx + s * 0.85f, cy - s * 0.25f);
                        leaf.LineTo(cx + s * 0.68f, cy + s * 0.05f);
                        leaf.LineTo(cx + s * 0.80f, cy + s * 0.22f);
                        leaf.LineTo(cx + s * 0.30f, cy + s * 0.35f);
                        leaf.LineTo(cx + s * 0.35f, cy + s * 0.58f);
                        leaf.LineTo(cx + s * 0.07f, cy + s * 0.50f);
                        leaf.LineTo(cx + s * 0.07f, cy + s * 0.96f);
                        leaf.LineTo(cx - s * 0.07f, cy + s * 0.96f);
                        leaf.LineTo(cx - s * 0.07f, cy + s * 0.50f);
                        leaf.LineTo(cx - s * 0.35f, cy + s * 0.58f);
                        leaf.LineTo(cx - s * 0.30f, cy + s * 0.35f);
                        leaf.LineTo(cx - s * 0.80f, cy + s * 0.22f);
                        leaf.LineTo(cx - s * 0.68f, cy + s * 0.05f);
                        leaf.LineTo(cx - s * 0.85f, cy - s * 0.25f);
                        leaf.LineTo(cx - s * 0.42f, cy - s * 0.18f);
                        leaf.LineTo(cx - s * 0.50f, cy - s * 0.65f);
                        leaf.LineTo(cx - s * 0.22f, cy - s * 0.55f);
                        leaf.Close();
                        using var lp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#E6192E") };
                        c.DrawPath(leaf, lp);
                    }
                    return true;

                // Nordic Crosses
                case "SE": NordicCross(c, r, "#006AA7", "#FECC00"); return true;
                case "FI": NordicCross(c, r, "#FFFFFF", "#003580"); return true;
                case "DK": NordicCross(c, r, "#C60C30", "#FFFFFF"); return true;
                case "NO": NordicCross(c, r, "#BA0C2F", "#FFFFFF", "#00205B"); return true;
                case "IS": NordicCross(c, r, "#02529C", "#FFFFFF", "#DC1E35"); return true;

                // Switzerland
                case "CH":
                    Fill(c, r, "#D52B1E");
                    using (var wp = new SKPaint { IsAntialias = true, Color = SKColors.White })
                    {
                        float s = Math.Min(r.Width, r.Height);
                        float arm = s * 0.62f;
                        float th = s * 0.20f;
                        c.DrawRect(new SKRect(r.MidX - th / 2, r.MidY - arm / 2, r.MidX + th / 2, r.MidY + arm / 2), wp);
                        c.DrawRect(new SKRect(r.MidX - arm / 2, r.MidY - th / 2, r.MidX + arm / 2, r.MidY + th / 2), wp);
                    }
                    return true;

                // United States
                case "US":
                    HStripes(c, r, "#E11D38", "#FFFFFF", "#E11D38", "#FFFFFF", "#E11D38", "#FFFFFF", "#E11D38", "#FFFFFF", "#E11D38", "#FFFFFF", "#E11D38");
                    Fill(c, new SKRect(r.Left, r.Top, r.Left + r.Width * 0.46f, r.Top + r.Height * 0.55f), "#153278");
                    using (var st = new SKPaint { IsAntialias = true, Color = SKColors.White })
                    {
                        for (int row = 0; row < 3; row++)
                            for (int col = 0; col < 4; col++)
                                c.DrawCircle(r.Left + r.Width * (0.075f + col * 0.102f), r.Top + r.Height * (0.12f + row * 0.15f), 0.95f, st);
                    }
                    return true;

                // United Kingdom
                case "GB":
                    Fill(c, r, "#012169");
                    using (var diagW = new SKPaint { IsAntialias = true, StrokeWidth = r.Width * 0.16f, Color = SKColors.White })
                    {
                        c.DrawLine(r.Left, r.Top, r.Right, r.Bottom, diagW);
                        c.DrawLine(r.Right, r.Top, r.Left, r.Bottom, diagW);
                    }
                    using (var diagR = new SKPaint { IsAntialias = true, StrokeWidth = r.Width * 0.08f, Color = SKColor.Parse("#C8102E") })
                    {
                        c.DrawLine(r.Left, r.Top, r.Right, r.Bottom, diagR);
                        c.DrawLine(r.Right, r.Top, r.Left, r.Bottom, diagR);
                    }
                    using (var cw = new SKPaint { IsAntialias = true, Color = SKColors.White })
                    {
                        float w1 = r.Width * 0.24f;
                        c.DrawRect(new SKRect(r.MidX - w1 / 2, r.Top, r.MidX + w1 / 2, r.Bottom), cw);
                        c.DrawRect(new SKRect(r.Left, r.MidY - w1 / 2, r.Right, r.MidY + w1 / 2), cw);
                    }
                    using (var cr = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#C8102E") })
                    {
                        float w2 = r.Width * 0.14f;
                        c.DrawRect(new SKRect(r.MidX - w2 / 2, r.Top, r.MidX + w2 / 2, r.Bottom), cr);
                        c.DrawRect(new SKRect(r.Left, r.MidY - w2 / 2, r.Right, r.MidY + w2 / 2), cr);
                    }
                    return true;

                // Turkey
                case "TR":
                    Fill(c, r, "#E30A17");
                    using (var wp = new SKPaint { IsAntialias = true, Color = SKColors.White })
                        c.DrawCircle(r.Left + r.Width * 0.42f, r.MidY, r.Width * 0.22f, wp);
                    using (var rp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#E30A17") })
                        c.DrawCircle(r.Left + r.Width * 0.48f, r.MidY, r.Width * 0.175f, rp);
                    DrawStar(c, r.Left + r.Width * 0.68f, r.MidY, r.Width * 0.11f, "#FFFFFF");
                    return true;

                // Japan
                case "JP":
                    Fill(c, r, "#FFFFFF");
                    using (var sun = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#E00A2E") })
                        c.DrawCircle(r.MidX, r.MidY, Math.Min(r.Width, r.Height) * 0.28f, sun);
                    return true;

                // China
                case "CN":
                    Fill(c, r, "#DE2910");
                    DrawStar(c, r.Left + r.Width * 0.28f, r.Top + r.Height * 0.34f, r.Width * 0.15f, "#FFDE00");
                    DrawStar(c, r.Left + r.Width * 0.50f, r.Top + r.Height * 0.22f, r.Width * 0.055f, "#FFDE00");
                    DrawStar(c, r.Left + r.Width * 0.56f, r.Top + r.Height * 0.36f, r.Width * 0.055f, "#FFDE00");
                    DrawStar(c, r.Left + r.Width * 0.50f, r.Top + r.Height * 0.50f, r.Width * 0.055f, "#FFDE00");
                    return true;

                // Hong Kong
                case "HK":
                    Fill(c, r, "#DE2910");
                    DrawStar(c, r.MidX, r.MidY, r.Width * 0.22f, "#FFFFFF");
                    return true;

                // Taiwan
                case "TW":
                    Fill(c, r, "#FE0000");
                    Fill(c, new SKRect(r.Left, r.Top, r.MidX, r.MidY), "#000095");
                    using (var wp = new SKPaint { IsAntialias = true, Color = SKColors.White })
                        c.DrawCircle(r.Left + r.Width * 0.25f, r.Top + r.Height * 0.25f, r.Width * 0.11f, wp);
                    return true;

                // South Korea
                case "KR":
                    Fill(c, r, "#FFFFFF");
                    using (var red = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#CD2E3A") })
                        c.DrawArc(new SKRect(r.MidX - r.Width * 0.22f, r.MidY - r.Width * 0.22f, r.MidX + r.Width * 0.22f, r.MidY + r.Width * 0.22f), 180, 180, true, red);
                    using (var blue = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#0047A0") })
                        c.DrawArc(new SKRect(r.MidX - r.Width * 0.22f, r.MidY - r.Width * 0.22f, r.MidX + r.Width * 0.22f, r.MidY + r.Width * 0.22f), 0, 180, true, blue);
                    return true;

                // Singapore
                case "SG":
                    HStripes(c, r, "#EE2038", "#FFFFFF");
                    using (var wp = new SKPaint { IsAntialias = true, Color = SKColors.White })
                    {
                        float cr = Math.Min(r.Width, r.Height) * 0.16f;
                        float cx = r.Left + r.Width * 0.22f, cy = r.Top + r.Height * 0.26f;
                        c.DrawCircle(cx, cy, cr, wp);
                        using var rp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#EE2038") };
                        c.DrawCircle(cx + cr * 0.38f, cy, cr * 0.84f, rp);
                        // 5 stars circle
                        float sx = cx + cr * 1.45f;
                        for (int k = 0; k < 5; k++)
                        {
                            double a = -Math.PI / 2 + k * 2 * Math.PI / 5;
                            c.DrawCircle(sx + (float)(Math.Cos(a) * cr * 0.62f), cy + (float)(Math.Sin(a) * cr * 0.62f), 0.9f, wp);
                        }
                    }
                    return true;

                // UAE
                case "AE":
                    HStripes(c, r, "#00732F", "#FFFFFF", "#111111");
                    Fill(c, new SKRect(r.Left, r.Top, r.Left + r.Width * 0.28f, r.Bottom), "#FF0000");
                    return true;

                // Saudi Arabia
                case "SA":
                    Fill(c, r, "#006C35");
                    using (var wp = new SKPaint { IsAntialias = true, StrokeWidth = 2f, Color = SKColors.White, StrokeCap = SKStrokeCap.Round })
                    {
                        c.DrawLine(r.Left + r.Width * 0.24f, r.MidY - 2.5f, r.Right - r.Width * 0.24f, r.MidY - 2.5f, wp);
                        c.DrawLine(r.Left + r.Width * 0.28f, r.MidY + 3.5f, r.Right - r.Width * 0.28f, r.MidY + 3.5f, wp);
                    }
                    return true;

                // Brazil
                case "BR":
                    Fill(c, r, "#009C3B");
                    using (var dia = new SKPath())
                    {
                        dia.MoveTo(r.MidX, r.Top + r.Height * 0.16f);
                        dia.LineTo(r.Right - r.Width * 0.14f, r.MidY);
                        dia.LineTo(r.MidX, r.Bottom - r.Height * 0.16f);
                        dia.LineTo(r.Left + r.Width * 0.14f, r.MidY);
                        dia.Close();
                        using var yp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#FFDF00") };
                        c.DrawPath(dia, yp);
                    }
                    using (var bp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#002776") })
                        c.DrawCircle(r.MidX, r.MidY, r.Width * 0.16f, bp);
                    return true;

                // Albania
                case "AL":
                    Fill(c, r, "#E41E20");
                    using (var blk = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#111111") })
                    {
                        c.DrawOval(new SKRect(r.MidX - r.Width * 0.16f, r.MidY - r.Height * 0.20f, r.MidX + r.Width * 0.16f, r.MidY + r.Height * 0.20f), blk);
                        c.DrawCircle(r.MidX - r.Width * 0.10f, r.MidY - r.Height * 0.18f, r.Width * 0.06f, blk);
                        c.DrawCircle(r.MidX + r.Width * 0.10f, r.MidY - r.Height * 0.18f, r.Width * 0.06f, blk);
                    }
                    return true;

                // Czechia
                case "CZ":
                    HStripes(c, r, "#FFFFFF", "#D7141A");
                    using (var tri = new SKPath())
                    {
                        tri.MoveTo(r.Left, r.Top);
                        tri.LineTo(r.MidX, r.MidY);
                        tri.LineTo(r.Left, r.Bottom);
                        tri.Close();
                        using var bp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#11457E") };
                        c.DrawPath(tri, bp);
                    }
                    return true;

                // Greece
                case "GR":
                    HStripes(c, r, "#0D5EAF", "#FFFFFF", "#0D5EAF", "#FFFFFF", "#0D5EAF", "#FFFFFF", "#0D5EAF");
                    Fill(c, new SKRect(r.Left, r.Top, r.MidX, r.MidY), "#0D5EAF");
                    using (var wp = new SKPaint { IsAntialias = true, Color = SKColors.White })
                    {
                        float cx = r.Left + r.Width * 0.25f;
                        float cy = r.Top + r.Height * 0.25f;
                        c.DrawRect(new SKRect(cx - 2f, r.Top, cx + 2f, r.MidY), wp);
                        c.DrawRect(new SKRect(r.Left, cy - 2f, r.MidX, cy + 2f), wp);
                    }
                    return true;

                // Israel
                case "IL":
                    Fill(c, r, "#FFFFFF");
                    Fill(c, new SKRect(r.Left, r.Top + r.Height * 0.12f, r.Right, r.Top + r.Height * 0.26f), "#0038B8");
                    Fill(c, new SKRect(r.Left, r.Bottom - r.Height * 0.26f, r.Right, r.Bottom - r.Height * 0.12f), "#0038B8");
                    DrawStar(c, r.MidX, r.MidY, r.Width * 0.14f, "#0038B8");
                    return true;

                // Australia & New Zealand
                case "AU": case "NZ":
                    Fill(c, r, "#00008B");
                    Fill(c, new SKRect(r.Left, r.Top, r.MidX, r.MidY), "#012169");
                    using (var rCross = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#C8102E") })
                    {
                        c.DrawRect(new SKRect(r.Left + r.Width * 0.21f, r.Top, r.Left + r.Width * 0.29f, r.MidY), rCross);
                        c.DrawRect(new SKRect(r.Left, r.Top + r.Height * 0.21f, r.MidX, r.Top + r.Height * 0.29f), rCross);
                    }
                    DrawStar(c, r.Right - r.Width * 0.24f, r.MidY - r.Height * 0.14f, r.Width * 0.08f, code == "NZ" ? "#FF3B30" : "#FFFFFF");
                    DrawStar(c, r.Right - r.Width * 0.24f, r.Bottom - r.Height * 0.24f, r.Width * 0.08f, code == "NZ" ? "#FF3B30" : "#FFFFFF");
                    return true;

                // Vietnam
                case "VN":
                    Fill(c, r, "#DA251D");
                    DrawStar(c, r.MidX, r.MidY, r.Width * 0.23f, "#FFFF00");
                    return true;

                // Pakistan
                case "PK":
                    Fill(c, r, "#01411C");
                    Fill(c, new SKRect(r.Left, r.Top, r.Left + r.Width * 0.26f, r.Bottom), "#FFFFFF");
                    using (var wp = new SKPaint { IsAntialias = true, Color = SKColors.White })
                        c.DrawCircle(r.MidX + r.Width * 0.10f, r.MidY, r.Width * 0.18f, wp);
                    using (var gp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#01411C") })
                        c.DrawCircle(r.MidX + r.Width * 0.15f, r.MidY - r.Height * 0.04f, r.Width * 0.15f, gp);
                    return true;

                // Bangladesh
                case "BD":
                    Fill(c, r, "#006A4E");
                    using (var rp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#F42A41") })
                        c.DrawCircle(r.MidX - r.Width * 0.04f, r.MidY, r.Width * 0.22f, rp);
                    return true;

                // Georgia
                case "GE":
                    Fill(c, r, "#FFFFFF");
                    using (var rp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#FF0000") })
                    {
                        float cw = r.Width * 0.18f;
                        c.DrawRect(new SKRect(r.MidX - cw / 2, r.Top, r.MidX + cw / 2, r.Bottom), rp);
                        c.DrawRect(new SKRect(r.Left, r.MidY - cw / 2, r.Right, r.MidY + cw / 2), rp);
                    }
                    return true;

                // Qatar & Bahrain
                case "QA":
                    Fill(c, r, "#8A1538");
                    Fill(c, new SKRect(r.Left, r.Top, r.Left + r.Width * 0.30f, r.Bottom), "#FFFFFF");
                    return true;
                case "BH":
                    Fill(c, r, "#CE1126");
                    Fill(c, new SKRect(r.Left, r.Top, r.Left + r.Width * 0.30f, r.Bottom), "#FFFFFF");
                    return true;

                // South Africa
                case "ZA":
                    HStripes(c, r, "#E03C31", "#007749", "#001489");
                    return true;

                // Kazakhstan
                case "KZ":
                    Fill(c, r, "#00AFCA");
                    using (var yp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#FEC50C") })
                        c.DrawCircle(r.MidX, r.MidY, r.Width * 0.17f, yp);
                    return true;

                // Morocco
                case "MA":
                    Fill(c, r, "#C1272D");
                    DrawStar(c, r.MidX, r.MidY, r.Width * 0.20f, "#006233");
                    return true;

                default:
                    return false;
            }
        }

        private static void DrawIsoFallbackBadge(SKCanvas c, SKRect r, string code)
        {
            using var bg = new SKPaint { IsAntialias = true };
            bg.Shader = SKShader.CreateLinearGradient(
                new SKPoint(r.Left, r.Top),
                new SKPoint(r.Right, r.Bottom),
                [SKColor.Parse("#1E3A5F"), SKColor.Parse("#0F1E36")],
                SKShaderTileMode.Clamp);
            c.DrawRect(r, bg);

            using var font = new SKFont(SKTypeface.Default, r.Width * 0.38f) { Embolden = true };
            using var tp = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#E2F2FF") };
            var text = code.Length > 2 ? code[..2] : code;
            var w = font.MeasureText(text);
            c.DrawText(text, r.MidX - w / 2f, r.MidY + font.Size * 0.35f, font, tp);
        }

        private static void DrawGlowingGlobe(SKCanvas c, SKRect r)
        {
            // Deep oceanic glass backdrop
            using var bg = new SKPaint { IsAntialias = true };
            bg.Shader = SKShader.CreateRadialGradient(
                new SKPoint(r.MidX - r.Width * 0.15f, r.MidY - r.Height * 0.18f),
                r.Width * 0.72f,
                [SKColor.Parse("#3838BDF8"), SKColor.Parse("#160E2A4A")],
                SKShaderTileMode.Clamp);
            c.DrawRect(r, bg);

            float rad = Math.Min(r.Width, r.Height) * 0.36f;
            using var stroke = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.45f,
                Color = SKColor.Parse("#38BDF8")
            };
            // Outer globe circle
            c.DrawCircle(r.MidX, r.MidY, rad, stroke);
            // Meridian ellipse
            c.DrawOval(new SKRect(r.MidX - rad * 0.48f, r.MidY - rad, r.MidX + rad * 0.48f, r.MidY + rad), stroke);
            // Equator + parallels
            c.DrawLine(r.MidX - rad, r.MidY, r.MidX + rad, r.MidY, stroke);
            stroke.StrokeWidth = 1.0f;
            stroke.Color = SKColor.Parse("#9938BDF8");
            c.DrawLine(r.MidX - rad * 0.82f, r.MidY - rad * 0.48f, r.MidX + rad * 0.82f, r.MidY - rad * 0.48f, stroke);
            c.DrawLine(r.MidX - rad * 0.82f, r.MidY + rad * 0.48f, r.MidX + rad * 0.82f, r.MidY + rad * 0.48f, stroke);
        }
    }
}
