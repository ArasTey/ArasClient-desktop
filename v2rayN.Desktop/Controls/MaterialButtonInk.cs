using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia.Controls.Primitives;
using ArasClient.Desktop.Motion;

namespace ArasClient.Desktop.Controls;

/// <summary>A non-interactive, transient state layer for Material action buttons. This does
/// not replace their native templates, click recognizers, focus adorners, or commands.</summary>
public sealed class MaterialButtonInk : AvaloniaObject
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<MaterialButtonInk, Button, bool>("Enabled", false);
    public static bool GetEnabled(Button element) => element.GetValue(EnabledProperty);
    public static void SetEnabled(Button element, bool value) => element.SetValue(EnabledProperty, value);

    private static readonly ConditionalWeakTable<Button, Wave> Visible = new();
    static MaterialButtonInk()
    {
        EnabledProperty.Changed.AddClassHandler<Button>((button, change) =>
        {
            button.RemoveHandler(InputElement.PointerPressedEvent, OnPress);
            button.DetachedFromVisualTree -= OnDetach;
            Stop(button);
            if (!GetEnabled(button)) return;
            button.AddHandler(InputElement.PointerPressedEvent, OnPress, RoutingStrategies.Tunnel, handledEventsToo: true);
            button.DetachedFromVisualTree += OnDetach;
        });
    }

    private static void OnDetach(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Button button) Stop(button);
    }
    private static void Stop(Button b)
    {
        if (Visible.TryGetValue(b, out var wave)) wave.Stop();
    }

    private static void OnPress(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Button b || !b.IsEffectivelyEnabled ||
            !e.GetCurrentPoint(b).Properties.IsLeftButtonPressed || !ArasMotionPreferences.CanAnimate(b)) return;
        if (AdornerLayer.GetAdornerLayer(b) is not { } layer || TopLevel.GetTopLevel(b) is not { } root) return;
        Stop(b);
        var wave = new Wave(b, root, layer, e.GetPosition(b));
        Visible.Add(b, wave);
        wave.Start();
    }

    private sealed class Wave : Control
    {
        private readonly Button _button;
        private readonly TopLevel _host;
        private readonly AdornerLayer _layer;
        private readonly Point _point;
        private readonly IBrush _ink;
        private readonly ArasFrameLease _lease;
        private readonly long _start;
        private bool _stopped;
        private double _progress;
        internal Wave(Button button, TopLevel host, AdornerLayer layer, Point point)
        {
            _button = button; _host = host; _layer = layer; _point = point;
            _ink = button.Foreground ?? Brushes.White;
            _start = Stopwatch.GetTimestamp();
            _lease = new ArasFrameLease(Tick);
            IsHitTestVisible = false; Focusable = false; ClipToBounds = true;
        }
        internal void Start()
        {
            AdornerLayer.SetAdornedElement(this, _button);
            _layer.Children.Add(this);
            _host.PropertyChanged += OnWindowChanged;
            ArasMotionPreferences.Changed += OnPreference;
            Queue();
        }
        private void Queue()
        {
            if (!_stopped && _lease.TryQueue()) _host.RequestAnimationFrame(_lease.Deliver);
        }
        private void Tick()
        {
            _progress = Math.Min(1, Stopwatch.GetElapsedTime(_start).TotalMilliseconds / 270d);
            if (_progress >= 1 || !ArasMotionPreferences.CanAnimate(_button)) { Stop(); return; }
            InvalidateVisual(); Queue();
        }
        private void OnWindowChanged(object? s, AvaloniaPropertyChangedEventArgs e)
        {
            if ((e.Property == Visual.IsVisibleProperty || e.Property == Window.WindowStateProperty)
                && !ArasMotionPreferences.CanAnimate(_button)) Stop();
        }
        private void OnPreference() { if (!ArasMotionPreferences.CanAnimate(_button)) Stop(); }
        internal void Stop()
        {
            if (_stopped) return;
            _stopped = true; _lease.Cancel();
            ArasMotionPreferences.Changed -= OnPreference;
            _host.PropertyChanged -= OnWindowChanged;
            _layer.Children.Remove(this);
            AdornerLayer.SetAdornedElement(this, null);
            Visible.Remove(_button);
        }
        public override void Render(DrawingContext ctx)
        {
            var r = new Rect(Bounds.Size);
            if (r.Width < 1 || r.Height < 1) return;
            var radii = _button.CornerRadius;
            var radius = Math.Min(Math.Min(r.Width, r.Height) / 2, radii.TopLeft);
            var reach = Math.Sqrt(Math.Pow(Math.Max(_point.X, r.Width - _point.X), 2)
                                + Math.Pow(Math.Max(_point.Y, r.Height - _point.Y), 2));
            var spread = .08 + .92 * (1 - Math.Pow(1 - _progress, 3));
            using var clip = ctx.PushClip(new RoundedRect(r, radius));
            using var alpha = ctx.PushOpacity(.155 * (1 - _progress * _progress));
            ctx.DrawEllipse(_ink, null, _point, reach * spread, reach * spread);
        }
    }
}
