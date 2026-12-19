namespace ArasClient.Desktop.Motion;

/// <summary>Perceptual settling time, not an official platform timing constant. A zero-duration spec snaps.</summary>
internal readonly record struct MotionSpec(double Milliseconds, double DampingRatio);

internal static class ArasMotionTokens
{
    public static readonly MotionSpec Press = new(86, .96), Release = new(190, .84),
        Hover = new(126, 1), Selection = new(175, 1), Toggle = new(215, .88),
        Navigation = new(264, .92), Page = new(225, 1), Menu = new(166, .98),
        Dialog = new(294, .98), Theme = new(206, 1), Connection = new(305, .92);
}

/// <summary>
/// One scalar, zero allocations. Closed-form damped oscillator, sampled in seconds from the
/// segment's retarget time. A new target inherits the last sampled position AND velocity.
/// Consumers call Step with measured time, not an assumed frame interval.
/// </summary>
internal struct ArasSpring
{
    private double _x0, _v0, _omega, _zeta, _duration, _elapsed, _scale;
    public double Value { get; private set; }
    public double Velocity { get; private set; }
    public double Target { get; private set; }
    public bool IsRunning { get; private set; }

    public ArasSpring(double initial) { this = default; Snap(initial); }

    public void Snap(double value)
    {
        if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
        Value = Target = value;
        Velocity = _elapsed = 0;
        IsRunning = false;
    }

    public void To(double target, MotionSpec spec)
    {
        if (!double.IsFinite(target)) throw new ArgumentOutOfRangeException(nameof(target));
        if (!double.IsFinite(spec.Milliseconds) || spec.Milliseconds <= 0) { Snap(target); return; }
        if (target == Target) return;

        Target = target;
        _x0 = Value - target;
        _v0 = Velocity;
        _elapsed = 0;
        _duration = Math.Clamp(spec.Milliseconds, 1, 10_000) / 1000;
        _zeta = double.IsFinite(spec.DampingRatio) ? Math.Clamp(spec.DampingRatio, .50, 1) : 1;
        _omega = 9.5 / (_duration * _zeta);
        _scale = Math.Max(Math.Abs(_x0), Math.Abs(_v0) / _omega);
        IsRunning = _scale > 1e-9;
        if (!IsRunning) Snap(target);
    }

    public bool Step(double elapsedSeconds)
    {
        if (!IsRunning || double.IsNaN(elapsedSeconds) || elapsedSeconds <= 0) return IsRunning;
        _elapsed += elapsedSeconds;
        if (_elapsed >= _duration * 1.65) { Snap(Target); return false; }

        var a = _zeta * _omega;
        var decay = Math.Exp(-a * _elapsed);
        double s, c;
        if (_zeta >= 1 - 1e-8) { s = _elapsed; c = 1; }
        else
        {
            var w = _omega * Math.Sqrt(1 - _zeta * _zeta);
            var phase = w * _elapsed;
            s = Math.Sin(phase) / w;
            c = Math.Cos(phase);
        }

        var offset = decay * (_x0 * c + (_v0 + a * _x0) * s);
        Velocity = decay * (_v0 * c - (a * _v0 + _omega * _omega * _x0) * s);
        Value = Target + offset;
        // Velocity and displacement must BOTH be quiet. Crossing the target is not a landing.
        // Mechanical energy monotonically decreases even around a change of direction.
        // A rectangular position/velocity threshold can briefly enter and then exit
        // its acceptance box, making the final result depend on frame cadence.
        var displacement = offset / _scale;
        var speed = Velocity / (_scale * _omega);
        if (displacement * displacement + speed * speed <= .0006 * .0006)
            Snap(Target);
        return IsRunning;
    }
}
