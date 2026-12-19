using ArasClient.Desktop.Motion;

// Deliberately exercises the production scalar implementation, not a reimplementation.
// No backend, display, network, sleeps, package dependencies or real user data.
int assertions = 0;
void Check(bool yes, string message) { ++assertions; if (!yes) throw new Exception(message); }
void Near(double a, double b, double epsilon, string message) =>
    Check(double.IsFinite(a) && double.IsFinite(b) && Math.Abs(a - b) <= epsilon, $"{message}: {a} ≠ {b}");
void Rest(ArasSpring s, double value)
{
    Near(s.Value, value, 0, "exact rest"); Near(s.Velocity, 0, 0, "rest velocity");
    Check(!s.IsRunning, "no more frames at rest");
}
int[] rates = [30, 60, 75, 90, 120, 144, 165];
MotionSpec[] specs = [ArasMotionTokens.Press, ArasMotionTokens.Release, ArasMotionTokens.Hover,
    ArasMotionTokens.Selection, ArasMotionTokens.Toggle, ArasMotionTokens.Navigation,
    ArasMotionTokens.Page, ArasMotionTokens.Menu, ArasMotionTokens.Dialog,
    ArasMotionTokens.Theme, ArasMotionTokens.Connection];

foreach (var spec in specs)
foreach (var rate in rates)
{
    var change = new ArasSpring(-24); change.To(90, spec);
    Near(change.Value, -24, 0, "continuous start"); Near(change.Velocity, 0, 0, "stationary start");
    var once = change; var n = 1;
    while (n / (double)rate < spec.Milliseconds / 1000 * .78)
    {
        change.Step(1.0 / rate);
        once = new(-24); once.To(90, spec); once.Step(n / (double)rate);
        Near(change.Value, once.Value, 1e-9, "independent of sampling frequency");
        Near(change.Velocity, once.Velocity, 1e-7, "independent velocity");
        ++n;
    }
    for (int i = 0; i < 1000 && change.Step(1d / rate); i++) { }
    Rest(change, 90);
}

foreach (var spec in specs)
{
    var s = new ArasSpring(0); s.To(250, spec); s.Step(.03);
    var (x, v) = (s.Value, s.Velocity);
    s.To(-15, spec);
    Near(s.Value, x, 0, "interruption preserves position"); Near(s.Velocity, v, 0, "interruption preserves velocity");
    s.To(-15, spec); Near(s.Velocity, v, 0, "same target does not reset");
    s.Step(.00000001);
    Near((s.Value - x) / .00000001, v, 1.0, "initial derivative matches previous direction");
    s.Step(20); Rest(s, -15);
    s.To(.125, spec); s.Step(.013); s.Snap(77); s.Step(20); Rest(s, 77);
    s.To(9, new MotionSpec(0, .9)); Rest(s, 9);
    s.To(3, spec); s.Step(0); s.Step(-.01); s.Step(double.NaN); Near(s.Value, 9, 0, "ignore nonadvancing time");
    s.Step(double.PositiveInfinity); Rest(s, 3);
}
var critical = new ArasSpring(10); critical.To(-1, new(300, 1));
for (int i = 0; i < 550; ++i)
{
    var old = critical.Value; critical.Step(.001);
    Check(critical.Value <= old && critical.Value >= -1, "critically damped step overshot");
}
var repeated = new ArasSpring(5); var rng = new Random(88);
for (int i = 0; i < 10000; ++i)
{
    var v = repeated.Velocity; var x = repeated.Value;
    repeated.To(rng.NextDouble() * 100 - 50, specs[i % specs.Length]);
    Near(repeated.Velocity, v, 0, "rapid retarget velocity"); Near(repeated.Value, x, 0, "rapid retarget position");
    repeated.Step(rng.NextDouble() / 60); Check(double.IsFinite(repeated.Value + repeated.Velocity), "finite during churn");
}
repeated.Step(2); Rest(repeated, repeated.Target);
var same = new ArasSpring(1); same.To(1, ArasMotionTokens.Release); Rest(same, 1);
var oldFrames = 0; var newFrames = 0;
var oldRoot = new ArasFrameLease(() => ++oldFrames);
Check(oldRoot.TryQueue() && !oldRoot.TryQueue(), "one callback maximum per root");
var delayed = oldRoot.Deliver;
oldRoot.Cancel();
var newRoot = new ArasFrameLease(() => ++newFrames);
Check(newRoot.TryQueue(), "reattaching to a different root never waits for the old window's queue");
delayed(TimeSpan.Zero);
Check(oldFrames == 0 && newFrames == 0 && !newRoot.TryQueue(), "stale callback cannot clear new root ticket");
newRoot.Deliver(TimeSpan.Zero); newRoot.Deliver(TimeSpan.Zero);
Check(newFrames == 1 && newRoot.TryQueue(), "current frame consumed exactly once; can queue again");
newRoot.Cancel(); newRoot.Deliver(TimeSpan.Zero);
Check(newFrames == 1 && !newRoot.TryQueue(), "canceled callbacks cannot be revived");
Console.WriteLine($"PASS: {assertions} scalar/frame-lifecycle assertions; {rates.Length} simulated refresh rates, {specs.Length} tokens, 10000 seeded reversals. Native display timing not measured by this test.");
