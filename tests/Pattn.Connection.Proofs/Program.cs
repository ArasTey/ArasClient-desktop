using System;
using ArasClient.Desktop.Common;

var phases = new int[12];
var assertions = 0;
void Require(bool condition, string message, int mask)
{
    assertions++;
    if (!condition) throw new InvalidOperationException($"State {mask:x}: {message}");
}

for (var mask = 0; mask < 1 << 11; mask++)
{
    bool B(int bit) => (mask & (1 << bit)) != 0;
    var input = new PattnConnectionPhaseRules.Observations(B(0), B(1), B(2), B(3), B(4), B(5),
        B(6), B(7), B(8), B(9), B(10));
    var phase = PattnConnectionPhaseRules.Decide(input);
    phases[(int)phase]++;
    var settled = input.Initialized && !input.Stopping && !input.Loading;
    var definitelyVerified = settled && input.Running && input.Verified;
    Require((phase == PattnConnectionPhase.Verified) == definitelyVerified,
        "Only live, source-verified state yields success, and pending reload/stop owns the foreground", mask);
    Require((PattnConnectionPhaseRules.Key(phase) == "connected") == definitelyVerified,
        "Unverified process never gets a connected title", mask);
    Require((phase == PattnConnectionPhase.Initializing) == !input.Initialized, "Initialization precedence", mask);
    Require((phase == PattnConnectionPhase.Disconnecting) == (input.Initialized && input.Stopping),
        "Stop precedence", mask);
    Require((phase == PattnConnectionPhase.Connecting) ==
        (input.Initialized && !input.Stopping && input.Loading && !input.Restarting), "Startup mapping", mask);
    Require((phase == PattnConnectionPhase.Restarting) ==
        (input.Initialized && !input.Stopping && input.Loading && input.Restarting), "Reload mapping", mask);
    Require((phase == PattnConnectionPhase.Running) ==
        (settled && input.Running && !input.Verified), "Running without probe", mask);
    Require((phase == PattnConnectionPhase.DependencyUnavailable) ==
        (settled && !input.Starting && !input.Running && input.HasSelection && input.DependencyMissing),
        "Observed dependency absence is not called generic failure", mask);
    Require((phase == PattnConnectionPhase.Cancelled) ==
        (settled && !input.Starting && !input.Running && input.HasSelection && !input.DependencyMissing && input.Cancelled),
        "Cancellation isn't success or failure", mask);
}
foreach (var state in Enum.GetValues<PattnConnectionPhase>())
{
    Require(phases[(int)state] > 0,$"Unreachable presentation state: {state}",0);
    Console.WriteLine($"{state,-24} {phases[(int)state],4} projections");
}
Console.WriteLine($"PASS: {1<<11} synthetic typed observations and {assertions:N0} assertions; no process or network.");
