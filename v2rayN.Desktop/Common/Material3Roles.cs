using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace ArasClient.Desktop.Common;

public static partial class ArasThemeManager
{
    // Material is opt-in. The dictionary is constructed once; aliases share immutable paints.
    // Styles switch as a unit rather than mutating the other palettes' brush instances.
    private static void ApplyMaterialRoles(IResourceDictionary resources)
    {
        // These override legacy geometry defaults only in the installed Material dictionary.
        resources["ArasMessageDialogRadius"] = new Avalonia.CornerRadius(28);
        resources["ArasMessageDialogInset"] = new Avalonia.Thickness(24);
        resources["ArasMessageDialogActionHeight"] = 44d;
        resources["ArasMessageDialogActionRadius"] = new Avalonia.CornerRadius(22);
        void Role(string name, string hex, params string[] brushAliases)
        {
            var color = Color.Parse(hex);
            var brush = new ImmutableSolidColorBrush(color);
            resources["M3" + name + "Color"] = color;
            resources["M3" + name + "Brush"] = brush;
            foreach (var alias in brushAliases) resources[alias] = brush;
        }
        Role("Background", "#101317", "ArasWindowBgBrush");
        Role("Surface", "#15181D", "ArasSecondarySurfaceBrush");
        Role("SurfaceContainerLowest", "#0D1014");
        Role("SurfaceContainerLow", "#191C22");
        Role("SurfaceContainer", "#20242C", "ArasGlassCardBrush", "ArasCardBgBrush",
            "ArasServerCardBgBrush", "DataGridColumnHeaderBackground");
        Role("SurfaceContainerHigh", "#282D36", "ArasGlassElevatedBrush", "ArasGlassPopupBrush",
            "ArasTertiarySurfaceBrush", "ArasInputBgBrush", "ArasCardHoverBrush",
            "ArasServerCardHoverBgBrush", "MenuFlyoutBackground", "FlyoutBackground",
            "ComboBoxPopupBackground", "TextBoxDefaultBackground", "TextBoxPointeroverBackground",
            "TextBoxFocusBackground", "ComboBoxSelectorBackground", "ButtonDefaultBackground");
        Role("SurfaceContainerHighest", "#333843", "ComboBoxSelectorPointeroverBackground",
            "ButtonDefaultPointeroverBackground", "DataGridColumnHeaderHoveredBackground");
        Role("Primary", "#B7B4FF", "ArasAccentBrush", "ArasAccentTextBrush", "ArasFocusBrush",
            "ArasNavActiveBgBrush", "ArasSwitchOnBrush", "ToggleSwitchCheckedBackground",
            "ArasAccentOutlineBrush", "ArasServerCardSelectedBorderBrush");
        Role("OnPrimary", "#27205A", "ArasAccentFgBrush", "ArasNavActiveFgBrush",
            "ArasNavActiveIconBrush", "ToggleSwitchCheckedKnobFill");
        Role("PrimaryHover", "#C8C6FF", "ArasAccentHoverBrush", "ArasSwitchHoverBrush",
            "ToggleSwitchCheckedPointeroverBackground", "ArasServerCardSelectedHoverBorderBrush");
        Role("PrimaryPressed", "#A5A1F3", "ArasAccentPressedBrush", "ArasSwitchPressBrush",
            "ToggleSwitchCheckedPressedBackground");
        Role("PrimaryContainer", "#37316F", "ArasAccentSoftBrush", "ArasServerCardSelectedBgBrush",
            "ListBoxItemSelectedBackground", "DataGridRowSelectedBackground");
        Role("PrimaryContainerHover", "#494579", "ArasServerCardSelectedHoverBgBrush");
        Role("OnPrimaryContainer", "#E4DFFF", "ArasPillActiveFgBrush", "ArasServerCardSelectedTitleBrush");
        Role("OnSurface", "#F1F0F7", "ArasTextPrimaryBrush", "ArasNavHoverFgBrush", "ButtonDefaultForeground");
        Role("OnSurfaceVariant", "#C6C7D2", "ArasTextSecondaryBrush", "ArasNavFgBrush");
        Role("OnSurfaceMuted", "#B4B7C4", "ArasTextTertiaryBrush");
        Role("Outline", "#9396A3", "ArasControlLineBrush", "ArasPointerLineBrush",
            "ArasServerCardHoverBorderBrush", "ArasSwitchOffBrush");
        Role("OutlineVariant", "#454954", "ArasSeparatorBrush", "ArasHairlineBrush",
            "ArasGlassBorderBrush", "ArasServerCardBorderBrush", "DataGridGridLinesBrush");
        Role("HoverLayer", "#14F1F0F7", "ArasHoverBgBrush", "ArasNavHoverBgBrush", "ListBoxItemPointeroverBackground", "DataGridRowHoveredBackground");
        Role("PressedLayer", "#23B7B4FF", "ArasAccentHoverSoftBrush", "ButtonDefaultPressedBackground");
        Role("DisabledContent", "#888B96");
        Role("DisabledContainer", "#30343C");
        Role("DisconnectedContainer", "#232944", "ArasHeroSurfaceBrush", "ArasHeroCardBrush");
        Role("Disconnected", "#A4B3FF", "ArasOrbDisconnectedBrush", "ArasStatusDisconnectedBrush");
        Role("OnDisconnected", "#151C47");
        Role("ConnectingContainer", "#403323");
        Role("Connecting", "#FFE174", "ArasStatusConnectingBrush");
        Role("OnConnecting", "#352600");
        Role("ConnectedContainer", "#123A34", "ArasSuccessSoftBrush");
        Role("Connected", "#8CF5B0", "ArasOrbConnectedBrush", "ArasStatusConnectedBrush");
        Role("OnConnected", "#003922");
        Role("Success", "#74F4A0", "ArasTimerFgBrush", "ArasGreenBrush", "ArasSuccessEdgeBrush");
        Role("Warning", "#FFDD62", "ArasOrangeBrush", "ArasWarningEdgeBrush");
        Role("WarningContainer", "#403323", "ArasWarningSoftBrush");
        Role("Error", "#FFB4AB", "ArasRedBrush", "ArasDangerBrush", "ArasDangerEdgeBrush");
        Role("ErrorContainer", "#5A2025", "ArasDangerSoftBrush");
        Role("OnError", "#690005");
        Role("DownloadContainer", "#21354A", "ArasRxSoftBrush");
        Role("UploadContainer", "#382B49", "ArasTxSoftBrush");
        Role("Download", "#90BAFF", "ArasRxBrush", "ArasChartRxBrush");
        Role("Upload", "#D1A4FF", "ArasTxBrush", "ArasChartTxBrush");
        Role("Scrim", "#99000000", "ArasWindowScrimBrush");
        Role("Transparent", "#00000000", "ArasOrbBezelBrush", "ArasOrbSpecularBrush",
            "ArasGlassHighlightBrush", "ArasNavActiveBorderBrush", "ArasNavHoverBorderBrush",
            "ArasHeroCardBorderBrush", "ArasAmbientOrb1Brush", "ArasAmbientOrb2Brush",
            "ArasAmbientOrb3Brush", "ArasServerCardSelectSheenBrush");

        // Native Semi controls in sheets and separately hosted popups read either Color
        // or Brush tokens depending on the component. Supply both from the same role.
        void Semi(string id, string role)
        {
            resources["SemiColor" + id] = resources["M3" + role + "Color"];
            resources["SemiColor" + id + "Brush"] = resources["M3" + role + "Brush"];
        }
        Semi("Primary", "Primary"); Semi("PrimaryPointerover", "PrimaryHover");
        Semi("PrimaryActive", "PrimaryPressed"); Semi("FocusBorder", "Primary");
        Semi("PrimaryLight", "PrimaryContainer"); Semi("PrimaryLightHover", "PrimaryContainerHover");
        Semi("Background0", "Background"); Semi("Background1", "Surface");
        Semi("Background2", "SurfaceContainer"); Semi("Background3", "SurfaceContainerHigh");
        Semi("Background4", "SurfaceContainerHighest"); Semi("Border", "OutlineVariant");
        Semi("Text0", "OnSurface"); Semi("Text1", "OnSurface"); Semi("Text2", "OnSurfaceVariant"); Semi("Text3", "OnSurfaceMuted");
        Semi("Fill0", "SurfaceContainer"); Semi("Fill1", "SurfaceContainerHigh"); Semi("Fill2", "PrimaryContainer");
        Semi("Success", "Success"); Semi("SuccessLight", "ConnectedContainer");
        Semi("Warning", "Warning"); Semi("Danger", "Error"); Semi("DangerLight", "ErrorContainer");
        resources["ArasRxColor"] = resources["ArasChartRx"] = resources["M3DownloadColor"];
        resources["ArasTxColor"] = resources["ArasChartTx"] = resources["M3UploadColor"];
        resources["ArasDialogTintColor"] = resources["M3BackgroundColor"];
        resources["ArasLgSurfaceColor"] = resources["ArasLgBarSurfaceColor"] = resources["M3SurfaceContainerColor"];
        resources["ArasLgConnectedSurfaceColor"] = resources["M3ConnectedContainerColor"];
        foreach (var key in new[] { "ArasLgTintColor", "ArasLgAccentTintColor", "ArasLgConnectedTintColor", "ArasLgShadowColor" })
            resources[key] = Colors.Transparent;
        resources["ArasLgHighlightOpacity"] = 0d;
        foreach (var key in new[] {
            "ArasActionShadow", "ArasSubCardShadow", "ArasGlassBarShadow", "ArasSidebarShadow",
            "ArasActivityPanelShadow", "ArasEmptyStateShadow", "ArasBottomNavShadow", "ArasServerBubbleShadow",
            "ArasServerBubbleHoverShadow", "ArasServerBubbleSelectedShadow", "ArasV2BoxRowShadow",
            "ArasV2BoxRowHoverShadow", "ArasV2BoxRowSelectedShadow", "ArasOrbConnectedShadow", "ArasOrbDisconnectedShadow" })
            resources[key] = default(BoxShadows);
    }
}
