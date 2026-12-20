using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Media;
using ArasClient.Desktop.Common;

internal static class ThemeProofs
{
    private static int checks;
    private static void Require(bool ok, string message)
    {
        checks++;
        if (!ok) throw new InvalidOperationException(message);
    }

    // Independent from the implementation under test. Composite the actual ARGB brush values.
    private static Color Over(Color source, Color canvas)
    {
        double f = source.A / 255.0;
        byte Composite(byte a, byte b) => (byte)Math.Round(a * f + b * (1.0 - f));
        return Color.FromRgb(Composite(source.R, canvas.R), Composite(source.G, canvas.G), Composite(source.B, canvas.B));
    }

    private static double Ratio(Color a, Color b)
    {
        static double L(Color c)
        {
            static double F(byte v) => v <= 10 ? v / 3294.6 : Math.Pow((v / 255d + .055) / 1.055, 2.4);
            return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B);
        }
        double a1 = L(Over(a,b)) + .05, b1 = L(b) + .05;
        return Math.Max(a1, b1) / Math.Min(a1, b1);
    }

    public static void Main()
    {
        var factory = typeof(ArasThemeManager).GetMethod("BuildPalette", BindingFlags.NonPublic | BindingFlags.Static)!;
        var palettes = ArasThemeManager.Themes.ToDictionary(t => t.Key, t =>
            (ResourceDictionary)factory.Invoke(null, new object[] { t })!);
        string[] legacy = ["CrystalGlass", "OledBlack", "MidnightViolet", "ObsidianSlate", "EmeraldNoir", "CrimsonNoir", "PureWhite", "WarmCream", "SoftVanilla"];
        Require(palettes.Keys.SequenceEqual(legacy.Append(ArasThemeManager.MaterialKey)),
            "nine original ordered choices plus one opt-in Material theme");
        Require(ArasThemeManager.DefaultThemeKey == "CrystalGlass" &&
            ArasThemeManager.NormalizeThemeKey(null) == "CrystalGlass" &&
            ArasThemeManager.NormalizeThemeKey("unrecognized") == "CrystalGlass",
            "legacy default / unknown config fallback unchanged");
        foreach (var t in ArasThemeManager.Themes)
        {
            Require(ArasThemeManager.NormalizeThemeKey(t.Key.ToUpperInvariant()) == t.Key, "stored theme key roundtrip");
            Require(ArasThemeManager.NormalizeThemeKey(" " + t.DisplayName + " ") == t.Key, "theme display name compatibility");
        }
        foreach (var (foreign, expected) in new (string,string)[]
        {
            ("Light", "PureWhite"), ("Aquatic", "EmeraldNoir"), ("Desert", "WarmCream"),
            ("Dusk", "MidnightViolet"), ("NightSky", "ObsidianSlate"), ("FollowSystem", "CrystalGlass"),
            ("Dark", "CrystalGlass"),
        })
            Require(ArasThemeManager.NormalizeThemeKey(foreign) == expected, $"saved PattN appearance alias {foreign}");
        var host = new ResourceDictionary { ["UserSettingSentinel"] = 421 };
        var oldOtherResources = new ResourceDictionary { ["AnotherLayer"] = "preserved" };
        host.MergedDictionaries.Add(oldOtherResources);
        host.MergedDictionaries.Add(palettes.Values.First());
        var keys = palettes.Values.First().Keys.OrderBy(k => (string)k).ToArray();
        foreach (var (name, palette) in palettes)
        {
            var absent = keys.Except(palette.Keys).ToArray();
            var surplus = palette.Keys.Except(keys).ToArray();
            Require(absent.Length == 0 && (name == ArasThemeManager.MaterialKey || surplus.Length == 0), $"{name}: missing={string.Join(",", absent)} surplus={string.Join(",", surplus)}");
            Color Pigment(string key) => ((ISolidColorBrush)palette["Aras" + key + "Brush"]!).Color;
            var canvas = Pigment("WindowBg");
            var panel = Pigment("CardBg");
            var surfaces = new[] { canvas, panel, Pigment("SecondarySurface"), Pigment("TertiarySurface"), Pigment("CardHover") };
            IEnumerable<Color> hero = name == ArasThemeManager.MaterialKey
                ? palette["ArasHeroSurfaceBrush"] switch
                {
                    ISolidColorBrush opaque => new[] { opaque.Color },
                    ILinearGradientBrush grad => grad.GradientStops.Select(s => s.Color),
                    _ => throw new InvalidOperationException("expected a known hero surface paint")
                }
                : ((ILinearGradientBrush)palette["ArasHeroSurfaceBrush"]!).GradientStops.Select(s => s.Color);
            var all = surfaces.Concat(hero).ToArray();
            double min = 100;
            foreach (var k in new[] {"TextPrimary","TextSecondary","TextTertiary","AccentText","Green","Orange","Red","ChartRx","ChartTx"})
                foreach (var bg in all)
                {
                    var r = Ratio(Pigment(k), Over(bg, canvas)); min = Math.Min(r, min);
                    Require(r >= 4.5, $"{name} {k} on {bg}: {r:F3}:1");
                }
            foreach (var (fg,bg) in new[] { ("Green","SuccessSoft"), ("Orange","WarningSoft"), ("Red","DangerSoft"), ("TextTertiary","NeutralSoft"), ("ChartRx","RxSoft"), ("ChartTx","TxSoft") })
                foreach(var panelBg in surfaces)
                    Require(Ratio(Pigment(fg), Over(Pigment(bg),panelBg)) >= 4.5, $"{name} {fg}/{bg} badge");
            foreach(var action in new[]{"Accent","AccentHover","AccentPressed"})
                Require(Ratio(Pigment("AccentFg"), Pigment(action)) >= 4.5, $"{name}: foreground on {action}");
            Require(Ratio(Pigment("NavActiveFg"), Over(Pigment("NavActiveBg"), panel)) >= 4.5, $"{name}: nav");
            foreach(var bg in all) Require(Ratio(Pigment("Focus"), Over(bg,canvas)) >= 3.0, $"{name}: focus vs {bg}");
            if (ArasThemeManager.GetTheme(name).IsLight)
            {
                foreach (var state in new[] {"Default","Pointerover","Pressed"})
                {
                    var nativeKey = "ToggleSwitchContainerUnChecked" + state + "Background";
                    Require(palette.TryGetResource(nativeKey,Avalonia.Styling.ThemeVariant.Light,out var brush), $"{name}: native {nativeKey}");
                    var track = ((ISolidColorBrush)brush!).Color;
                    foreach (var bg in surfaces)
                        Require(Ratio(track,bg) >= 3 && Ratio(Colors.White,track) >= 3, $"{name}: switch {state} vs {bg}");
                }
            }
            Console.WriteLine($"{name}: {palette.Count} resources; lowest normal text-on-surface ratio {min:F2}:1");
            foreach (var destination in palettes.Values)
            {
                host.MergedDictionaries[1] = palette;
                host.MergedDictionaries[1] = destination;
                foreach (var removed in palette.Keys.Except(destination.Keys))
                    Require(!host.TryGetResource(removed, null, out _), $"{name}: theme-only key leaked {removed}");
                foreach (var k in destination.Keys)
                    Require(host.TryGetResource(k, null, out var v) && Equals(destination[k],v), $"{name}: stale key {k}");
                Require(host["UserSettingSentinel"] is 421 && host.TryGetResource("AnotherLayer",null,out var retained) && (string?)retained=="preserved", "preserve neighboring settings");
            }
        }
        // Exercise mixed order instead of only the deterministic 10x10 matrix above;
        // these are dictionary substitutions, not 1,000 user-visible animations.
        var random = new Random(11439);
        var destinations = palettes.Values.ToArray();
        var prior = (ResourceDictionary)host.MergedDictionaries[1];
        var applied = 0;
        while (applied < 1000)
        {
            var next = destinations[random.Next(destinations.Length)];
            if (ReferenceEquals(next, prior)) continue;
            host.MergedDictionaries[1] = next;
            foreach (var k in prior.Keys.Except(next.Keys))
                Require(!host.TryGetResource(k, null, out _), $"stale resource after replay: {k}");
            foreach (var k in next.Keys)
                Require(host.TryGetResource(k, null, out var v) && Equals(next[k], v), $"wrong resource after replay: {k}");
            Require(ReferenceEquals(host.MergedDictionaries[0], oldOtherResources), "theme replay replaced an unrelated resource layer");
            prior = next;
            applied++;
        }
        foreach (var palette in MaterialPalette.Choices)
        {
            var light = MaterialPalette.Preview(palette.Key, "light", "#04AFC6");
            var dark = MaterialPalette.Preview(palette.Key, "dark", "#04AFC6");
            Require(light.Key == palette.Key && dark.Key == palette.Key && light.Background != dark.Background,
                $"independent appearance roles for {palette.Key}");
        }
        Console.WriteLine($"PASS: {checks} checks, {palettes.Count} palettes, {palettes.Count * palettes.Count} ordered + {applied} randomized dictionary replacements. No network, cores, devices or account data.");
    }
}
