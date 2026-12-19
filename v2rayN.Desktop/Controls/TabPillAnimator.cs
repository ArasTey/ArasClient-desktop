using System.Runtime.CompilerServices;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media.Transformation;

namespace ArasClient.Desktop.Controls;

/// <summary>
/// Attached behaviour that glides a rounded indicator behind the selected tab.
/// Templates opt in by exposing PART_Viewport, PART_Track, PART_Indicator and PART_ItemsPresenter.
/// </summary>
public sealed class ArasTabPill : AvaloniaObject
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<ArasTabPill, TemplatedControl, bool>(
            "Enabled",
            false,
            inherits: false,
            defaultBindingMode: BindingMode.OneWay);

    static ArasTabPill()
    {
        EnabledProperty.Changed.AddClassHandler<TemplatedControl>((control, change) =>
        {
            if (change.NewValue is true)
            {
                TabPillState.Attach(control);
            }
            else
            {
                TabPillState.Detach(control);
            }
        });
    }

    public static bool GetEnabled(AvaloniaObject target) => target.GetValue(EnabledProperty);

    public static void SetEnabled(AvaloniaObject target, bool value) => target.SetValue(EnabledProperty, value);
}

internal sealed class TabPillState
{
    private static readonly ConditionalWeakTable<TemplatedControl, TabPillState> States = new();

    private readonly TemplatedControl _tabs;
    private readonly Transitions _pillTransitions;
    private readonly Transitions _trackTransitions;

    private Border? _indicator;
    private Grid? _track;
    private ItemsPresenter? _itemsPresenter;
    private Control? _viewport;

    private bool _hooked;
    private bool _hasGeometry;
    private int _lastIndex = -1;
    private double _lastX;
    private double _lastWidth;
    private double _lastOffset;

    private TabPillState(TemplatedControl tabs)
    {
        _tabs = tabs;
        var easing = new SplineEasing(0.22, 0.78, 0.22, 1);

        _pillTransitions =
        [
            new TransformOperationsTransition
            {
                Property = Visual.RenderTransformProperty,
                Duration = TimeSpan.FromMilliseconds(720),
                Easing = easing
            },
            new DoubleTransition
            {
                Property = Layoutable.WidthProperty,
                Duration = TimeSpan.FromMilliseconds(720),
                Easing = easing
            }
        ];

        _trackTransitions =
        [
            new TransformOperationsTransition
            {
                Property = Visual.RenderTransformProperty,
                Duration = TimeSpan.FromMilliseconds(720),
                Easing = easing
            }
        ];
    }

    public static void Attach(TemplatedControl control)
    {
        var state = States.GetValue(control, static c => new TabPillState(c));
        state.Hook();
    }

    public static void Detach(TemplatedControl control)
    {
        if (!States.TryGetValue(control, out var state))
        {
            return;
        }

        state.Unhook();
        States.Remove(control);
    }

    private void Hook()
    {
        if (_hooked)
        {
            return;
        }

        _hooked = true;
        _tabs.TemplateApplied += OnTemplateApplied;
        _tabs.LayoutUpdated += OnLayoutUpdated;
        if (_tabs is SelectingItemsControl tabs)
        {
            tabs.SelectionChanged += OnSelectionChanged;
        }

        _tabs.ApplyTemplate();
        ResolveParts();
        Update(animate: false);
    }

    private void Unhook()
    {
        if (!_hooked)
        {
            return;
        }

        _hooked = false;
        _tabs.TemplateApplied -= OnTemplateApplied;
        _tabs.LayoutUpdated -= OnLayoutUpdated;
        if (_tabs is SelectingItemsControl tabs)
        {
            tabs.SelectionChanged -= OnSelectionChanged;
        }
    }

    private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        ResolveParts();
        _hasGeometry = false;
        _lastIndex = -1;
        Update(animate: false);
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        Update(animate: true);
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        Update(animate: false);
    }

    private void ResolveParts()
    {
        _indicator = null;
        _track = null;
        _itemsPresenter = null;
        _viewport = null;

        foreach (var child in _tabs.GetTemplateChildren())
        {
            switch (child.Name)
            {
                case "PART_Indicator" when child is Border indicator:
                    _indicator = indicator;
                    break;
                case "PART_Track" when child is Grid track:
                    _track = track;
                    break;
                case "PART_ItemsPresenter" when child is ItemsPresenter presenter:
                    _itemsPresenter = presenter;
                    break;
                case "PART_Viewport" when child is Control viewport:
                    _viewport = viewport;
                    break;
            }
        }
    }

    private double MeasureContentWidth(SelectingItemsControl tabs)
    {
        var contentRight = 0.0;
        for (var i = 0; i < tabs.ItemCount; i++)
        {
            if (tabs.ContainerFromIndex(i) is not Control item || item.Bounds.Width <= 0)
            {
                continue;
            }

            var position = item.TranslatePoint(default, _itemsPresenter!);
            if (position is not null)
            {
                contentRight = Math.Max(contentRight, position.Value.X + item.Bounds.Width);
            }
        }

        return contentRight;
    }

    private void Update(bool animate)
    {
        if (_indicator is null || _track is null || _itemsPresenter is null || _viewport is null)
        {
            return;
        }

        if (_tabs is not SelectingItemsControl tabs)
        {
            return;
        }

        var index = tabs.SelectedIndex;
        if (index < 0 || tabs.ContainerFromIndex(index) is not Control container)
        {
            return;
        }

        if (_viewport.Bounds.Width <= 0 || container.Bounds.Width <= 0)
        {
            return;
        }

        var origin = container.TranslatePoint(default, _itemsPresenter);
        if (origin is null)
        {
            return;
        }

        var x = origin.Value.X;
        var width = container.Bounds.Width;
        var viewportWidth = _viewport.Bounds.Width;
        var contentWidth = MeasureContentWidth(tabs);
        var maxOffset = Math.Max(0, contentWidth - viewportWidth);
        var offset = Math.Max(0, Math.Min(maxOffset, x + width / 2 - viewportWidth / 2));

        var selectionChanged = index != _lastIndex;
        var geometryChanged = !_hasGeometry
            || Math.Abs(x - _lastX) > 0.05
            || Math.Abs(width - _lastWidth) > 0.05
            || Math.Abs(offset - _lastOffset) > 0.05;

        if (!selectionChanged && !geometryChanged)
        {
            return;
        }

        var shouldAnimate = animate && _hasGeometry && selectionChanged;
        _indicator.Transitions = shouldAnimate ? _pillTransitions : null;
        _track.Transitions = shouldAnimate ? _trackTransitions : null;

        _indicator.Width = width;
        _indicator.RenderTransform = TransformOperations.Parse(
            FormattableString.Invariant($"translateX({x:0.##}px)"));
        _track.RenderTransform = TransformOperations.Parse(
            FormattableString.Invariant($"translateX({-offset:0.##}px)"));

        _lastIndex = index;
        _lastX = x;
        _lastWidth = width;
        _lastOffset = offset;
        _hasGeometry = true;
    }
}
