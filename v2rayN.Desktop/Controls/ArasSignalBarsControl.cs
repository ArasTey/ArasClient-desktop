using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace ArasClient.Desktop.Controls;

/// <summary>
/// Refined SkiaSharp 4-bar ascending signal strength indicator with semantically accurate latency colors:
/// Green (excellent <=200ms), Yellow (moderate <=450ms), Red (poor >450ms), Gray (timeout/unavailable).
/// </summary>
public class ArasSignalBarsControl : Control
{
    public static readonly StyledProperty<int> DelayProperty =
        AvaloniaProperty.Register<ArasSignalBarsControl, int>(nameof(Delay), 0);

    public int Delay
    {
        get => GetValue(DelayProperty);
        set => SetValue(DelayProperty, value);
    }

    static ArasSignalBarsControl()
    {
        AffectsRender<ArasSignalBarsControl>(DelayProperty);
    }

    public ArasSignalBarsControl()
    {
        Width = 16;
        Height = 13;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width <= 1 || Bounds.Height <= 1) return;
        context.Custom(new SignalDrawOp(new Rect(0, 0, Bounds.Width, Bounds.Height), Delay));
    }

    private sealed class SignalDrawOp : ICustomDrawOperation
    {
        private readonly Rect _bounds;
        private readonly int _delay;

        public SignalDrawOp(Rect bounds, int delay)
        {
            _bounds = bounds;
            _delay = delay;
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

            int litBars;
            SKColor activeColor;
            if (_delay <= 0)
            {
                // Timeout (< 0) or Unavailable (0) -> Neutral Cool Gray
                litBars = _delay < 0 ? 1 : 0;
                activeColor = SKColor.Parse("#94A3B8");
            }
            else if (_delay <= 200)
            {
                // Excellent -> Crisp Emerald Green
                litBars = 4;
                activeColor = SKColor.Parse("#22C55E");
            }
            else if (_delay <= 450)
            {
                // Moderate -> Balanced Amber Yellow
                litBars = 3;
                activeColor = SKColor.Parse("#EAB308");
            }
            else
            {
                // Poor -> Clear Coral Red
                litBars = 2;
                activeColor = SKColor.Parse("#EF4444");
            }

            var dimColor = new SKColor(255, 255, 255, 44);
            const int bars = 4;
            float gap = 1.7f;
            float barW = (w - gap * (bars - 1)) / bars;
            float[] heights = [0.35f, 0.55f, 0.77f, 1.0f];

            // Subtle controlled bloom for active semantic bars (no blur on gray timeout)
            using var glowPaint = _delay > 0
                ? new SKPaint
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Fill,
                    Color = activeColor.WithAlpha(95),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.5f)
                }
                : null;
            using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };

            for (int i = 0; i < bars; i++)
            {
                float bh = h * heights[i];
                float x = i * (barW + gap);
                float y = h - bh;
                var rr = new SKRect(x, y, x + barW, h);
                if (i < litBars)
                {
                    if (glowPaint is not null)
                        c.DrawRoundRect(rr, barW * 0.45f, barW * 0.45f, glowPaint);
                    paint.Color = activeColor;
                }
                else
                {
                    paint.Color = dimColor;
                }
                c.DrawRoundRect(rr, barW * 0.45f, barW * 0.45f, paint);
            }
        }
    }
}
