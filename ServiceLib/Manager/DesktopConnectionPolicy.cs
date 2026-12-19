namespace ServiceLib.Manager;

/// <summary>Avalonia's explicit-connect shell shares ServiceLib with other front ends. Their startup policy is unchanged.</summary>
public static class DesktopConnectionPolicy
{
    public static bool UseExplicitConnect { get; set; }
    public static bool CanRefresh(bool explicitOnly, bool running, bool stopping) =>
        !stopping && (!explicitOnly || running);
}
