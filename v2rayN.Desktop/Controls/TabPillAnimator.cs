using System.Runtime.CompilerServices;
using ArasClient.Desktop.Motion;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.VisualTree;

namespace ArasClient.Desktop.Controls;

/// <summary>One selected indicator for templates exposing the upstream tab geometry parts.</summary>
public sealed class ArasTabPill : AvaloniaObject
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<ArasTabPill, TemplatedControl, bool>(
            "Enabled", false, inherits: false, defaultBindingMode: BindingMode.OneWay);

    static ArasTabPill()
    {
        EnabledProperty.Changed.AddClassHandler<TemplatedControl>((control, change) =>
        {
            if (change.NewValue is true) TabPillState.Attach(control);
            else TabPillState.Detach(control);
        });
    }

    public static bool GetEnabled(AvaloniaObject target) => target.GetValue(EnabledProperty);
    public static void SetEnabled(AvaloniaObject target, bool value) => target.SetValue(EnabledProperty, value);
}

internal sealed class TabPillState(TemplatedControl tabs)
{
    private static readonly ConditionalWeakTable<TemplatedControl, TabPillState> States = new();
    private readonly TemplatedControl _tabs = tabs;
    private readonly MatrixTransform _indicatorMatrix = new();
    private readonly TranslateTransform _trackTransform = new();
    private Border? _indicator;
    private Grid? _track;
    private ItemsPresenter? _itemsPresenter;
    private Control? _viewport;
    private ArasMotionTrack? _position, _width, _scroll;
    private bool _hooked, _hasGeometry;
    private int _lastIndex = -1;
    private double _layoutWidth, _paintWidth, _paintLeft;
    private const double PositionTolerance = .05;

    public static void Attach(TemplatedControl control) =>
        States.GetValue(control, static c => new TabPillState(c)).Hook();

    public static void Detach(TemplatedControl control)
    {
        if (!States.TryGetValue(control, out var state)) return;
        state.Unhook();
        States.Remove(control);
    }

