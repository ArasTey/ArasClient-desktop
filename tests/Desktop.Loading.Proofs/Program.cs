using ArasClient.Desktop.Common;
using ServiceLib.Models.Dto;

var assertions = 0;
void Check(bool value, string message)
{
    if (!value) throw new Exception(message);
    assertions++;
}
var durations = new[] { 0,20,50,100,200,500,1000,3000 };
foreach (var ms in durations)
{
    var pending = new LocalFetchState(LocalFetchStage.Reading, false, 100);
    var before = AdaptiveLoading.Decide(pending.NeedsPlaceholder, true, Math.Max(0, ms - .01));
    Check(before.Show == (ms > AdaptiveLoading.ThresholdMilliseconds), $"first threshold boundary at {ms}ms");
    var ready = new LocalFetchState(LocalFetchStage.Ready, true);
    Check(AdaptiveLoading.Decide(ready.NeedsPlaceholder, true, ms) == (false, 0), "ready does not wait for a visual minimum");
    Check(AdaptiveLoading.Decide(pending.NeedsPlaceholder, false, ms) == (false, 0), "no hidden wake");
    var cached = pending with { HasSnapshot = true };
    Check(AdaptiveLoading.Decide(cached.NeedsPlaceholder, true, ms) == (false, 0), "cached refresh uses current content");
}
Check(AdaptiveLoading.Decide(true, true, 114.5) == (false, .5), "one shot only for remaining threshold");
Check(AdaptiveLoading.Decide(true, true, 115) == (true, 0), "static when threshold passed");
Check(default(LocalFetchState).BlocksPreviousContent, "unprepared is not empty");
Check(new LocalFetchState(LocalFetchStage.Failed).BlocksPreviousContent, "failed uncached stage must not expose old group");
Check(!new LocalFetchState(LocalFetchStage.Failed, true).BlocksPreviousContent, "failure retains valid same-group cache");

var random = new Random(212113);
for (int i=0; i<500; i++)
{
    // Model an old delayed callback that arrives after the request is superseded,
    // canceled or ready. The app adapter always reads current state at delivery.
    var elapsed = random.Next(0, 3001);
    var previous = new LocalFetchState(LocalFetchStage.Reading, false);
    var stage = (i % 4) switch
    {
        0 => LocalFetchStage.Cancelled, 1 => LocalFetchStage.Failed, 2 => LocalFetchStage.Ready,
        _ => LocalFetchStage.Preparing
    };
    var current = previous with { Stage = stage };
    Check(AdaptiveLoading.Decide(current.NeedsPlaceholder, random.Next(0,2) == 1, elapsed) == (false, 0),
        $"obsolete wake cannot show {stage} as loading");
}
Console.WriteLine($"{assertions} loading-policy checks passed (8 virtual-time profiles and 500 stale/cancelled delivery cases; UI renders tested separately).");
