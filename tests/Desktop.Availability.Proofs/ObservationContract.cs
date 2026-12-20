// The proof exercises the production display gate, not an app, a VPN process, or a network.
namespace ServiceLib.Manager;

public enum DesktopCoreOperation { Idle, Loading, Stopping }

public readonly record struct DesktopCoreObservation(long Epoch, string? ProfileId,
    DateTimeOffset? StartedUtc, bool IsRunning, bool IsTunRunning, bool IsInitialized,
    DesktopCoreOperation Operation, bool LoadingReplacesRunningCore, string? MissingDependencyForProfile);
