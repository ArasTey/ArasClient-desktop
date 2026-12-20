namespace ServiceLib.Events;

public static class AppEvents
{
    public static readonly EventChannel<RxVoid> AddServerViaClipboardRequested = new();
    public static readonly EventChannel<EConfigType> AddServerRequested = new();
    public static readonly EventChannel<RxVoid> AetherKeysRequested = new();
    public static readonly EventChannel<RxVoid> AddServerViaScanRequested = new();
    public static readonly EventChannel<RxVoid> AddServerViaImageRequested = new();
    public static readonly EventChannel<bool> HasUpdateNotified = new();

    public static readonly EventChannel<ServerSpeedItem> DispatcherStatisticsRequested = new();

    // Desktop consumes typed notices; the legacy event remains for existing Windows clients.
    public static readonly EventChannel<UiNotice> DesktopNoticeRequested = new();
    public static readonly EventChannel<string> SendSnackMsgRequested = new();
    public static readonly EventChannel<string> SendMsgViewRequested = new();

    public static readonly EventChannel<RxVoid> AppExitRequested = new();
    public static readonly EventChannel<bool> ShutdownRequested = new();

    public static readonly EventChannel<ESysProxyType> SysProxyChangeRequested = new();
}
