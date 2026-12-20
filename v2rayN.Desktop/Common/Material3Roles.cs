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
        var tonalRoles = MaterialPalette.ColorRoles();
        void Role(string name, params string[] brushAliases)
        {
            var color = Color.Parse(tonalRoles[name]);
            var brush = new ImmutableSolidColorBrush(color);
            resources["M3" + name + "Color"] = color;
            resources["M3" + name + "Brush"] = brush;
            foreach (var alias in brushAliases) resources[alias] = brush;
        }
        Role("Background", "ArasWindowBgBrush");
        Role("Surface", "ArasSecondarySurfaceBrush");
        Role("SurfaceContainerLowest");
        Role("SurfaceContainerLow");
        Role("SurfaceContainer", "ArasGlassCardBrush", "ArasCardBgBrush",
            "ArasServerCardBgBrush", "DataGridColumnHeaderBackground");
        Role("SurfaceContainerHigh", "ArasGlassElevatedBrush", "ArasGlassPopupBrush",
            "ArasTertiarySurfaceBrush", "ArasInputBgBrush", "ArasCardHoverBrush",
            "ArasServerCardHoverBgBrush", "MenuFlyoutBackground", "FlyoutBackground",
            "ComboBoxPopupBackground", "TextBoxDefaultBackground", "TextBoxPointeroverBackground",
            "TextBoxFocusBackground", "ComboBoxSelectorBackground", "ButtonDefaultBackground");
        Role("SurfaceContainerHighest", "ComboBoxSelectorPointeroverBackground",
            "ButtonDefaultPointeroverBackground", "DataGridColumnHeaderHoveredBackground");
        Role("Primary", "ArasAccentBrush", "ArasAccentTextBrush", "ArasFocusBrush",
            "ArasNavActiveBgBrush", "ArasSwitchOnBrush", "ToggleSwitchCheckedBackground",
            "ArasAccentOutlineBrush", "ArasServerCardSelectedBorderBrush");
        Role("OnPrimary", "ArasAccentFgBrush", "ArasNavActiveFgBrush",
            "ArasNavActiveIconBrush", "ToggleSwitchCheckedKnobFill");
        Role("PrimaryHover", "ArasAccentHoverBrush", "ArasSwitchHoverBrush",
            "ToggleSwitchCheckedPointeroverBackground", "ArasServerCardSelectedHoverBorderBrush");
        Role("PrimaryPressed", "ArasAccentPressedBrush", "ArasSwitchPressBrush",
            "ToggleSwitchCheckedPressedBackground");
        Role("PrimaryContainer", "ArasAccentSoftBrush", "ArasServerCardSelectedBgBrush",
            "ListBoxItemSelectedBackground", "DataGridRowSelectedBackground");
        Role("PrimaryContainerHover", "ArasServerCardSelectedHoverBgBrush");
        Role("OnPrimaryContainer", "ArasPillActiveFgBrush", "ArasServerCardSelectedTitleBrush");
        Role("OnSurface", "ArasTextPrimaryBrush", "ArasNavHoverFgBrush", "ButtonDefaultForeground");
        Role("OnSurfaceVariant", "ArasTextSecondaryBrush", "ArasNavFgBrush");
        Role("OnSurfaceMuted", "ArasTextTertiaryBrush");
        Role("Outline", "ArasControlLineBrush", "ArasPointerLineBrush",
            "ArasServerCardHoverBorderBrush", "ArasSwitchOffBrush");
        Role("OutlineVariant", "ArasSeparatorBrush", "ArasHairlineBrush",
            "ArasGlassBorderBrush", "ArasServerCardBorderBrush", "DataGridGridLinesBrush");
        Role("HoverLayer", "ArasHoverBgBrush", "ArasNavHoverBgBrush", "ListBoxItemPointeroverBackground", "DataGridRowHoveredBackground");
        Role("PressedLayer", "ArasAccentHoverSoftBrush", "ButtonDefaultPressedBackground");
        Role("DisabledContent");
        Role("DisabledContainer");
        Role("DisconnectedContainer", "ArasHeroSurfaceBrush", "ArasHeroCardBrush");
        Role("Disconnected", "ArasOrbDisconnectedBrush", "ArasStatusDisconnectedBrush");
        Role("OnDisconnected");
        Role("ConnectingContainer");
        Role("Connecting", "ArasStatusConnectingBrush");
        Role("OnConnecting");
        Role("ConnectedContainer", "ArasSuccessSoftBrush");
        Role("Connected", "ArasOrbConnectedBrush", "ArasStatusConnectedBrush");
        Role("OnConnected");
        Role("Success", "ArasTimerFgBrush", "ArasGreenBrush", "ArasSuccessEdgeBrush");
        Role("Warning", "ArasOrangeBrush", "ArasWarningEdgeBrush");
        Role("WarningContainer", "ArasWarningSoftBrush");
        Role("Error", "ArasRedBrush", "ArasDangerBrush", "ArasDangerEdgeBrush");
        Role("ErrorContainer", "ArasDangerSoftBrush");
        Role("OnError");
        Role("DownloadContainer", "ArasRxSoftBrush");
        Role("UploadContainer", "ArasTxSoftBrush");
        Role("Download", "ArasRxBrush", "ArasChartRxBrush");
        Role("Upload", "ArasTxBrush", "ArasChartTxBrush");
        Role("Scrim", "ArasWindowScrimBrush");
        Role("Transparent", "ArasOrbBezelBrush", "ArasOrbSpecularBrush",
            "ArasGlassHighlightBrush", "ArasNavActiveBorderBrush", "ArasNavHoverBorderBrush",
            "ArasHeroCardBorderBrush", "ArasAmbientOrb1Brush", "ArasAmbientOrb2Brush",
            "ArasAmbientOrb3Brush", "ArasServerCardSelectSheenBrush");

        // Install optional/new component roles in the same dictionary so menus and
        // separately hosted native sheets see the same semantic palette.
        foreach (var name in tonalRoles.Keys)
            if (!resources.ContainsKey("M3" + name + "Brush")) Role(name);

        resources["ArasServerCardPressedBgBrush"] = resources["M3PrimaryContainerHoverBrush"];
        resources["ArasPointerLineBrush"] = resources["M3PrimaryBrush"];
        resources["ToggleSwitchUncheckedBackground"] = resources["M3SurfaceContainerHighestBrush"];
        resources["ToggleSwitchUncheckedPointeroverBackground"] = resources["M3OutlineVariantBrush"];
        resources["ToggleSwitchUncheckedPressedBackground"] = resources["M3OutlineVariantBrush"];
        resources["ToggleSwitchKnobFill"] = resources["M3OnSurfaceBrush"];
        resources["M3TileRadius"] = new Avalonia.CornerRadius(18);
        resources["M3PillRadius"] = new Avalonia.CornerRadius(36);
        resources["M3FocusRingWidth"] = 2d;
        resources["M3TrafficStrokeWidth"] = 2.8d;
        resources["M3WindowHorizontalInset"] = 16d;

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
