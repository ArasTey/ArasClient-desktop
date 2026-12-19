using Avalonia.Media;

namespace ArasClient.Desktop.Controls;

public enum SkeletonShape { Profiles, Tiles, Table, Subscriptions }

/// <summary>
/// Decorative, non-focusable and static. One vector draw per layout/visibility change;
/// no gradient clocks, shimmer, cached bitmaps or row ViewModels.
/// </summary>
public sealed class AdaptiveSkeleton : Control
{
    public static readonly StyledProperty<IBrush?> CardBrushProperty =
        AvaloniaProperty.Register<AdaptiveSkeleton, IBrush?>(nameof(CardBrush));
    public static readonly StyledProperty<IBrush?> BarBrushProperty =
        AvaloniaProperty.Register<AdaptiveSkeleton, IBrush?>(nameof(BarBrush));
    public static readonly StyledProperty<SkeletonShape> ShapeProperty =
        AvaloniaProperty.Register<AdaptiveSkeleton, SkeletonShape>(nameof(Shape));

    static AdaptiveSkeleton() =>
        AffectsRender<AdaptiveSkeleton>(CardBrushProperty, BarBrushProperty, ShapeProperty);

    public IBrush? CardBrush { get => GetValue(CardBrushProperty); set => SetValue(CardBrushProperty, value); }
    public IBrush? BarBrush { get => GetValue(BarBrushProperty); set => SetValue(BarBrushProperty, value); }
    public SkeletonShape Shape { get => GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 40 || height < 10) return;
        var rtl = FlowDirection == Avalonia.Media.FlowDirection.RightToLeft;
        using var clip = context.PushClip(new Rect(0, 0, width, height));
        if (Shape == SkeletonShape.Subscriptions)
        {
            using var fade = context.PushOpacity(.17);
            for (int n = 0; n < 2; n++)
            {
                var y = 44 * n;
                context.DrawRectangle(BarBrush, null, new Rect(rtl ? width * .48 : 2, y + 16, width * .48, 12), 4, 4);
                context.DrawRectangle(BarBrush, null, new Rect(rtl ? 2 : width - 44, y + 12, 42, 20), 10, 10);
            }
            return;
        }

        var outer = Shape == SkeletonShape.Table ? 6d : 4d;
        var gap = 8d;
        var available = width - 2 * outer;
        var columns = Shape == SkeletonShape.Tiles ? Math.Clamp((int)(available / 252), 1, 6) : 1;
        var cell = (available - gap * (columns - 1)) / columns;
        var rowHeight = Shape switch { SkeletonShape.Table => 42d, SkeletonShape.Tiles => 96d, _ => 56d };
        var rows = Math.Clamp((int)(height / (rowHeight + gap)) + 1, 1, 5);
        for (int n = 0; n < rows; n++)
        for (int c = 0; c < columns; c++)
        {
            var x = outer + (cell + gap) * c;
            var y = (rowHeight + gap) * n;
            context.DrawRectangle(CardBrush, null, new Rect(x, y, cell, rowHeight), 15, 15);
            using var fade = context.PushOpacity(.15);
            var lead = rtl ? x + cell - 46 : x + 12;
            var label = rtl ? x + cell * .35 : x + 57;
            var lines = Math.Max(15d, Math.Min(cell * .43, cell - 65));
            context.DrawRectangle(BarBrush, null, new Rect(lead, y + (rowHeight - 32) / 2, 32, 32), 9, 9);
            context.DrawRectangle(BarBrush, null, new Rect(label, y + rowHeight / 2 - 12, lines, 10), 4, 4);
            context.DrawRectangle(BarBrush, null, new Rect(label, y + rowHeight / 2 + 4, lines * .65, 7), 3, 3);
        }
    }
}
