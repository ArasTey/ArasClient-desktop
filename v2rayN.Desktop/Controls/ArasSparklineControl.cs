using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace ArasClient.Desktop.Controls;

/// <summary>
/// Ultra-smooth SkiaSharp cubic-Bezier mini sparkline wave chart for iOS-style live traffic cards.
/// </summary>
public sealed class ArasSparklineControl : Control
{
    public static readonly StyledProperty<Color> StrokeColorProperty =
        AvaloniaProperty.Register<ArasSparklineControl, Color>(nameof(StrokeColor), Color.Parse("#38BDF8"));

    public Color StrokeColor
    {
        get => GetValue(StrokeColorProperty);
        set => SetValue(StrokeColorProperty, value);
    }

    private const int MaxSamples = 20;
    private readonly float[] _samples = new float[MaxSamples];
    private double _phase;

    public ArasSparklineControl()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        // True flat 0-traffic baseline (zero fake idle wave)
        for (var i = 0; i < MaxSamples; i++)
        {
            _samples[i] = 0.03f;
        }
    }

    public void PushSpeed(double bytesPerSec)
    {
        _phase += 0.45;
        // Map bytes/s smoothly into [0.12 .. 0.92] with log curve so both KB/s and MB/s animate gracefully
        float norm;
        if (bytesPerSec <= 1.0)
        {
            norm = 0.03f;
        }
        else
        {
            var logVal = Math.Log10(bytesPerSec + 10.0) - 1.0; // ~1 for 100B, ~3 for 10KB, ~6 for 10MB
            norm = (float)Math.Clamp(0.18 + (logVal / 6.8) * 0.74, 0.18, 0.92);
        }

        for (var i = 0; i < MaxSamples - 1; i++)
        {
            _samples[i] = _samples[i + 1];
        }
        _samples[MaxSamples - 1] = norm;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width <= 2 || Bounds.Height <= 2) return;

        var copy = new float[MaxSamples];
        Array.Copy(_samples, copy, MaxSamples);
        var c = StrokeColor;
        var skColor = new SKColor(c.R, c.G, c.B, 255);
        context.Custom(new SparklineDrawOp(new Rect(0, 0, Bounds.Width, Bounds.Height), copy, skColor));
    }

    private sealed class SparklineDrawOp(Rect bounds, float[] samples, SKColor strokeColor) : ICustomDrawOperation
    {
        public Rect Bounds { get; } = bounds;
        public void Dispose() { }
        public bool HitTest(Point p) => false;
        public bool Equals(ICustomDrawOperation? other) => false;

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null) return;
            using var lease = leaseFeature.Lease();
            var canvas = lease.SkCanvas;

            var w = (float)Bounds.Width;
            var h = (float)Bounds.Height;
            if (w <= 2 || h <= 2 || samples.Length < 2) return;

            var stepX = w / (samples.Length - 1);
            var pts = new SKPoint[samples.Length];
            for (var i = 0; i < samples.Length; i++)
            {
                var x = i * stepX;
                var y = h - (samples[i] * (h - 6f)) - 2f;
                pts[i] = new SKPoint(x, y);
            }

            using var linePath = new SKPath();
            linePath.MoveTo(pts[0]);
            for (var i = 0; i < pts.Length - 1; i++)
            {
                var p0 = pts[i];
                var p1 = pts[i + 1];
                var midX = (p0.X + p1.X) * 0.5f;
                linePath.CubicTo(midX, p0.Y, midX, p1.Y, p1.X, p1.Y);
            }

            using var areaPath = new SKPath(linePath);
            areaPath.LineTo(w, h);
            areaPath.LineTo(0, h);
            areaPath.Close();

            // Soft translucent vertical gradient fill
            using (var fillPaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Fill,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(0, 0),
                    new SKPoint(0, h),
                    [strokeColor.WithAlpha(92), strokeColor.WithAlpha(24), strokeColor.WithAlpha(0)],
                    [0f, 0.65f, 1f],
                    SKShaderTileMode.Clamp)
            })
            {
                canvas.DrawPath(areaPath, fillPaint);
            }

            // Crisp luminous top wave stroke
            using (var strokePaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.65f,
                StrokeCap = SKStrokeCap.Round,
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(0, 0),
                    new SKPoint(w, 0),
                    [strokeColor.WithAlpha(50), strokeColor.WithAlpha(220), strokeColor.WithAlpha(255)],
                    [0f, 0.55f, 1f],
                    SKShaderTileMode.Clamp)
            })
            {
                canvas.DrawPath(linePath, strokePaint);
            }
        }
    }
}
