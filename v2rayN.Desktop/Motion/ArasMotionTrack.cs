using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;

namespace ArasClient.Desktop.Motion;

/// <summary>
/// A scalar channel with exact, velocity-preserving retargeting. Sibling channels on the same
/// visual share a presentation ticket and lifecycle subscriptions, but not their spring state.
/// </summary>
internal sealed class ArasMotionTrack : IDisposable
{
    private readonly Control _owner;
    private readonly Action<double> _apply;
    private ArasSpring _spring;
    private FrameBatch? _batch;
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
    }

    public void To(double target, MotionSpec spec)
    {
        if (_disposed) return;
        var root = _batch?.Root ?? TopLevel.GetTopLevel(_owner);
        if (root is null || spec.Milliseconds <= 0 || !ArasMotionPreferences.CanAnimate(_owner, root))
        { Snap(target); return; }
        if (target == Target) return;

        var before = Value;
        Sample(Stopwatch.GetTimestamp());
        _spring.To(target, spec);
        if (before != Value) _apply(Value);
        if (_disposed || !IsRunning) { StopWatching(); return; }

        // Painting can synchronously hide, detach, or reparent the control. Recheck the
        // root before acquiring a new ticket; an existing batch is already watching it.
        if (_batch is null)
        {
            if (TopLevel.GetTopLevel(_owner) != root || !ArasMotionPreferences.CanAnimate(_owner, root))
            { Snap(Target); return; }
            _batch = FrameBatch.For(_owner);
            _batch.Add(this, root);
        }
    }

    public void Snap(double value)
    {
        if (_disposed) return;
        _spring.Snap(value);
        StopWatching();
        _apply(value);
    }

    private void Sample(long now)
    {
        if (IsRunning)
        {
            // A sibling paint can retarget this track after FrameBatch sampled its
            // shared timestamp. Do not double-count the elapsed interval next frame.
            if (now <= _last) return;
            _spring.Step(Stopwatch.GetElapsedTime(_last, now).TotalSeconds);
        }
        _last = now;
    }

    private void Frame(long now)
    {
        if (_disposed || !IsRunning) return;
        var before = Value;
        Sample(now);
        if (!IsRunning) StopWatching();
        if (Value != before) _apply(Value);
    }

    private void StopWatching()
    {
        var batch = _batch;
        _batch = null;
        batch?.Remove(this);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _spring.Snap(Target);
        StopWatching();
    }

    private sealed class FrameBatch
    {
        private static readonly ConditionalWeakTable<Control, FrameBatch> Batches = new();
        private readonly Control _owner;
        private readonly List<ArasMotionTrack?> _active = new(3);
        private readonly Action _tick;
        private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _onRootChanged;
        private readonly EventHandler<VisualTreeAttachmentEventArgs> _onDetached;
        private readonly Action _onPreferenceChanged;
        private ArasFrameLease? _lease;
        private int _presenting;
        private int _count;
        private bool _compact;

        internal TopLevel? Root { get; private set; }

        private FrameBatch(Control owner)
        {
            _owner = owner;
            _tick = Present;
            _onRootChanged = RootChanged;
            _onDetached = Detached;
            _onPreferenceChanged = PreferenceChanged;
        }

        internal static FrameBatch For(Control owner) => Batches.GetValue(owner, static control => new(control));

        internal void Add(ArasMotionTrack track, TopLevel root)
        {
            _active.Add(track);
            _count++;
            if (Root is null)
            {
                Root = root;
                _lease = new ArasFrameLease(_tick);
                root.PropertyChanged += _onRootChanged;
                _owner.DetachedFromVisualTree += _onDetached;
                ArasMotionPreferences.Changed += _onPreferenceChanged;
            }
            if (_presenting == 0) Queue();
        }

        internal void Remove(ArasMotionTrack track)
        {
            var index = _active.IndexOf(track);
            if (index < 0) return;
            _count--;
            if (_presenting == 0)
            {
                _active.RemoveAt(index);
                if (_count == 0) ReleaseRoot();
            }
            else
            {
                // Presentation can synchronously dispose/retarget this or another track.
                // Keep frame indices stable and let new registrations join the next frame.
                _active[index] = null;
                _compact = true;
                if (_count == 0) ReleaseRoot();
            }
        }

        private void Queue()
        {
            if (Root is not { } root || _lease is not { } lease || !lease.TryQueue()) return;
            try { root.RequestAnimationFrame(lease.Deliver); }
            catch { Abandon(); throw; }
        }

        private void Present()
        {
            if (Root is not { } root) return;
            Dispatch(settle: !ArasMotionPreferences.CanAnimate(_owner, root));
        }

        private void RootChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (ReferenceEquals(sender, Root) &&
                (e.Property == Visual.IsVisibleProperty || e.Property == Window.WindowStateProperty) &&
                (Root?.IsVisible == false || Root is Window { WindowState: WindowState.Minimized }))
                Dispatch(settle: true);
        }

        private void Detached(object? sender, VisualTreeAttachmentEventArgs e) => Dispatch(settle: true);
        private void PreferenceChanged()
        {
            if (ArasMotionPreferences.IsReduced(_owner)) Dispatch(settle: true);
        }

        private void Dispatch(bool settle)
        {
            var now = Stopwatch.GetTimestamp();
            var length = _active.Count;
            _presenting++;
            try
            {
                for (int i = 0; i < length; i++)
                    if (_active[i] is { } track)
                    {
                        if (settle) track.Snap(track.Target);
                        else track.Frame(now);
                    }
            }
            catch { Abandon(); throw; }
            finally
            {
                if (--_presenting == 0)
                {
                    if (_compact) { _active.RemoveAll(static track => track is null); _compact = false; }
                    if (_count == 0) ReleaseRoot();
                    else Queue();
                }
            }
        }

        private void Abandon()
        {
            // Do not leave a live root subscription or keep scheduling a broken paint
            // callback if the native queue or a subscriber throws.
            for (int i = 0; i < _active.Count; i++)
                if (_active[i] is { } track)
                {
                    track._spring.Snap(track.Target);
                    track._batch = null;
                    _active[i] = null;
                }
            _count = 0;
            if (_presenting == 0) _active.Clear();
            else _compact = true;
            ReleaseRoot();
        }

        private void ReleaseRoot()
        {
            if (Root is not { } root) return;
            // A render queue can hold this canceled delegate indefinitely. Cancel also
            // drops its callback so it cannot retain the batch, tracks, or controls.
            _lease?.Cancel();
            _lease = null;
            root.PropertyChanged -= _onRootChanged;
            _owner.DetachedFromVisualTree -= _onDetached;
            ArasMotionPreferences.Changed -= _onPreferenceChanged;
            Root = null;
        }
    }
}
