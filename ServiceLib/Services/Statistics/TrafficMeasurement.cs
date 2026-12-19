using System.Text;
using System.Text.Json;

namespace ServiceLib.Services.Statistics;

internal readonly record struct TrafficOwner(long Epoch, string Profile);
internal readonly record struct TrafficBytes(long Up, long Down, long DirectUp = 0, long DirectDown = 0);
internal readonly record struct MeasuredTraffic(TrafficBytes Rate, TrafficBytes Delta);

/// Raw counters never double as rates. An unknown interval is a baseline, not an idle sample.
internal sealed class TrafficMeasurement
{
    private (TrafficOwner owner, TrafficBytes bytes, long stamp)? _previous;
    internal void Reset() => _previous = null;

    internal MeasuredTraffic? Observe(TrafficOwner owner, TrafficBytes now, long stamp, long frequency)
    {
        var prev = _previous;
        if (prev is { } same && same.owner == owner && stamp <= same.stamp) return null;
        _previous = (owner, now, stamp);
        if (prev is not { } p || p.owner != owner || frequency <= 0 ||
            now.Up < p.bytes.Up || now.Down < p.bytes.Down || now.DirectUp < p.bytes.DirectUp || now.DirectDown < p.bytes.DirectDown) return null;
        var seconds = (stamp - p.stamp) / (double)frequency;
        var diff = new TrafficBytes(now.Up - p.bytes.Up, now.Down - p.bytes.Down, now.DirectUp - p.bytes.DirectUp, now.DirectDown - p.bytes.DirectDown);
        long Rate(long n) => n / seconds >= long.MaxValue ? long.MaxValue : (long)Math.Round(n / seconds);
        return new(new(Rate(diff.Up), Rate(diff.Down), Rate(diff.DirectUp), Rate(diff.DirectDown)), diff);
    }

    internal static TrafficBytes? Xray(string json) => Xray(Encoding.UTF8.GetBytes(json));

    internal static TrafficBytes? Xray(ReadOnlyMemory<byte> json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("stats", out var stats) || !stats.TryGetProperty("outbound", out var outbound)
                || outbound.ValueKind != JsonValueKind.Object) return null;
            long u = 0, d = 0, du = 0, dd = 0;
            var matched = false;
            foreach (var tag in outbound.EnumerateObject())
            {
                bool proxy = tag.Name.StartsWith("proxy", StringComparison.Ordinal);
                if (!proxy && tag.Name != "direct") continue;
                if (!Read(tag.Value, "uplink", out long up) || !Read(tag.Value, "downlink", out long down)) return null;
                matched = true;
                checked { if (proxy) { u += up; d += down; } else { du += up; dd += down; } }
            }
            return matched ? new(u, d, du, dd) : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or OverflowException) { return null; }
    }

    internal static TrafficBytes? Clash(string json) => Clash(Encoding.UTF8.GetBytes(json));

    internal static TrafficBytes? Clash(ReadOnlyMemory<byte> json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return Read(doc.RootElement, "up", out var up) && Read(doc.RootElement, "down", out var down) ? new(up, down) : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { return null; }
    }

    private static bool Read(JsonElement obj, string key, out long value)
    {
        value = 0;
        return obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var v) &&
            v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out value) && value >= 0;
    }
}
