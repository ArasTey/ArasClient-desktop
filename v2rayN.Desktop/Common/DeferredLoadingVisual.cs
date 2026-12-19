using System.Diagnostics;
using Avalonia.VisualTree;

namespace ArasClient.Desktop.Common;

/// <summary>
/// Owns at most one *one-shot* wake-up while this surface is visible and an actual read is pending.
/// Re-evaluates live data at delivery (instead of publishing a delayed, stale Boolean).
/// </summary>
internal sealed class DeferredLoadingVisual
{
    private readonly Control _owner;
    private readonly Control _placeholder;
    private readonly Func<LocalFetchState> _read;
    private readonly List<Visual> _visibilityChain = [];
    private DispatcherTimer? _wake;
    private TopLevel? _top;

    internal DeferredLoadingVisual(Control owner, Control placeholder, Func<LocalFetchState> read)
    {
        _owner = owner;
        _placeholder = placeholder;
        _read = read;
        _owner.AttachedToVisualTree += (_, _) => Attach();
        _owner.DetachedFromVisualTree += (_, _) => Detach();
    }

    private void Attach()
    {
        _top = TopLevel.GetTopLevel(_owner);
        _visibilityChain.Add(_owner);
        _visibilityChain.AddRange(_owner.GetVisualAncestors());
        foreach (var visual in _visibilityChain) visual.PropertyChanged += VisibilityChanged;
        Refresh();
    }

    private void Detach()
    {
        foreach (var visual in _visibilityChain) visual.PropertyChanged -= VisibilityChanged;
        _visibilityChain.Clear();
        _top = null;
        Refresh();
    }

    private void VisibilityChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == Visual.IsVisibleProperty || change.Property == Window.WindowStateProperty)
            Refresh();
    }

    internal void Refresh()
    {
        _wake?.Stop();
        var state = _read();
        var visible = _top is { IsVisible: true } && _top is not Window { WindowState: WindowState.Minimized }
            && _owner.IsEffectivelyVisible;
        var elapsed = state.NeedsPlaceholder ? Stopwatch.GetElapsedTime(state.StartedAt).TotalMilliseconds : 0;
        var next = AdaptiveLoading.Decide(state.NeedsPlaceholder, visible, elapsed);
        _placeholder.IsVisible = next.Show;
        if (next.WakeAfterMilliseconds <= 0) return;
        if (_wake is null)
        {
            _wake = new DispatcherTimer(DispatcherPriority.Background);
            _wake.Tick += (_, _) => Refresh();
        }
        _wake.Interval = TimeSpan.FromMilliseconds(Math.Max(1, next.WakeAfterMilliseconds));
        _wake.Start();
    }
}
