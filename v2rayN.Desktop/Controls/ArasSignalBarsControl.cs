using Avalonia.Media.Immutable;

namespace ArasClient.Desktop.Controls;

/// <summary>Four latency bars. Count conveys the same category as color.</summary>
public class ArasSignalBarsControl : Control
{
    public static readonly StyledProperty<int> DelayProperty =
        AvaloniaProperty.Register<ArasSignalBarsControl, int>(nameof(Delay), 0);

    public int Delay
    {
        get => GetValue(DelayProperty);
        set => SetValue(DelayProperty, value);
    }

    // Neutral / poor / moderate / excellent. No blur masks or native per-row paint objects.
    private static readonly IBrush[] DarkInk = [Ink(0x94A3B8), Ink(0xF39589), Ink(0xEFC55F), Ink(0x59CC97)];
    private static readonly IBrush[] LightInk = [Ink(0x586475), Ink(0xAA372D), Ink(0x79600F), Ink(0x197045)];
    private static readonly IBrush DarkTrack = Ink(0x697485);
    private static readonly IBrush LightTrack = Ink(0x87919C);
    private static IBrush Ink(uint rgb) => new ImmutableSolidColorBrush(Color.FromUInt32(0xFF000000u | rgb));

    static ArasSignalBarsControl() => AffectsRender<ArasSignalBarsControl>(DelayProperty);

    public ArasSignalBarsControl()
    {
        Width = 16;
        Height = 13;
        IsHitTestVisible = false;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (!double.IsFinite(w) || !double.IsFinite(h) || w <= 1 || h <= 1) return;
        var category = Delay switch { <= 0 => 0, <= 200 => 3, <= 450 => 2, _ => 1 };
        var lit = Delay == 0 ? 0 : category + 1; // A timeout retains a single neutral bar.
        bool light = ActualThemeVariant == ThemeVariant.Light;
        var active = (light ? LightInk : DarkInk)[category];
        var track = light ? LightTrack : DarkTrack;
        var gap = Math.Min(1.7, w / 12);
        var width = (w - 3 * gap) / 4;
        var corner = Math.Min(1.5, width * .42);
        for (var i = 0; i < 4; i++)
        {
            var bh = h * (i switch { 0 => .35, 1 => .55, 2 => .77, _ => 1 });
            context.DrawRectangle(i < lit ? active : track, null, new Rect(i * (width + gap), h - bh, width, bh), corner, corner);
        }
    }
}
