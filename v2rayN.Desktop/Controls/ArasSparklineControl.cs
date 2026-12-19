using ArasClient.Desktop.Motion;
using Avalonia.Media;

namespace ArasClient.Desktop.Controls;

/// <summary>Measured traffic history, newest at right. Geometry changes only for observations or resize.</summary>
public sealed class ArasSparklineControl : Control
{
    public static readonly StyledProperty<Color> StrokeColorProperty =
        AvaloniaProperty.Register<ArasSparklineControl, Color>(nameof(StrokeColor), Color.FromRgb(56, 189, 248));

    public Color StrokeColor
    {
        get => GetValue(StrokeColorProperty);
        set => SetValue(StrokeColorProperty, value);
    }

    private const int VisibleSamples = 20;
    // Three extra observations can scroll off the left edge when interrupted.
    private const int Capacity = VisibleSamples + 3;
    private readonly double[] _samples = new double[Capacity];
    private readonly ArasMotionTrack _scroll;
    private int _next, _constantRun = Capacity;
    private double _sequence;
    private double _last;
    private bool _dirty = true;
    private Size _size;
    private StreamGeometry? _line, _area;
    private Color? _ink;
    private IPen? _pen;
    private IBrush? _fill;

    static ArasSparklineControl() => AffectsRender<ArasSparklineControl>(StrokeColorProperty);

    public ArasSparklineControl()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        _scroll = new ArasMotionTrack(this, 0, _ => { if (IsEffectivelyVisible) InvalidateVisual(); });
    }

    // The data stays in original bytes/second. Only the plot uses a fixed logarithmic
    // scale with a soft high-rate shoulder. One spike never rescales previous samples.
    internal static double PlotFraction(double bytesPerSecond)
    {
        if (!double.IsFinite(bytesPerSecond) || bytesPerSecond <= 0) return 0;
        double decades = Math.Log10(1 + bytesPerSecond / 1024d);
        return decades <= 6 ? 0.85 * decades / 6 : 1 - 0.15 / (1 + decades - 6);
    }

    public void PushSpeed(double bytesPerSecond)
    {
        if (!double.IsFinite(bytesPerSecond) || bytesPerSecond < 0) return;
        if (bytesPerSecond == _last && _constantRun >= Capacity) return;
        _constantRun = bytesPerSecond == _last ? _constantRun + 1 : 1;
        _samples[_next] = bytesPerSecond;
        _next = (_next + 1) % Capacity;
        _last = bytesPerSecond;
        _sequence++;
        _dirty = true;
        // Never create a backlog during a burst or while returning from the tray.
        // Only the age/position of the history is interpolated, never a rate.
        if (_sequence - _scroll.Value > Capacity - VisibleSamples)
            _scroll.Snap(_sequence);
        else
            _scroll.To(_sequence, ArasMotionTokens.Selection);
        if (IsEffectivelyVisible) InvalidateVisual();
    }

    public void ResetHistory()
    {
        Array.Clear(_samples);
        _next = 0;
        _constantRun = Capacity;
        _last = _sequence = 0;
        _dirty = true;
        _scroll.Snap(0);
        if (IsEffectivelyVisible) InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var size = Bounds.Size;
        if (size.Width <= 3 || size.Height <= 4 || !double.IsFinite(size.Width) || !double.IsFinite(size.Height))
            return;

        if (_dirty || size != _size)
            RebuildHistory(size);
        var ink = StrokeColor;
        if (_ink != ink)
            RebuildInk(ink);

        var offset = Math.Clamp(_sequence - _scroll.Value, 0, Capacity - VisibleSamples) * size.Width / (VisibleSamples - 1);
        using (context.PushTransform(Matrix.CreateTranslation(offset, 0)))
        {
            context.DrawGeometry(_fill, null, _area!);
            context.DrawGeometry(null, _pen, _line!);
        }
    }

    private void RebuildHistory(Size size)
    {
        var line = new StreamGeometry();
        var area = new StreamGeometry();
        using (var stroke = line.Open())
        using (var fill = area.Open())
        {
            var w = size.Width;
            var h = size.Height;
            var step = w / (VisibleSamples - 1);
            var firstX = -(Capacity - VisibleSamples) * step;
            var previous = new Point(firstX, YAt(0));
            stroke.BeginFigure(previous, false);
            fill.BeginFigure(previous, true);
            for (var i = 1; i < Capacity; i++)
            {
                var next = new Point(firstX + i * step, YAt(i));
                var middleX = (previous.X + next.X) * 0.5;
                var c1 = new Point(middleX, previous.Y);
                var c2 = new Point(middleX, next.Y);
                stroke.CubicBezierTo(c1, c2, next);
                fill.CubicBezierTo(c1, c2, next);
                previous = next;
            }
            stroke.EndFigure(false);
            fill.LineTo(new Point(w, h));
            fill.LineTo(new Point(firstX, h));
            fill.EndFigure(true);
            double YAt(int i) => h - 1.5 - PlotFraction(_samples[(_next + i) % Capacity]) * (h - 3);
        }
        _line = line;
        _area = area;
        _size = size;
        _dirty = false;
    }

    private void RebuildInk(Color color)
    {
        _ink = color;
        _pen = new Pen(new SolidColorBrush(color), 1.55);
        _fill = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb((byte)(color.A * .28), color.R, color.G, color.B), 0),
                new GradientStop(Color.FromArgb((byte)(color.A * .08), color.R, color.G, color.B), .68),
                new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1)
            }
        };
    }
}
