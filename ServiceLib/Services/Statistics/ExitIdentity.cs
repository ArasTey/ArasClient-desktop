using System.Net;
using System.Text.Json;

namespace ServiceLib.Services.Statistics;

/// Provider response describes the exit of this particular request; profile flags are unrelated.
internal static class ExitIdentity
{
    internal static (string Country, string Address)? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                root.TryGetProperty("error", out var error) && error.ValueKind is not (JsonValueKind.False or JsonValueKind.Null) ||
                Text(root,"status") is { } status && (status == "fail" || status == "error")) return null;
            var ip = Text(root,"ip") ?? Text(root,"clientIp") ?? Text(root,"ip_addr") ?? Text(root,"query");
            if (!IPAddress.TryParse(ip, out var addr)) return null;
            if (addr.IsIPv4MappedToIPv6) addr = addr.MapToIPv4();
            var bytes = addr.GetAddressBytes();
            if (IPAddress.IsLoopback(addr) ||
                bytes.Length == 4 && (bytes[0] is 0 or 10 or 127 or >= 224 || bytes[0] == 169 && bytes[1] == 254 ||
                    bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31 ||
                    bytes[0] == 100 && bytes[1] is >= 64 and <= 127) ||
                bytes.Length == 16 && ((bytes[0] & 0xe0) != 0x20 || addr.IsIPv6LinkLocal)) return null;
            root.TryGetProperty("location", out var loc);
            var country = Text(root,"country_code") ?? Text(root,"countryCode") ?? Text(loc,"country_code") ??
                Text(root,"country") ?? Text(root,"country_name") ?? Text(loc,"country");
            country = country?.Trim();
            if (country is not {Length: >= 2 and <= 72} || !country.All(c => char.IsLetter(c) || c is ' ' or '-' or '\'' or '’' or '.'))
                country = "unknown";
            else if (country.Length == 2) country = country.ToUpperInvariant();
            return (country, addr.ToString());
        }
        catch (JsonException) { return null; }
    }

    private static string? Text(JsonElement root, string key) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(key, out var e) && e.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(e.GetString()) ? e.GetString() : null;
}
