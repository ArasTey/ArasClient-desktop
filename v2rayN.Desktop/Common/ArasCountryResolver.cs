using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ArasClient.Desktop.Common;

public static class ArasCountryResolver
{
    private static readonly ConcurrentDictionary<string, string?> IpCountryCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, byte> PendingLookups = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HttpClient GeoHttp = new() { Timeout = TimeSpan.FromSeconds(4) };

    public static event Action<string, string>? HostCountryResolved;

    private static readonly HashSet<string> ValidIso2 = new(StringComparer.OrdinalIgnoreCase)
    {
        "AD","AE","AF","AG","AL","AM","AO","AR","AT","AU","AZ",
        "BA","BB","BD","BE","BF","BG","BH","BI","BJ","BN","BO","BR","BS","BT","BW","BY","BZ",
        "CA","CD","CF","CG","CH","CI","CL","CM","CN","CO","CR","CU","CV","CY","CZ",
        "DE","DJ","DK","DM","DO","DZ",
        "EC","EE","EG","ER","ES","ET",
        "FI","FJ","FR",
        "GA","GB","GD","GE","GH","GM","GN","GQ","GR","GT","GW","GY",
        "HK","HN","HR","HT","HU",
        "ID","IE","IL","IN","IQ","IR","IS","IT",
        "JM","JO","JP",
        "KE","KG","KH","KI","KM","KN","KP","KR","KW","KZ",
        "LA","LB","LC","LI","LK","LR","LS","LT","LU","LV","LY",
        "MA","MC","MD","ME","MG","MK","ML","MM","MN","MO","MR","MT","MU","MV","MW","MX","MY","MZ",
        "NA","NE","NG","NI","NL","NO","NP","NR","NZ",
        "OM",
        "PA","PE","PG","PH","PK","PL","PR","PS","PT","PW","PY",
        "QA",
        "RO","RS","RU","RW",
        "SA","SB","SC","SD","SE","SG","SI","SK","SL","SM","SN","SO","SR","SS","ST","SV","SY","SZ",
        "TD","TG","TH","TJ","TL","TM","TN","TO","TR","TT","TV","TW","TZ",
        "UA","UG","UK","US","UY","UZ",
        "VA","VC","VE","VN","VU",
        "WS",
        "YE",
        "ZA","ZM","ZW"
    };

