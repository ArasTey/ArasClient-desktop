using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;

namespace ArasClient.Desktop.Motion;

/// <summary>
/// One UI-thread-owned scalar channel. The root's next-frame callback is non-cancellable in
/// Avalonia 12.1.6, so each active attachment owns an independently cancellable weak frame ticket.
/// No idle timer or completion callback can mutate the application's actual state.
/// </summary>
internal sealed class ArasMotionTrack : IDisposable
{
    private readonly Control _owner;
    private readonly Action<double> _apply;
    private readonly Action _tick;
    private ArasFrameLease? _lease;
    private ArasSpring _spring;
    private TopLevel? _root;
    private long _last;
    private bool _disposed;
    public double Value => _spring.Value;
    public double Target => _spring.Target;
    public bool IsRunning => _spring.IsRunning;

    public ArasMotionTrack(Control owner, double initial, Action<double> apply)
    {
        _owner = owner;
        _apply = apply;
        _spring = new(initial);
        var weak = new WeakReference<ArasMotionTrack>(this);
        _tick = () => { if (weak.TryGetTarget(out var track)) track.Frame(); };
    }

    public void To(double target, MotionSpec spec)
    {
        if (_disposed) return;
        if (!ArasMotionPreferences.CanAnimate(_owner) || spec.Milliseconds <= 0) { Snap(target); return; }
        if (target == Target) return;
        var before = Value;
        SampleNow();
        _spring.To(target, spec);
        if (before != Value) _apply(Value);
        if (_spring.IsRunning) Schedule(); else StopWatching();
    }

    // Explicit Snap also reapplies equal values: useful after a layout/visual has been rebound.
    public void Snap(double value)
    {
        if (_disposed) return;
        _spring.Snap(value);
        StopWatching();
        _apply(value);
    }

    private void SampleNow()
    {
        var now = Stopwatch.GetTimestamp();
        if (_spring.IsRunning) _spring.Step(Stopwatch.GetElapsedTime(_last, now).TotalSeconds);
        _last = now;
    }

    private void Schedule()
    {
        if (_disposed || !IsRunning) return;
        if (_root is null)
        {
            _root = TopLevel.GetTopLevel(_owner);
            if (_root is null) { Snap(Target); return; }
            _lease = new ArasFrameLease(_tick);
            _root.PropertyChanged += OnRootChanged;
            _owner.DetachedFromVisualTree += OnDetached;
            ArasMotionPreferences.Changed += OnPreferenceChanged;
        }
        if (_lease is { } lease && lease.TryQueue()) _root.RequestAnimationFrame(lease.Deliver);
    }

    private void Frame()
    {
        if (_disposed || !IsRunning) return;
        if (!ArasMotionPreferences.CanAnimate(_owner)) { Snap(Target); return; }
        var before = Value;
        SampleNow();
        if (!IsRunning) StopWatching();
        if (Value != before) _apply(Value);
        if (IsRunning) Schedule();
    }

    private void OnRootChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if ((e.Property == Visual.IsVisibleProperty || e.Property == Window.WindowStateProperty) &&
            (_root?.IsVisible == false || _root is Window { WindowState: WindowState.Minimized }))
            Snap(Target);
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Snap(Target);
    private void OnPreferenceChanged()
    {
        if (ArasMotionPreferences.IsReduced(_owner)) Snap(Target);
    }

    private void StopWatching()
    {
        if (_root is null) return;
        _lease?.Cancel();
        _lease = null;
        _root.PropertyChanged -= OnRootChanged;
        _owner.DetachedFromVisualTree -= OnDetached;
        ArasMotionPreferences.Changed -= OnPreferenceChanged;
        _root = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _spring.Snap(Target);
        StopWatching();
    }
}
