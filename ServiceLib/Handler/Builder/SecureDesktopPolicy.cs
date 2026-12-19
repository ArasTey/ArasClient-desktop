namespace ServiceLib.Handler.Builder;

/// <summary>
/// Fail-closed boundary for the secure desktop preview. Decisions do not resolve DNS or start a process.
/// Opaque outbound definitions remain unavailable; the Linux x64 cores are checked against their pinned hashes.
/// </summary>
public static class SecureDesktopPolicy
{
    public static bool AetherEnabled => true;

    // Exact packaged Linux x64 executables, independently sourced from the official releases.
    // No fallback to a user's other core folder, PATH, or an alternate dependency.
    public const string XrayLinuxX64Sha256 = "e87bce586acdb9136aa5b1f1d9c8db9f1ea1d145b6d86368c7f6f662f9f6a66d";
    public const string SingboxLinuxX64Sha256 = "ad30edb02d7341fdadc7ec9d84e4a31206a001c6a6f99347bac3c3d1a18de39a";

    public static string? CheckCoreFile(ECoreType type, string path)
    {
        if (type == ECoreType.aether && !AetherEnabled)
        {
            return AetherUnavailable;
        }

        if (type is not (ECoreType.Xray or ECoreType.sing_box))
        {
            return null;
        }

        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
        {
            // The pinned hashes cover only the packaged Linux x64 executables. Other
            // platforms run the official core archives installed through the updater.
            return null;
        }

        var expected = type == ECoreType.Xray ? XrayLinuxX64Sha256 : SingboxLinuxX64Sha256;
        try
        {
            using var file = File.OpenRead(path);
            if (string.Equals(Convert.ToHexString(SHA256.HashData(file)), expected, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Missing, unreadable or altered payload is a refusal, not a reason to try another source.
        }

        return $"The {type} executable does not match this build's verified package.";
    }

    public static string AetherUnavailable => "Aether is unavailable in this verified build.";
    public static string OpaqueConfigUnavailable => "Raw profiles, raw outbounds and full configuration templates are unavailable in this verified build.";
    public static string EncryptedTransportRequired => "VLESS and Trojan profiles must use TLS or REALITY in this verified build.";

    public static string? CheckProfile(ProfileItem item, ECoreType coreType)
    {
        if (!AetherEnabled && (item.ConfigType == EConfigType.Aether || coreType == ECoreType.aether))
        {
            return AetherUnavailable;
        }

        if (item.ConfigType is EConfigType.Custom or EConfigType.Outbound
            || !string.IsNullOrWhiteSpace(item.EchOutbound))
        {
            return OpaqueConfigUnavailable;
        }

        if (item.ConfigType is (EConfigType.VLESS or EConfigType.Trojan)
            && item.StreamSecurity is not (Global.StreamSecurity or Global.StreamSecurityReality))
        {
            return EncryptedTransportRequired;
        }

        return null;
    }

    public static string? CheckContext(CoreConfigContext context)
    {
        if (context.FullConfigTemplate is { Enabled: true } || context.CustomOutboundContent.Count != 0
            || context.EchOutbounds.Count != 0)
        {
            return OpaqueConfigUnavailable;
        }

        var blocked = CheckProfile(context.Node, context.RunCoreType);
        if (blocked != null)
        {
            return blocked;
        }

        foreach (var profile in context.AllProxiesMap.Values)
        {
            blocked = CheckProfile(profile, context.RunCoreType);
            if (blocked != null)
            {
                return blocked;
            }
        }

        return null;
    }
}
