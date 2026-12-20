namespace ServiceLib.Manager;

public sealed class AppManager
{
    #region Property

    private static readonly Lazy<AppManager> _instance = new(() => new());
    private static Config CurrentConfig => ConfigState.Instance.Current;
    private int? _statePort;
    private int? _statePort2;
    public static AppManager Instance => _instance.Value;
    public IWindowDialog WindowDialog { get; set; } = null!;

    public int StatePort
    {
        get
        {
            _statePort ??= Utils.GetFreePort(GetLocalPort(EInboundProtocol.api));
            return _statePort.Value;
        }
    }

    public int StatePort2
    {
        get
        {
            _statePort2 ??= Utils.GetFreePort(GetLocalPort(EInboundProtocol.api2));
            return _statePort2.Value + (CurrentConfig.TunModeItem.EnableTun ? 1 : 0);
        }
    }

    public string LinuxSudoPwd { get; set; }

    public bool ShowInTaskbar { get; set; }

    public ECoreType RunningCoreType { get; set; }

    public bool IsRunningCore(ECoreType type)
    {
        switch (type)
        {
            case ECoreType.Xray when RunningCoreType is ECoreType.Xray or ECoreType.v2fly or ECoreType.v2fly_v5:
            case ECoreType.sing_box when RunningCoreType is ECoreType.sing_box or ECoreType.mihomo:
                return true;

            default:
                return false;
        }
    }

    public Dictionary<ECoreType, string> LastCheckUpdateResults { get; set; } = new();

    public void SetLastCheckUpdateResult(ECoreType coreType, string result)
    {
        LastCheckUpdateResults[coreType] = result;
    }

    #endregion Property

    #region App

    public bool InitApp()
    {
        // An explicit per-user store must not probe or create files in the install directory.
        if (Environment.GetEnvironmentVariable(Global.LocalAppData) != "1" && !Utils.HasWritePermission())
        {
            Environment.SetEnvironmentVariable(Global.LocalAppData, "1", EnvironmentVariableTarget.Process);
        }

        Logging.Setup();
        if (ConfigTextHandler.Init() != true)
        {
            return false;
        }
        Thread.CurrentThread.CurrentUICulture = new(CurrentConfig.UiItem.CurrentLanguage);

        //Under Win10
        if (Utils.IsWindows() && Environment.OSVersion.Version.Major < 10)
        {
            Environment.SetEnvironmentVariable("DOTNET_EnableWriteXorExecute", "0", EnvironmentVariableTarget.User);
        }

        SQLiteHelper.Instance.CreateTable<SubItem>();
        SQLiteHelper.Instance.CreateTable<ProfileItem>();
        SQLiteHelper.Instance.CreateTable<ServerStatItem>();
        SQLiteHelper.Instance.CreateTable<RoutingItem>();
        SQLiteHelper.Instance.CreateTable<ProfileExItem>();
        SQLiteHelper.Instance.CreateTable<DNSItem>();
        SQLiteHelper.Instance.CreateTable<FullConfigTemplateItem>();
#pragma warning disable CS0618
        SQLiteHelper.Instance.CreateTable<ProfileGroupItem>();
#pragma warning restore CS0618
        return true;
    }

    public bool InitComponents()
    {
        // Legacy shells retain their synchronous bootstrap API. The Avalonia shell
        // takes the async path and overlaps this work with platform initialization.
        Task.Run(InitComponentsAsync).GetAwaiter().GetResult();
        return true;
    }

    public async Task InitComponentsAsync()
    {
        DesktopSessionTrace.Mark("component-setup-begin");
        Logging.SaveLog($"{Global.AppName} start up | {Utils.GetRuntimeInfo()}");
        Logging.LoggingEnabled(CurrentConfig.GuiItem.EnableLog);

        // State ports and migrations are kept ordered; no racing database writers.
        _ = StatePort;
        _ = StatePort2;
        await ConfigDbHandler.MigrateSubItemTypes().ConfigureAwait(false);
        await ConfigDbHandler.MigrateProfileExtra().ConfigureAwait(false);
        await ConfigDbHandler.MigrateRoutingRuleFinal().ConfigureAwait(false);
        await ConfigDbHandler.MigrateRoutingRuleConditions().ConfigureAwait(false);
        await ConfigTextHandler.MigrateConfigText().ConfigureAwait(false);

        // PattN: resolve old routing-source names after migrating configuration text.
        ConfigTextHandler.MigrateIranSources(CurrentConfig.RoutingBasicItem);
        DesktopSessionTrace.Mark("component-setup-ready");
    }

    public bool Reset()
    {
        _statePort = null;
        _statePort2 = null;
        return true;
    }

    public async Task AppExitAsync(bool needShutdown)
    {
        try
        {
            Logging.SaveLog("AppExitAsync Begin");

            if (DesktopConnectionPolicy.UseExplicitConnect)
            {
                try { await ViewModels.StatusBarViewModel.Instance.ReleaseDesktopProxyAsync(); }
                catch (Exception ex) { Logging.SaveLog(nameof(AppExitAsync), ex); } // still stop the owned core
            }
            else await SysProxyHandler.UpdateSysProxy(CurrentConfig, true);
            AppEvents.AppExitRequested.Publish();
            await Task.Delay(50); //Wait for AppExitRequested to be processed

            await ConfigTextHandler.SaveConfig();
            await ProfileExManager.Instance.SaveTo();
            await StatisticsManager.Instance.SaveTo();
            await CoreManager.Instance.CoreStop();
            // PattN: a scan, latency test or WARP key run of the Aether core still going
            await AetherCoreManager.Instance.StopAllAsync();
            StatisticsManager.Instance.Close();

            Logging.SaveLog("AppExitAsync End");
        }
        catch { }
        finally
        {
            if (needShutdown)
            {
                Shutdown(false);
            }
        }
    }

    public void Shutdown(bool byUser)
    {
        AppEvents.ShutdownRequested.Publish(byUser);
    }

    public async Task RebootAsAdmin()
    {
        ProcUtils.RebootAsAdmin();
        await AppManager.Instance.AppExitAsync(true);
    }

    #endregion App

    #region Config

    public int GetLocalPort(EInboundProtocol protocol)
    {
        var localPort = CurrentConfig.Inbound.FirstOrDefault(t => t.Protocol == nameof(EInboundProtocol.socks))?.LocalPort ?? 10808;
        return localPort + (int)protocol;
    }

    #endregion Config

    #region Core Type

    public List<string> GetShadowsocksSecurities(ProfileItem profileItem)
    {
        var coreType = GetCoreType(profileItem, EConfigType.Shadowsocks);
        switch (coreType)
        {
            case ECoreType.v2fly:
                return Global.SsSecurities;

            case ECoreType.Xray:
                return Global.SsSecuritiesInXray;

            case ECoreType.sing_box:
                return Global.SsSecuritiesInSingbox;
        }
        return Global.SsSecuritiesInSingbox;
    }

    public ECoreType GetCoreType(ProfileItem? profileItem, EConfigType eConfigType)
    {
        if (profileItem?.CoreType != null)
        {
            return (ECoreType)profileItem.CoreType;
        }

        var item = CurrentConfig.CoreTypeItem?.FirstOrDefault(it => it.ConfigType == eConfigType);
        return item?.CoreType ?? ECoreType.Xray;
    }

    #endregion Core Type
}
