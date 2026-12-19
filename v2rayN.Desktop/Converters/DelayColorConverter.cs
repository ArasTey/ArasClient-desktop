using Avalonia.Data.Converters;

namespace ArasClient.Desktop.Converters;

/// <summary>Classifies existing latency values without changing timing, storage or display semantics.</summary>
public sealed class LatencyBandConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value?.ToString().ToInt() ?? 0) switch
        {
            <= 0 => "Unavailable",
            <= 200 => "Good",
            <= 450 => "Fair",
            _ => "Poor"
        };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;
}