    private static readonly (string Keyword, string Code)[] NameMap =
    [
        // Europe
        ("germany", "DE"), ("frankfurt", "DE"), ("berlin", "DE"), ("munich", "DE"), ("nuremberg", "DE"), ("falkenstein", "DE"), ("آلمان", "DE"),
        ("switzerland", "CH"), ("zurich", "CH"), ("geneva", "CH"), ("سوئیس", "CH"), ("سوییس", "CH"),
        ("netherlands", "NL"), ("holland", "NL"), ("amsterdam", "NL"), ("rotterdam", "NL"), ("هلند", "NL"),
        ("united kingdom", "GB"), ("britain", "GB"), ("england", "GB"), ("london", "GB"), ("manchester", "GB"), ("انگلیس", "GB"), ("بریتانیا", "GB"), ("لندن", "GB"),
        ("france", "FR"), ("paris", "FR"), ("marseille", "FR"), ("strasbourg", "FR"), ("فرانسه", "FR"), ("پاریس", "FR"),
        ("finland", "FI"), ("helsinki", "FI"), ("فنلاند", "FI"),
        ("sweden", "SE"), ("stockholm", "SE"), ("سوئد", "SE"),
        ("norway", "NO"), ("oslo", "NO"), ("نروژ", "NO"),
        ("denmark", "DK"), ("copenhagen", "DK"), ("دانمارک", "DK"),
        ("iceland", "IS"), ("reykjavik", "IS"), ("ایسلند", "IS"),
        ("ireland", "IE"), ("dublin", "IE"), ("ایرلند", "IE"),
        ("italy", "IT"), ("milan", "IT"), ("rome", "IT"), ("ایتالیا", "IT"),
        ("spain", "ES"), ("madrid", "ES"), ("barcelona", "ES"), ("اسپانیا", "ES"),
        ("portugal", "PT"), ("lisbon", "PT"), ("پرتغال", "PT"),
        ("austria", "AT"), ("vienna", "AT"), ("اتریش", "AT"),
        ("belgium", "BE"), ("brussels", "BE"), ("بلژیک", "BE"),
        ("poland", "PL"), ("warsaw", "PL"), ("لهستان", "PL"),
        ("czech", "CZ"), ("prague", "CZ"), ("چک", "CZ"),
        ("hungary", "HU"), ("budapest", "HU"), ("مجارستان", "HU"),
        ("romania", "RO"), ("bucharest", "RO"), ("رومانی", "RO"),
        ("bulgaria", "BG"), ("sofia", "BG"), ("بلغارستان", "BG"),
        ("greece", "GR"), ("athens", "GR"), ("یونان", "GR"),
        ("albania", "AL"), ("tirana", "AL"), ("آلبانی", "AL"),
        ("ukraine", "UA"), ("kyiv", "UA"), ("اوکراین", "UA"),
        ("russia", "RU"), ("moscow", "RU"), ("روسیه", "RU"),
        ("estonia", "EE"), ("tallinn", "EE"), ("استونی", "EE"),
        ("latvia", "LV"), ("riga", "LV"), ("لتونی", "LV"),
        ("lithuania", "LT"), ("vilnius", "LT"), ("لیتوانی", "LT"),
        ("luxembourg", "LU"), ("لوکزامبورگ", "LU"),
        ("slovakia", "SK"), ("slovenia", "SI"), ("croatia", "HR"), ("serbia", "RS"),
        ("moldova", "MD"), ("cyprus", "CY"), ("malta", "MT"), ("belarus", "BY"),
        ("georgia", "GE"), ("armenia", "AM"), ("azerbaijan", "AZ"), ("ارمنستان", "AM"), ("گرجستان", "GE"), ("آذربایجان", "AZ"),

        // Americas
        ("united states", "US"), ("america", "US"), ("usa", "US"), ("new york", "US"), ("los angeles", "US"),
        ("san jose", "US"), ("dallas", "US"), ("miami", "US"), ("chicago", "US"), ("seattle", "US"), ("ashburn", "US"), ("آمریکا", "US"), ("امریکا", "US"),
        ("canada", "CA"), ("toronto", "CA"), ("montreal", "CA"), ("vancouver", "CA"), ("کانادا", "CA"),
        ("brazil", "BR"), ("sao paulo", "BR"), ("برزیل", "BR"),
        ("argentina", "AR"), ("buenos aires", "AR"), ("آرژانتین", "AR"),
        ("mexico", "MX"), ("مکزیک", "MX"),
        ("chile", "CL"), ("colombia", "CO"), ("peru", "PE"),

        // Middle East & Asia & Oceania
        ("turkey", "TR"), ("türkiye", "TR"), ("istanbul", "TR"), ("ankara", "TR"), ("ترکیه", "TR"), ("استانبول", "TR"),
        ("emirates", "AE"), ("dubai", "AE"), ("abu dhabi", "AE"), ("uae", "AE"), ("امارات", "AE"), ("دبی", "AE"),
        ("iran", "IR"), ("tehran", "IR"), ("ایران", "IR"), ("تهران", "IR"),
        ("saudi", "SA"), ("riyadh", "SA"), ("qatar", "QA"), ("doha", "QA"), ("kuwait", "KW"), ("oman", "OM"), ("bahrain", "BH"), ("israel", "IL"),
        ("singapore", "SG"), ("سنگاپور", "SG"),
        ("japan", "JP"), ("tokyo", "JP"), ("osaka", "JP"), ("ژاپن", "JP"), ("توکیو", "JP"),
        ("korea", "KR"), ("seoul", "KR"), ("کره", "KR"),
        ("hong kong", "HK"), ("hongkong", "HK"), ("هنگ کنگ", "HK"),
        ("taiwan", "TW"), ("taipei", "TW"), ("تایوان", "TW"),
        ("china", "CN"), ("beijing", "CN"), ("shanghai", "CN"), ("چین", "CN"),
        ("india", "IN"), ("mumbai", "IN"), ("هند", "IN"),
        ("australia", "AU"), ("sydney", "AU"), ("melbourne", "AU"), ("استرالیا", "AU"),
        ("new zealand", "NZ"), ("auckland", "NZ"),
        ("vietnam", "VN"), ("thailand", "TH"), ("malaysia", "MY"), ("indonesia", "ID"), ("philippines", "PH"),
        ("kazakhstan", "KZ"), ("uzbekistan", "UZ"), ("pakistan", "PK"), ("bangladesh", "BD"),
        ("egypt", "EG"), ("south africa", "ZA"), ("morocco", "MA"), ("nigeria", "NG"), ("kenya", "KE")
    ];

    private static readonly Regex PrefixCodeRegex = new(
        @"^(?:[\s\[\(\|\-•⚡🌐🚀🔥✨]+)?(?<code>[A-Z]{2})(?=[\s\]\)\|\-_:·]+|$)",
        RegexOptions.Compiled);

    private static readonly Regex StripLeadingFlagOrCodeRegex = new(
        @"^(?:[\uD83C][\uDDE6-\uDDFF][\uD83C][\uDDE6-\uDDFF]\s*|[A-Z]{2}(?=\s+[A-Za-z\u0600-\u06FF]))",
        RegexOptions.Compiled);