    private void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        _tabs.AttachedToVisualTree += OnAttached;
        _tabs.DetachedFromVisualTree += OnDetached;
        _tabs.TemplateApplied += OnTemplateApplied;
        if (_tabs is SelectingItemsControl selectable) selectable.SelectionChanged += OnSelectionChanged;
        if (_tabs.IsAttachedToVisualTree())
        {
            _tabs.LayoutUpdated += OnLayoutUpdated;
            _tabs.ApplyTemplate();
            if (_indicator is null) ResolveParts();
            Update();
        }
    }

    private void Unhook()
    {
        if (!_hooked) return;
        _hooked = false;
        _tabs.AttachedToVisualTree -= OnAttached;
        _tabs.DetachedFromVisualTree -= OnDetached;
        _tabs.TemplateApplied -= OnTemplateApplied;
        _tabs.LayoutUpdated -= OnLayoutUpdated;
        if (_tabs is SelectingItemsControl selectable) selectable.SelectionChanged -= OnSelectionChanged;
        ReleaseParts();
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _tabs.LayoutUpdated += OnLayoutUpdated;
        if (_indicator is null) ResolveParts();
        Update();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _tabs.LayoutUpdated -= OnLayoutUpdated;
        ReleaseParts();
    }

    private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (!_tabs.IsAttachedToVisualTree()) return;
        ResolveParts();
        Update();
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, _tabs)) Update();
    }

    private void OnLayoutUpdated(object? sender, EventArgs e) => Update();

    private void ReleaseParts()
    {
        _position?.Dispose(); _width?.Dispose(); _scroll?.Dispose();
        _position = _width = _scroll = null;
        if (_indicator is not null)
        {
            _indicator.RenderTransform = null;
            _indicator.Width = 0;
        }
        if (_track is not null) _track.RenderTransform = null;
        _indicator = null;
        _track = null;
        _itemsPresenter = null;
        _viewport = null;
        _lastIndex = -1;
        _hasGeometry = false;
        _layoutWidth = _paintWidth = _paintLeft = 0;
    }

    private void ResolveParts()
    {
        ReleaseParts();
        foreach (var child in _tabs.GetTemplateChildren())
        {
            switch (child)
            {
                case Border { Name: "PART_Indicator" } indicator: _indicator = indicator; break;
                case Grid { Name: "PART_Track" } track: _track = track; break;
                case ItemsPresenter { Name: "PART_ItemsPresenter" } presenter: _itemsPresenter = presenter; break;
                case Control { Name: "PART_Viewport" } viewport: _viewport = viewport; break;
            }
        }

        if (_indicator is null || _track is null || _itemsPresenter is null || _viewport is null) return;
        var leftTop = new RelativePoint(0, 0, RelativeUnit.Relative);
        _indicator.RenderTransformOrigin = leftTop;
        _indicator.RenderTransform = _indicatorMatrix;
        _track.RenderTransformOrigin = leftTop;
        _track.RenderTransform = _trackTransform;
        _position = new(_tabs, 0, value => { _paintLeft = value; PaintIndicator(); });
        _width = new(_tabs, 0, value => { _paintWidth = value; PaintIndicator(); });
        _scroll = new(_tabs, 0, value => _trackTransform.X = -value);
    }

    private static bool Same(double first, double second) => Math.Abs(first - second) <= PositionTolerance;

    private void PaintIndicator()
    {
        if (_layoutWidth <= 0) return;
        // Only adjust arranged border width when its semantic endpoint changes. Animation
        // never invalidates measure, and retargeting preserves the current painted width.
        _indicatorMatrix.Matrix = new Matrix(Math.Max(.0001, _paintWidth / _layoutWidth), 0, 0, 1, _paintLeft, 0);
    }

    private static double MeasureContentRight(SelectingItemsControl tabs, ItemsPresenter presenter)
    {
        // The two pill templates use a non-overlapping horizontal stack: its outermost
        // containers bound the painted tabs. Check both ends for a mirrored (RTL) stack.
        // Keep the full measurement for a virtualized or custom template.
        if (presenter.Panel is StackPanel { Orientation: Avalonia.Layout.Orientation.Horizontal } panel &&
            panel.Spacing >= 0 && panel.Children.Count == tabs.ItemCount &&
            tabs.ContainerFromIndex(0) is Control first && first.Bounds.Width > 0 &&
            tabs.ContainerFromIndex(tabs.ItemCount - 1) is Control last && last.Bounds.Width > 0 &&
            first.TranslatePoint(default, presenter) is { } a && last.TranslatePoint(default, presenter) is { } b)
            return Math.Max(0, Math.Max(a.X + first.Bounds.Width, b.X + last.Bounds.Width));

        var extent = 0.0;
        for (var i = 0; i < tabs.ItemCount; i++)
            if (tabs.ContainerFromIndex(i) is Control item && item.Bounds.Width > 0 &&
                item.TranslatePoint(default, presenter) is { } point)
                extent = Math.Max(extent, point.X + item.Bounds.Width);
        return extent;
    }

    private void Update()
    {
        if (!_tabs.IsEffectivelyVisible || _indicator is null || _itemsPresenter is null || _viewport is null ||
            _position is null || _width is null || _scroll is null || _tabs is not SelectingItemsControl selectable) return;
        var index = selectable.SelectedIndex;
        if (index < 0 || selectable.ContainerFromIndex(index) is not Control selected ||
            _viewport.Bounds.Width <= 0 || selected.Bounds.Width <= 0) return;

        if (selected.TranslatePoint(default, _itemsPresenter) is not { } origin) return;
        var x = origin.X;
        var width = selected.Bounds.Width;
        var viewportWidth = _viewport.Bounds.Width;
        // Match the official label-sized tab layout, but center overflowing selections only
        // to the actual measured extent; no hard-coded label counts or width arithmetic.
        var contentWidth = MeasureContentRight(selectable, _itemsPresenter);

        var offset = Math.Clamp(x + width / 2 - viewportWidth / 2, 0, Math.Max(0, contentWidth - viewportWidth));
        var selectionChanged = index != _lastIndex;
        var targetsMatch = Same(x, _position.Target) && Same(width, _width.Target) && Same(offset, _scroll.Target);
        if (_hasGeometry && !selectionChanged && targetsMatch) return;

        var animate = _hasGeometry && selectionChanged && ArasMotionPreferences.CanAnimate(_tabs);
        _hasGeometry = true;
        _lastIndex = index;
        if (!Same(width, _layoutWidth))
        {
            _layoutWidth = width;
            _indicator.Width = width;
            PaintIndicator();
        }

        if (animate)
        {
            _position.To(x, ArasMotionTokens.Navigation);
            _width.To(width, ArasMotionTokens.Navigation);
            _scroll.To(offset, ArasMotionTokens.Navigation);
        }
        else
        {
            _position.Snap(x);
            _width.Snap(width);
            _scroll.Snap(offset);
        }
    }
}
