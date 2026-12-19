namespace ServiceLib.Tests.Handler;

public sealed class SecureDesktopPolicyTests
{
    [Test]
    [Arguments(EConfigType.VLESS, ECoreType.Xray, "")]
    [Arguments(EConfigType.Trojan, ECoreType.Xray, "")]
    [Arguments(EConfigType.VLESS, ECoreType.sing_box, Global.None)]
    [Arguments(EConfigType.Trojan, ECoreType.sing_box, Global.None)]
    [Arguments(EConfigType.VLESS, ECoreType.Xray, "unrecognized")]
    public async Task RejectsUnencryptedTransport(EConfigType configType, ECoreType coreType, string security)
    {
        var node = Profile(configType, security);
        await SecureDesktopPolicy.CheckProfile(node, coreType).Should().BeEqualTo(SecureDesktopPolicy.EncryptedTransportRequired);
        await NodeValidator.Validate(node, coreType).Success.Should().BeFalse();
        var config = await CoreConfigHandler.GenerateClientConfig(Context(node, coreType), fileName: null);
        await config.Success.Should().BeFalse();
        await config.Msg.Should().BeEqualTo(SecureDesktopPolicy.EncryptedTransportRequired);
    }

    [Test]
    [Arguments(EConfigType.VLESS, ECoreType.Xray, Global.StreamSecurity)]
    [Arguments(EConfigType.VLESS, ECoreType.Xray, Global.StreamSecurityReality)]
    [Arguments(EConfigType.Trojan, ECoreType.sing_box, Global.StreamSecurity)]
    [Arguments(EConfigType.SOCKS, ECoreType.Xray, "")]
    public async Task KeepsTypedSecureProfiles(EConfigType configType, ECoreType coreType, string security) =>
        await (SecureDesktopPolicy.CheckProfile(Profile(configType, security), coreType) is null).Should().BeTrue();

    [Test]
    [Arguments(EConfigType.Custom)]
    [Arguments(EConfigType.Outbound)]
    [Arguments(EConfigType.Aether)]
    public async Task RejectsOpaqueOrUnverifiedProfileBeforeConfigGeneration(EConfigType configType)
    {
        var node = Profile(configType);
        var result = await CoreConfigHandler.GenerateClientConfig(Context(node, ECoreType.Xray), fileName: null);
        await result.Success.Should().BeFalse();
        await NodeValidator.Validate(node, ECoreType.Xray).Success.Should().BeFalse();
    }

    [Test]
    public async Task RejectsUnsafeChainMembersAndEnabledFullTemplates()
    {
        var context = Context(Profile(EConfigType.ProxyChain), ECoreType.Xray);
        context.AllProxiesMap.Add("synthetic", Profile(EConfigType.Trojan));
        await SecureDesktopPolicy.CheckContext(context).Should().BeEqualTo(SecureDesktopPolicy.EncryptedTransportRequired);
        var template = context with { FullConfigTemplate = new() { Enabled = true } };
        await SecureDesktopPolicy.CheckContext(template).Should().BeEqualTo(SecureDesktopPolicy.OpaqueConfigUnavailable);
    }

    [Test]
    [Arguments(ECoreType.v2rayN)]
    [Arguments(ECoreType.Xray)]
    [Arguments(ECoreType.sing_box)]
    [Arguments(ECoreType.aether)]
    public async Task BlocksUnsupportedRuntimeAndStockArtifactReplacements(ECoreType type)
    {
        await CoreInfoManager.Instance.IsCheckUpdateSupported(type).Should().BeFalse();
        await CoreInfoManager.Instance.GetCheckUpdateCoreTypes().Contains(type).Should().BeFalse();
    }

    [Test]
    [Arguments(ECoreType.Xray)]
    [Arguments(ECoreType.sing_box)]
    [Arguments(ECoreType.aether)]
    public async Task RejectsUnverifiedCoreFileBeforeReadingVersionOrLaunching(ECoreType type)
    {
        var temp = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(temp, "non-executable test marker");
            var result = CoreInfoManager.RunFileOf(new CoreInfo { CoreType = type }, temp, out var rejection);
            await result.Should().BeEqualTo(string.Empty);
            await string.IsNullOrEmpty(rejection).Should().BeFalse();
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private static ProfileItem Profile(EConfigType type, string security = "") => new()
    {
        ConfigType = type,
        Address = "synthetic.invalid",
        Port = 1443,
        StreamSecurity = security,
    };

    private static CoreConfigContext Context(ProfileItem node, ECoreType coreType) => new()
    {
        Node = node,
        RunCoreType = coreType,
    };
}