    public static string? Resolve(string? remarks, string? address = null, bool allowAsyncIpLookup = true)
    {
        // 1. Check Regional Indicator emoji flags (e.g. 🇩🇪 -> DE)
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            var emojiCode = ExtractEmojiFlagCode(remarks);
            if (emojiCode != null) return NormalizeCode(emojiCode);

            // 2. Check explicit 2-letter prefix code (e.g. "DE Germany 5", "CH Switzerland", "[NL] Fast")
            var trimmed = remarks.Trim();
            var m = PrefixCodeRegex.Match(trimmed);
            if (m.Success)
            {
                var candidate = m.Groups["code"].Value.ToUpperInvariant();
                if (ValidIso2.Contains(candidate) && candidate is not ("SS" or "WS" or "IP" or "V2" or "TV" or "HD" or "AI"))
                {
                    return NormalizeCode(candidate);
                }
            }

            // 3. Check country & city names (English + Persian)
            var lower = trimmed.ToLowerInvariant();
            foreach (var (kw, code) in NameMap)
            {
                if (lower.Contains(kw, StringComparison.Ordinal))
                {
                    return NormalizeCode(code);
                }
            }
        }

        // 4. Check cached IP/Host GeoIP lookup
        var host = ExtractHost(address);
        if (!string.IsNullOrEmpty(host))
        {
            if (IpCountryCache.TryGetValue(host, out var cached))
            {
                return cached;
            }

            if (allowAsyncIpLookup && !IsPrivateOrLocal(host))
            {
                QueueGeoLookup(host);
            }
        }

        return null;
    }

    public static string CleanDisplayRemarks(string? remarks, string? resolvedCode)
    {
        if (string.IsNullOrWhiteSpace(remarks)) return "Unnamed Server";
        var s = remarks.Trim();
        if (!string.IsNullOrEmpty(resolvedCode))
        {
            var stripped = StripLeadingFlagOrCodeRegex.Replace(s, "").Trim();
            if (!string.IsNullOrWhiteSpace(stripped))
            {
                return stripped;
            }
        }
        return s;
    }

    private static string NormalizeCode(string code)
    {
        var up = code.Trim().ToUpperInvariant();
        return up == "UK" ? "GB" : up;
    }

    private static string? ExtractEmojiFlagCode(string text)
    {
        for (int i = 0; i < text.Length - 1; i++)
        {
            if (char.IsHighSurrogate(text[i]) && char.IsLowSurrogate(text[i + 1]))
            {
                int cp1 = char.ConvertToUtf32(text[i], text[i + 1]);
                if (cp1 >= 0x1F1E6 && cp1 <= 0x1F1FF && i + 3 < text.Length
                    && char.IsHighSurrogate(text[i + 2]) && char.IsLowSurrogate(text[i + 3]))
                {
                    int cp2 = char.ConvertToUtf32(text[i + 2], text[i + 3]);
                    if (cp2 >= 0x1F1E6 && cp2 <= 0x1F1FF)
                    {
                        var c1 = (char)('A' + (cp1 - 0x1F1E6));
                        var c2 = (char)('A' + (cp2 - 0x1F1E6));
                        var iso = new string([c1, c2]);
                        if (ValidIso2.Contains(iso)) return iso;
                    }
                }
            }
        }
        return null;
    }

    private static string? ExtractHost(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        var s = address.Trim();
        if (s.StartsWith('['))
        {
            var end = s.IndexOf(']');
            return end > 1 ? s[1..end] : null;
        }
        var colon = s.LastIndexOf(':');
        if (colon > 0 && s.IndexOf(':') == colon)
        {
            s = s[..colon];
        }
        return string.IsNullOrWhiteSpace(s) ? null : s;
    }

    private static bool IsPrivateOrLocal(string host)
    {
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;
        if (IPAddress.TryParse(host, out var ip))
        {
            if (IPAddress.IsLoopback(ip)) return true;
            var b = ip.GetAddressBytes();
            if (b.Length == 4)
            {
                if (b[0] == 10 || b[0] == 127) return true;
                if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;
                if (b[0] == 192 && b[1] == 168) return true;
            }
        }
        return false;
    }

    private static void QueueGeoLookup(string host)
    {
        if (!PendingLookups.TryAdd(host, 1)) return;
        _ = Task.Run(async () =>
        {
            try
            {
                string? code = null;
                try
                {
                    var json = await GeoHttp.GetStringAsync($"http://ip-api.com/json/{Uri.EscapeDataString(host)}?fields=status,countryCode");
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("status", out var st) && st.GetString() == "success"
                        && doc.RootElement.TryGetProperty("countryCode", out var cc))
                    {
                        var val = cc.GetString();
                        if (!string.IsNullOrWhiteSpace(val) && ValidIso2.Contains(val))
                            code = NormalizeCode(val);
                    }
                }
                catch
                {
                    // Fallback silently if offline
                }

                IpCountryCache[host] = code;
                if (!string.IsNullOrEmpty(code))
                {
                    HostCountryResolved?.Invoke(host, code);
                }
            }
            finally
            {
                PendingLookups.TryRemove(host, out _);
            }
        });
    }
}
