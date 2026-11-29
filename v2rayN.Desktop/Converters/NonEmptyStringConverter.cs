using ArasClient.Desktop.Common;
using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace ArasClient.Desktop.Converters;

public class NonEmptyStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || value is UnsetValueType)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(value.ToString());
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return BindingOperations.DoNothing;
    }
}

public class HasAnyNonEmptyConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is null || values.Count == 0)
        {
            return false;
        }

        foreach (var value in values)
        {
            if (value is not null && value is not UnsetValueType && !string.IsNullOrWhiteSpace(value.ToString()))
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class DelayDisplayConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string s || string.IsNullOrWhiteSpace(s))
        {
            return string.Empty;
        }
        var trimmed = s.Trim();
        if (int.TryParse(trimmed, out var ms))
        {
            return ms < 0 ? "Timeout" : $"{ms} ms";
        }
        return trimmed;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class ProtocolShortConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = value?.ToString() ?? string.Empty;
        return s.ToUpperInvariant() switch
        {
            "SHADOWSOCKS" => "SS",
            "HYSTERIA2" => "HY2",
            "WIREGUARD" => "WG",
            "CUSTOM" => "CUST",
            _ => s.Length > 6 ? s[..6].ToUpperInvariant() : s.ToUpperInvariant(),
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class EndpointDisplayConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is null || values.Count == 0)
            return string.Empty;

        var addr = values[0]?.ToString()?.Trim() ?? string.Empty;
        if (addr == "0.0.0.0" || string.IsNullOrEmpty(addr))
            return "Subscription info";

        var port = values.Count > 1 ? values[1]?.ToString()?.Trim() : null;
        var net = values.Count > 2 ? values[2]?.ToString()?.Trim() : null;
        var sec = values.Count > 3 ? values[3]?.ToString()?.Trim() : null;

        var result = !string.IsNullOrEmpty(port) && port != "0" ? $"{addr}:{port}" : addr;
        var extras = new List<string>();
        if (!string.IsNullOrEmpty(net) && !net.Equals("tcp", StringComparison.OrdinalIgnoreCase))
            extras.Add(net.ToLowerInvariant());
        if (!string.IsNullOrEmpty(sec) && !sec.Equals("none", StringComparison.OrdinalIgnoreCase))
            extras.Add(sec.ToLowerInvariant());

        if (extras.Count > 0)
            result = $"{result} · {string.Join("/", extras)}";

        return result;
    }
}

public sealed class IsInfoRowConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        var invert = parameter?.ToString() == "invert";
        var addr = values.Count > 0 ? values[0]?.ToString()?.Trim() ?? "" : "";
        var remarks = values.Count > 1 ? values[1]?.ToString()?.Trim() ?? "" : "";
        var isInfo = addr == "0.0.0.0"
            || remarks.Contains("remaining|", StringComparison.OrdinalIgnoreCase)
            || remarks.Contains("expire", StringComparison.OrdinalIgnoreCase) && addr == "0.0.0.0";
        return invert ? !isInfo : isInfo;
    }
}

public sealed class CleanRemarksConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = value?.ToString()?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(s))
            return s;

        // Strip leading bar-chart / info emojis on subscription banner rows
        s = s.Replace("📊", "").Replace("📅", "").Replace("⏳", "").Trim();
        if (s.StartsWith("remaining|", StringComparison.OrdinalIgnoreCase))
        {
            var parts = s.Split('|', StringSplitOptions.TrimEntries);
            var rem = parts.Length > 1 ? parts[1] : "∞";
            var exp = parts.Length > 2 ? parts[2] : "∞";
            return $"Remaining: {rem}  ·  Expiry: {exp}";
        }
        var code = ArasCountryResolver.Resolve(s, null, allowAsyncIpLookup: false);
        return ArasCountryResolver.CleanDisplayRemarks(s, code);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => BindingOperations.DoNothing;
}

public sealed class CleanGroupNameConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = value?.ToString()?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(s))
            return s;
        if (s.Contains('_'))
        {
            var words = s.Split('_', StringSplitOptions.RemoveEmptyEntries)
                .Select(w => char.ToUpperInvariant(w[0]) + (w.Length > 1 ? w[1..] : ""));
            return string.Join(" ", words);
        }
        return s;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => BindingOperations.DoNothing;
}
