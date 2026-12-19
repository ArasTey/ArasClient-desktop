using Avalonia.Controls;
using Avalonia.Media;

namespace ArasClient.Desktop.Common;

public static partial class ArasThemeManager
{
    // All colours below are sRGB, as exported by Avalonia. Contrast is measured after
    // compositing, not on a translucent brush's unassociated RGB values.
    private static Color Over(Color fg, Color bg) =>
        BlendColor(Color.FromRgb(fg.R, fg.G, fg.B), Color.FromRgb(bg.R, bg.G, bg.B), fg.A / 255d);

    private static double Luminance(Color c)
    {
        static double Linear(byte channel)
        {
            double v = channel / 255d;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
    }

    private static double Contrast(Color a, Color b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    private static Color Accessible(Color color, double minimum, params Color[] surfaces)
    {
        double Worst(Color c) => surfaces.Min(surface => Contrast(c, surface));
        if (Worst(color) >= minimum) return color;
        var end = Worst(Colors.White) > Worst(Colors.Black) ? Colors.White : Colors.Black;
        // Keep hue when possible. A fixed, finite search runs once per theme, not per frame.
        int lo = 0, hi = 255;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (Worst(BlendColor(end, color, mid / 255d)) >= minimum)
                hi = mid;
            else
                lo = mid + 1;
        }
        return BlendColor(end, color, lo / 255d);
    }

    private static void ApplySemanticRoles(IResourceDictionary r, ArasThemeInfo t, bool ios)
    {
        Color C(string hex) => Color.Parse(hex);
        Color A(Color c, byte alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);
        void B(string key, Color c) => r[key] = new SolidColorBrush(c);
        void S(string key, Color c) { r[key] = c; B(key + "Brush", c); }
        static LinearGradientBrush Ramp(Color top, Color mid, Color bottom) => new()
        {
            StartPoint = new(0, 0, RelativeUnit.Relative),
            EndPoint = new(1, 1, RelativeUnit.Relative),
            GradientStops = new() { new(top, 0), new(mid, 0.52), new(bottom, 1) }
        };

        var canvas = C(t.WindowBgHex);
        var accent = C(t.AccentHex);
        var primary = C(t.TextPrimaryHex);
        var upper = Over(C(t.GlassTopHex), canvas);
        var lower = Over(C(t.GlassBotHex), canvas);
        var card = ios ? C("#17181D") : BlendColor(upper, lower, .65);
        var secondary = ios ? C("#1F2026") : BlendColor(upper, card, .76);
        var raised = ios ? C("#26272E") : BlendColor(primary, upper, t.IsLight ? .028 : .045);
        var hovered = ios ? C("#202127") : BlendColor(accent, card, t.IsLight ? .07 : .09);
        var selected = ios ? C("#1B2D49") : BlendColor(accent, card, t.IsLight ? .12 : .15);
        var ink = t.IsLight ? Colors.Black : Colors.White;
        var heroTop = ios ? C("#1D2233") : BlendColor(accent, upper, t.IsLight ? .046 : .08);
        var surfaces = new[] { canvas, card, secondary, raised, hovered, selected, heroTop };
        Color Text(Color v) => Accessible(v, 4.5, surfaces);

        Color BadgeText(Color c, byte alpha) => Accessible(c, 4.5,
            surfaces.Concat(surfaces.Select(s => Over(A(c, alpha), s))).ToArray());
        var neutralBase = ios ? C("#6E6E76") : BlendColor(primary, card, .52);
        var subtle = BadgeText(neutralBase, 26);
        var secondaryText = Text(C(t.TextSecondaryHex));
        var accentText = Text(accent);
        var focus = Accessible(accent, 3.05, surfaces);
        // One foreground must remain readable throughout hover/press. Constrain the three
        // action backgrounds against that foreground rather than changing glyphs mid-press.
        var onAccent = Contrast(C(t.AccentFgHex), accent) >= 4.5 ? C(t.AccentFgHex) :
            Contrast(Colors.White, accent) >= Contrast(Colors.Black, accent) ? Colors.White : Colors.Black;
        var hoverAccent = Accessible(C(t.AccentHoverHex), 4.5, onAccent);
        var pressAccent = Accessible(BlendColor(Colors.Black, accent, .14), 4.5, onAccent);
        var successBase = C(ios ? "#30D158" : t.IsLight ? "#236440" : "#71D394");
        var warningBase = C(ios ? "#FF9F0A" : t.IsLight ? "#825508" : "#E9B565");
        var dangerBase = C(ios ? "#FF453A" : t.IsLight ? "#A2393B" : "#F88E83");
        var good = BadgeText(successBase, 32); var warn = BadgeText(warningBase, 32); var bad = BadgeText(dangerBase, 32);
        var rxBase = ios ? C("#0A84FF") : C(t.RxHex); var txBase = ios ? C("#BF5AF2") : C(t.TxHex);
        var rx = BadgeText(rxBase, 36); var tx = BadgeText(txBase, 36);

        B("ArasTextSecondaryBrush", secondaryText); B("ArasTextTertiaryBrush", subtle);
        B("ArasAccentTextBrush", accentText); B("ArasFocusBrush", focus);
        B("ArasAccentFgBrush", onAccent); B("ArasAccentHoverBrush", hoverAccent);
        B("ArasAccentPressedBrush", pressAccent); B("ArasAccentOutlineBrush", A(focus, 125));
        B("ArasAccentHoverSoftBrush", A(accent, 49)); B("ArasControlLineBrush", Accessible(subtle, 3, surfaces));
        B("ArasPointerLineBrush", A(ink, t.IsLight ? (byte)61 : (byte)52));
        B("ArasSuccessSoftBrush", A(successBase, 32)); B("ArasWarningSoftBrush", A(warningBase, 32)); B("ArasDangerSoftBrush", A(dangerBase, 32));
        B("ArasSuccessEdgeBrush", A(good, 106)); B("ArasWarningEdgeBrush", A(warn, 106)); B("ArasDangerEdgeBrush", A(bad, 106));
        B("ArasNeutralSoftBrush", A(neutralBase, 26)); B("ArasNeutralEdgeBrush", A(subtle, 95));
        B("ArasGreenBrush", good); B("ArasOrangeBrush", warn); B("ArasRedBrush", bad); B("ArasTimerFgBrush", good);
        S("ArasChartRx", rx); S("ArasChartTx", tx);
        r["ArasRxColor"] = rx; r["ArasTxColor"] = tx;
        B("ArasRxSoftBrush", A(rxBase, 36)); B("ArasTxSoftBrush", A(txBase, 36));
        if (!ios) { B("ArasRxBrush", rx); B("ArasTxBrush", tx); }
        r["ArasDialogTintColor"] = canvas;
        r["ArasHeroSurfaceBrush"] = Ramp(heroTop, ios ? C("#171920") : card, ios ? C("#14151A") : lower);
        r["ArasActionShadow"] = new BoxShadows(new BoxShadow { OffsetY = 4, Blur = 13, Color = A(t.IsLight ? primary : Colors.Black, 43) });
        r["ArasWindowScrimBrush"] = new SolidColorBrush(A(t.IsLight ? C("#181C23") : Colors.Black, 146));
        S("SemiColorPrimaryPointerover", hoverAccent); S("SemiColorPrimaryActive", pressAccent);
        S("SemiColorFocusBorder", focus);
        S("SemiColorSuccess", good); S("SemiColorSuccessPointerover", good); S("SemiColorSuccessActive", good);
        S("SemiColorSuccessLight", A(successBase, 32)); S("SemiColorSuccessLightPointerover", A(successBase, 43));
        S("SemiColorSuccessLightActive", A(successBase, 58)); S("SemiColorSuccessDisabled", A(successBase, 92));
        S("SemiColorText2", secondaryText); S("SemiColorText3", subtle);

        var switchOn = ios ? C("#34C759") : Accessible(accent, 3, surfaces);
        B("ArasSwitchOnBrush", switchOn);
        B("ArasSwitchHoverBrush", ios ? C("#3CD263") : BlendColor(ink, switchOn, .08));
        B("ArasSwitchPressBrush", ios ? C("#2EB350") : BlendColor(ink, switchOn, .15));
        var switchOff = ios ? C("#3A3A3F") : BlendColor(ink, secondary, t.IsLight ? .32 : .25);
        if (t.IsLight)
        {
            // Semi 12's SimpleToggleSwitch reads *ContainerUnChecked* from its template,
            // not the generic ToggleSwitchUncheckedBackground alias. Keep the stock dark
            // skins, all checked/disabled states, hit targets and knob movement untouched.
            switchOff = Accessible(BlendColor(primary, card, .46), 3.15, surfaces);
            r.ThemeDictionaries[Avalonia.Styling.ThemeVariant.Light] = new ResourceDictionary
            {
                ["ToggleSwitchContainerUnCheckedDefaultBackground"] = new SolidColorBrush(switchOff),
                ["ToggleSwitchContainerUnCheckedPointeroverBackground"] = new SolidColorBrush(BlendColor(primary, switchOff, .10)),
                ["ToggleSwitchContainerUnCheckedPressedBackground"] = new SolidColorBrush(BlendColor(primary, switchOff, .18))
            };
        }
        B("ArasSwitchOffBrush", switchOff);
        var knob = Contrast(Colors.White, switchOn) >= 3 ? Colors.White :
            ios ? C("#12381C") : Colors.Black;
        B("ToggleSwitchCheckedKnobFill", knob);

        if (!ios)
        {
            B("ArasCardBgBrush", card); B("ArasCardHoverBrush", hovered); B("ArasSecondarySurfaceBrush", secondary);
            B("ArasTertiarySurfaceBrush", raised); B("ArasHairlineBrush", A(ink, t.IsLight ? (byte)27 : (byte)22));
            B("ArasSeparatorBrush", A(ink, t.IsLight ? (byte)44 : (byte)36));
            r["ArasGlassCardBrush"] = Ramp(upper, card, lower);
            B("ArasGlassPopupBrush", raised); B("ArasGlassElevatedBrush", raised);
            B("ArasGlassBorderBrush", A(ink, 41));
            B("ArasHoverBgBrush", A(accent, 27));
            r["ArasLgConnectedTintColor"] = A(good, 84); r["ArasLgConnectedSurfaceColor"] = A(good, 70);
            B("ArasServerCardBgBrush", card); B("ArasServerCardBorderBrush", A(ink, 32));
            B("ArasServerCardHoverBgBrush", hovered); B("ArasServerCardHoverBorderBrush", A(focus, 100));
            B("ArasServerCardPressedBgBrush", selected); B("ArasServerCardSelectedTitleBrush", primary);
            r["ArasServerCardSelectedBgBrush"] = Ramp(selected, BlendColor(selected, card, .84), BlendColor(selected, card, .63));
            B("ArasServerCardSelectedBorderBrush", focus); B("ArasServerCardSelectedHoverBgBrush", selected);
            B("ArasServerCardSelectedHoverBorderBrush", accentText); r["ArasServerCardSelectSheenBrush"] = Brushes.Transparent;
            B("ArasNavFgBrush", secondaryText); B("ArasNavHoverFgBrush", primary);
            B("ArasNavHoverBgBrush", A(ink, 18)); r["ArasNavHoverBorderBrush"] = Brushes.Transparent;
            B("ArasNavActiveIconBrush", accentText); B("ArasNavActiveFgBrush", accentText);
            B("ArasNavActiveBgBrush", selected); r["ArasNavActiveBorderBrush"] = Brushes.Transparent;
            B("MenuFlyoutBackground", raised); B("FlyoutBackground", raised); B("ComboBoxPopupBackground", raised);
            // Do not tint shadow edges cyan on warm or monochrome skins.
            r["ArasServerBubbleSelectedShadow"] = r["ArasActionShadow"];
            r["ArasV2BoxRowSelectedShadow"] = r["ArasActionShadow"];
        }
        else
        {
            // Resting Crystal Glass is protected. Nudge its small blue label only as far as
            // needed to be legible on its tinted navigation pill.
            B("ArasNavActiveFgBrush", accentText);
        }
    }
}
