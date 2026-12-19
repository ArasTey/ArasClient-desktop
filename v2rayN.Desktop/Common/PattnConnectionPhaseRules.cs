namespace ArasClient.Desktop.Common;

internal enum PattnConnectionPhase
{
    Initializing, NoProfile, Disconnected, Starting, Connecting, Running, Verified,
    Disconnecting, Restarting, Failed, Cancelled, DependencyUnavailable
}

/// <summary>Pure presentation precedence. Facts and command results are supplied by PattN.</summary>
internal static class PattnConnectionPhaseRules
{
    internal readonly record struct Observations(bool Initialized, bool Stopping, bool Loading,
        bool Restarting, bool Starting, bool Running, bool Verified, bool HasSelection,
        bool DependencyMissing, bool Cancelled, bool Failed);

    internal static PattnConnectionPhase Decide(Observations input)
    {
        if (!input.Initialized) return PattnConnectionPhase.Initializing;
        if (input.Stopping) return PattnConnectionPhase.Disconnecting;
        if (input.Loading) return input.Restarting ? PattnConnectionPhase.Restarting : PattnConnectionPhase.Connecting;
        if (input.Starting && !input.Running) return PattnConnectionPhase.Starting;
        if (input.Running) return input.Verified ? PattnConnectionPhase.Verified : PattnConnectionPhase.Running;
        if (!input.HasSelection) return PattnConnectionPhase.NoProfile;
        if (input.DependencyMissing) return PattnConnectionPhase.DependencyUnavailable;
        if (input.Cancelled) return PattnConnectionPhase.Cancelled;
        if (input.Failed) return PattnConnectionPhase.Failed;
        return PattnConnectionPhase.Disconnected;
    }

    internal static string Key(PattnConnectionPhase phase) => phase switch
    {
        PattnConnectionPhase.Initializing => "initializing",
        PattnConnectionPhase.NoProfile => "select",
        PattnConnectionPhase.Starting => "starting",
        PattnConnectionPhase.Connecting => "connecting",
        PattnConnectionPhase.Running => "running",
        PattnConnectionPhase.Verified => "connected",
        PattnConnectionPhase.Disconnecting => "disconnecting",
        PattnConnectionPhase.Restarting => "restarting",
        PattnConnectionPhase.Failed => "failed",
        PattnConnectionPhase.Cancelled => "cancelled",
        PattnConnectionPhase.DependencyUnavailable => "dependencyUnavailable",
        _ => "disconnected"
    };
}
