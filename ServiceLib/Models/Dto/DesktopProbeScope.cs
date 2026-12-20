using ServiceLib.Manager;

namespace ServiceLib.Models.Dto;

/// <summary>A status observation belongs to one owned live session and one selected profile.</summary>
internal readonly record struct DesktopProbeScope(long Epoch, string ProfileId)
{
    internal static DesktopProbeScope? Capture(DesktopCoreObservation core, string? selection)
    {
        if (!core.IsRunning || core.Epoch == 0 || core.Operation != DesktopCoreOperation.Idle ||
            string.IsNullOrWhiteSpace(selection) || !string.Equals(core.ProfileId, selection, StringComparison.Ordinal))
            return null;
        return new(core.Epoch, selection);
    }

    internal bool IsCurrent(DesktopCoreObservation core, string? selection, long request, long latest) =>
        request == latest && Capture(core, selection) == this;

    internal bool Matches(bool running, long epoch, string? selectedProfile) =>
        running && Epoch == epoch && string.Equals(ProfileId, selectedProfile, StringComparison.Ordinal);
}
