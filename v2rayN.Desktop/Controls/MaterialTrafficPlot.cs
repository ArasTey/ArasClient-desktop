using System.Diagnostics;
using Avalonia.Media.Immutable;
namespace ArasClient.Desktop.Controls;

/// <summary>Two real, timestamped byte/s series sharing a fixed log scale and time axis.
/// No poll, clock, GPU effect, or animation loop. The view supplies observed values.</summary>
public sealed class MaterialTrafficPlot : Control
{
    public static readonly StyledProperty<Color> DownloadColorProperty =
        AvaloniaProperty.Register<MaterialTrafficPlot, Color>(nameof(DownloadColor));
    public static readonly StyledProperty<Color> UploadColorProperty =
        AvaloniaProperty.Register<MaterialTrafficPlot, Color>(nameof(UploadColor));
    public Color DownloadColor { get => GetValue(DownloadColorProperty); set => SetValue(DownloadColorProperty, value); }
    public Color UploadColor { get => GetValue(UploadColorProperty); set => SetValue(UploadColorProperty, value); }

    private readonly record struct Sample(double Time, long Download, long Upload);
    private const int Capacity = 120;
    private const double Seconds = 45;
    private readonly Sample[] _samples = new Sample[Capacity];
    private int _next, _count;
    private bool _dirty = true, _allZero = true;
    private Size _size;
    private StreamGeometry? _downloadLine, _uploadLine;
    private (Color Down, Color Up)? _lastInk;
    private IPen? _downInk, _upInk;

    static MaterialTrafficPlot() => AffectsRender<MaterialTrafficPlot>(DownloadColorProperty, UploadColorProperty);
    public MaterialTrafficPlot() { ClipToBounds = true; IsHitTestVisible = false; }

    public void Reset()
    {
        _next = _count = 0;
        _dirty = _allZero = true;
        if (IsEffectivelyVisible) InvalidateVisual();
    }

    public void Observe(long down, long up)
    {
        var now = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        var first = (_next - _count + Capacity) % Capacity;
        while (_count > 0 && now - _samples[first].Time > Seconds)
        {
            first = (first + 1) % Capacity;
            _count--;
        }
        bool zero = down == 0 && up == 0;
        if (_count == 0) { _dirty |= !_allZero; _allZero = true; }
        if (zero && _allZero)
        {
            // A lone zero baseline can be drawn directly, no geometry allocation per idle tick.
            _samples[0] = new(now, 0, 0); _next = _count = 1;
            if (_dirty && IsEffectivelyVisible) InvalidateVisual();
            return;
        }
        _samples[_next] = new(now, Math.Max(0, down), Math.Max(0, up));
        _next = (_next + 1) % Capacity;
        _count = Math.Min(_count + 1, Capacity);
        _allZero = false;
        if (zero)
        {
            _allZero = true;
            for (int i = 0; i < _count; i++)
            {
                var p = _samples[(_next - 1 - i + Capacity) % Capacity];
                if (p.Download != 0 || p.Upload != 0) { _allZero = false; break; }
            }
        }
        _dirty = true;
        if (IsEffectivelyVisible) InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var size = Bounds.Size;
        if (size.Width < 5 || size.Height < 9 || !double.IsFinite(size.Width) || !double.IsFinite(size.Height)) return;
        var ink = (DownloadColor, UploadColor);
        if (_lastInk != ink)
        {
            _downInk = new Pen(new ImmutableSolidColorBrush(ink.DownloadColor), 2.8);
            _upInk = new Pen(new ImmutableSolidColorBrush(ink.UploadColor), 2.8);
            _lastInk = ink;
        }
        if (_allZero)
        {
            _dirty = false;
            context.DrawLine(_downInk!, new(0,size.Height - 12), new(size.Width,size.Height - 12));
            context.DrawLine(_upInk!, new(0,size.Height - 4), new(size.Width,size.Height - 4));
            return;
        }
        if (_dirty || size != _size)
        {
            _downloadLine = Trace(true, size); _uploadLine = Trace(false, size);
            _size = size; _dirty = false;
        }
        context.DrawGeometry(null, _downInk, _downloadLine!);
        context.DrawGeometry(null, _upInk, _uploadLine!);
    }

    private StreamGeometry Trace(bool down, Size size)
    {
        var g = new StreamGeometry();
        using var stroke = g.Open();
        int first = (_next - _count + Capacity) % Capacity;
        double end = _samples[(_next - 1 + Capacity) % Capacity].Time;
        double baseline = size.Height - (down ? 12 : 4), amplitude = Math.Max(0, size.Height - 16);
        Point prev = default;
        for (int i = 0; i < _count; i++)
        {
            var sample = _samples[(first + i) % Capacity];
            var x = size.Width * Math.Clamp(1 - (end - sample.Time) / Seconds, 0, 1);
            var y = baseline - amplitude * ArasSparklineControl.PlotFraction(down ? sample.Download : sample.Upload);
            var p = new Point(x,y);
            if (i == 0)
            {
                stroke.BeginFigure(p,false);
                if (_count == 1) stroke.LineTo(new Point(Math.Max(0,x - 2),y));
            }
            else
            {
                // Horizontal end tangents. Each cubic stays within the observed endpoint envelope.
                double mid = (prev.X + x) * .5;
                stroke.CubicBezierTo(new(mid,prev.Y),new(mid,y),p);
            }
            prev = p;
        }
        stroke.EndFigure(false);
        return g;
    }
}
