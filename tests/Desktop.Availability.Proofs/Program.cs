using ServiceLib.Manager;
using ServiceLib.Models.Dto;

int checks = 0;
void Check(bool pass, string message)
{
    checks++;
    if (!pass) throw new InvalidOperationException(message);
}

var core = new DesktopCoreObservation(10, "fixture-a", null, true, false, true,
    DesktopCoreOperation.Idle, false, null);
var owned = DesktopProbeScope.Capture(core, "fixture-a")!.Value;
Check(owned.IsCurrent(core, "fixture-a", 500, 500), "Current live test");
Check(!owned.IsCurrent(core with { Epoch = 11 }, "fixture-a", 500, 500), "Reconnect, same profile");
Check(!owned.IsCurrent(core with { IsRunning = false }, "fixture-a", 500, 500), "Disconnect before UI publishes");
Check(!owned.IsCurrent(core with { Operation = DesktopCoreOperation.Stopping }, "fixture-a", 500, 500), "Stop in flight");
Check(!owned.IsCurrent(core with { Operation = DesktopCoreOperation.Loading }, "fixture-a", 500, 500), "Replacement still loading");
Check(!owned.IsCurrent(core, "fixture-b", 500, 500), "Same core, changed selection");
Check(!owned.IsCurrent(core, "fixture-a", 500, 501), "Superseded after HTTP completion");
Check(DesktopProbeScope.Capture(core with { IsRunning = false }, "fixture-a") is null, "No probe can begin disconnected");
Check(DesktopProbeScope.Capture(core with { Epoch = 0 }, "fixture-a") is null, "No owner generation");
Check(DesktopProbeScope.Capture(core, null) is null, "No selected profile");
Check(owned.Matches(true, 10, "fixture-a"), "Read current material/classic observation");
Check(!owned.Matches(false, 10, "fixture-a") && !owned.Matches(true, 11, "fixture-a") &&
    !owned.Matches(true, 10, "fixture-b"), "Stale country/ip cannot be rendered");
for (var cycle = 1; cycle <= 1000; cycle++)
{
    var current = core with { Epoch = cycle };
    var before = DesktopProbeScope.Capture(current, current.ProfileId)!.Value;
    Check(before.IsCurrent(current, current.ProfileId, cycle, cycle), "Stable observation");
    Check(!before.IsCurrent(current with { Epoch = cycle + 1 }, current.ProfileId, cycle, cycle), "Epoch wins");
    Check(!before.IsCurrent(current, current.ProfileId, cycle, cycle + 1), "Sequence wins");
}
Console.WriteLine($"PASS {checks} display ownership assertions. No backend, routing, or network was run.");
