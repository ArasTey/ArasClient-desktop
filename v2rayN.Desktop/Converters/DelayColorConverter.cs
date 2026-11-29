using Avalonia.Data.Converters;

namespace ArasClient.Desktop.Converters;

/// <summary>
/// Semantically accurate latency palette:
/// Green (<=200ms excellent), Yellow (201-450ms moderate), Red (>450ms poor), Gray (<0 timeout or 0 unavailable).
/// </summary>
public class DelayColorConverter : IValueConverter
{
    private static readonly SolidColorBrush ExcellentBrush = new(Color.Parse("#22C55E"));
    private static readonly SolidColorBrush ModerateBrush = new(Color.Parse("#EAB308"));
    private static readonly SolidColorBrush PoorBrush = new(Color.Parse("#EF4444"));
    private static readonly SolidColorBrush TimeoutOrUnavailableBrush = new(Color.Parse("#94A3B8"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var delay = value?.ToString().ToInt() ?? 0;
        return delay switch
        {
            <= 0 => TimeoutOrUnavailableBrush,
            <= 200 => ExcellentBrush,
            <= 450 => ModerateBrush,
            _ => PoorBrush
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;
}

public class DelayBgConverter : IValueConverter
{
    private static readonly SolidColorBrush ExcellentBg = new(Color.Parse("#1F22C55E"));
    private static readonly SolidColorBrush ModerateBg = new(Color.Parse("#1FEAB308"));
    private static readonly SolidColorBrush PoorBg = new(Color.Parse("#20EF4444"));
    private static readonly SolidColorBrush TimeoutOrUnavailableBg = new(Color.Parse("#1894A3B8"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var delay = value?.ToString().ToInt() ?? 0;
        return delay switch
        {
            <= 0 => TimeoutOrUnavailableBg,
            <= 200 => ExcellentBg,
            <= 450 => ModerateBg,
            _ => PoorBg
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;
}

public class DelayBorderConverter : IValueConverter
{
    private static readonly SolidColorBrush ExcellentBorder = new(Color.Parse("#4822C55E"));
    private static readonly SolidColorBrush ModerateBorder = new(Color.Parse("#48EAB308"));
    private static readonly SolidColorBrush PoorBorder = new(Color.Parse("#48EF4444"));
    private static readonly SolidColorBrush TimeoutOrUnavailableBorder = new(Color.Parse("#3494A3B8"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var delay = value?.ToString().ToInt() ?? 0;
        return delay switch
        {
            <= 0 => TimeoutOrUnavailableBorder,
            <= 200 => ExcellentBorder,
            <= 450 => ModerateBorder,
            _ => PoorBorder
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;
}
