namespace ArasClient.Desktop.Motion;

internal enum OrbPose { Idle, Working, Verified, Rejected }

/// <summary>Visual channels only: it never owns or infers application connection state.</summary>
internal struct ArasOrbMotion
{
    internal readonly record struct Channels(double Orbit, double Busy, double Online, double Rejected,
        double Check, double DisabledInk, double InteractionInk);

    private static readonly MotionSpec MaterialMorph = new(470, .95);
    private static readonly MotionSpec CheckArrival = new(285, .98), CheckExit = new(173, 1);
    private ArasSpring _orbit, _busy, _online, _rejected, _check, _dim, _ink;

    internal OrbPose Pose { get; private set; }
    internal readonly Channels Value => new(_orbit.Value, _busy.Value, _online.Value, _rejected.Value,
        _check.Value, _dim.Value, _ink.Value);
    internal readonly Channels Velocity => new(_orbit.Velocity, _busy.Velocity, _online.Velocity,
        _rejected.Velocity, _check.Velocity, _dim.Velocity, _ink.Velocity);
    internal readonly bool IsRunning => _orbit.IsRunning || _busy.IsRunning || _online.IsRunning ||
        _rejected.IsRunning || _check.IsRunning || _dim.IsRunning || _ink.IsRunning;

    internal void Retarget(OrbPose pose, bool material, bool enabled, bool hover, bool down, bool snap)
    {
        Pose = pose;
        var working = pose == OrbPose.Working;
        var online = pose == OrbPose.Verified;
        var error = material && pose == OrbPose.Rejected;
        var shape = material ? MaterialMorph : ArasMotionTokens.Connection;
        Aim(ref _orbit, working || online ? 1 : 0, ArasMotionTokens.Connection, snap);
        Aim(ref _busy, working ? 1 : 0, shape, snap);
        Aim(ref _online, online ? 1 : 0, shape, snap);
        Aim(ref _rejected, error ? 1 : 0, shape, snap);
        Aim(ref _check, material && online ? 1 : 0, online ? CheckArrival : CheckExit, snap);
        Aim(ref _dim, material && !enabled && !working && !online && !error ? 1 : 0, ArasMotionTokens.Hover, snap);
        Aim(ref _ink, material && enabled ? down ? 28 : hover ? 15 : 0 : 0,
            down ? ArasMotionTokens.Press : ArasMotionTokens.Hover, snap);
    }

    private static void Aim(ref ArasSpring track, double target, MotionSpec spec, bool snap)
    {
        if (snap) track.Snap(target);
        else if (track.Target != target) track.To(target, spec);
    }

    internal void Step(double seconds)
    {
        _orbit.Step(seconds); _busy.Step(seconds); _online.Step(seconds); _rejected.Step(seconds);
        _check.Step(seconds); _dim.Step(seconds); _ink.Step(seconds);
    }
}
