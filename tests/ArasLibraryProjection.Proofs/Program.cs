using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using ServiceLib.Common;

static void Need(bool passed, string message)
{
    if (!passed) throw new InvalidOperationException(message);
}
static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
var random = new Random(5804);
var rows = Enumerable.Range(0, 10_000).Select(i =>
{
    var name = (i % 9) switch
    {
        0 => "فرانكفورت", 1 => "موبایل‌ تست", 2 => "München", 3 => "İstanbul",
        4 => "NA-US", 5 => "LON", 6 => "ＡＢＣ", 7 => "node", _ => "یی"
    };
    return new LibraryProjectionItem<int>(i, (i % 1400).ToString(CultureInfo.InvariantCulture), name,
        ProfileSearchText.Fold($"{name} TEST {i % 12}"), random.Next(4),
        new((LatencyState)(i % 7), i % 10 == 0 ? null : i % 19 + 1));
}).ToArray();
string[] orders = ["manual", "nameAsc", "nameDesc", "latencyAsc", "latencyDesc"];
string[] searches = ["", "ＴＥＳＴ", "موبایل تست", "فرانکفورت", "İ", "nOde", "LON 3", "does not exist"];
static IEnumerable<int> Reference(LibraryProjectionItem<int>[] rows, string[] tokens, bool reachable, string order, StringComparer comparer)
{
    var query = rows.Where(r => (!reachable || r.Latency.Valid) && ProfileSearchText.Matches(r.SearchKey, tokens));
    return (order switch
    {
        "latencyAsc" or "latencyDesc" => ProfileLatency.Order(query, r => r.Latency, r => r.PriorOrder, r => r.Id, order == "latencyAsc"),
        "nameAsc" => query.OrderBy(r => r.Name, comparer).ThenBy(r => r.Id, StringComparer.Ordinal),
        "nameDesc" => query.OrderByDescending(r => r.Name, comparer).ThenBy(r => r.Id, StringComparer.Ordinal),
        _ => query
    }).Select(r => r.Row);
}

var parity = 0;
foreach (var culture in new[] {"en-US", "tr-TR", "fa-IR"})
foreach (var order in orders)
foreach (var search in searches)
foreach (var reachable in new[] { false, true })
{
    var comparer = StringComparer.Create(CultureInfo.GetCultureInfo(culture), ignoreCase: true);
    var tokens = ProfileSearchText.Tokens(search);
    var actual = LibraryProjection.Build(rows, tokens, reachable, order, comparer, default);
    Need(actual.SequenceEqual(Reference(rows, tokens, reachable, order, comparer)),
        $"Order parity failed {culture}/{order}/{search}/{reachable}");
    parity++;
}
using (var cancel = new CancellationTokenSource())
{
    cancel.Cancel();
    try
    {
        _ = LibraryProjection.Build(rows, [], false, "manual", StringComparer.Ordinal, cancel.Token);
        throw new InvalidOperationException("Pre-cancelled build was not cancelled.");
    }
    catch (OperationCanceledException) { }
}

var latestEntered = Signal();
var allowWorkerExit = Signal();
var queuedDispatch = new ConcurrentQueue<Action>();
var dispatchReady = Signal();
var committed = new ConcurrentQueue<int>();
var errors = new ConcurrentQueue<Exception>();
var workerRuns = 0;
var active = 0;
var largestActive = 0;
var worker = new LatestLibraryProjection<int, int>(
    (i, token) =>
    {
        var n = Interlocked.Increment(ref active);
        if (n > largestActive) largestActive = n;
        Interlocked.Increment(ref workerRuns);
        try
        {
            if (i == 0)
            {
                latestEntered.TrySetResult();
                allowWorkerExit.Task.GetAwaiter().GetResult(); // deliberately held synthetic worker, not production
                token.ThrowIfCancellationRequested();
            }
            return i;
        }
        finally { Interlocked.Decrement(ref active); }
    },
    callback => { queuedDispatch.Enqueue(callback); dispatchReady.TrySetResult(); },
    errors.Enqueue);

var idle0 = worker.Submit(0, (_, y) => committed.Enqueue(y));
await latestEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
var idle = idle0;
for (var i = 1; i <= 500; i++)
{
    idle = worker.Submit(i, (_, y) => committed.Enqueue(y));
    Need(ReferenceEquals(idle, idle0), "Idle must include latest pending replacement.");
}
allowWorkerExit.TrySetResult();
await dispatchReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
while (queuedDispatch.TryDequeue(out var apply)) apply();
await idle.WaitAsync(TimeSpan.FromSeconds(5));
Need(committed.SequenceEqual([500]), "Obsolete generation was applied.");
Need(workerRuns == 2 && largestActive == 1 && errors.IsEmpty, "Single-worker/latest request bound failed.");

var deferred = new ConcurrentQueue<Action>();
var deferredReady = Signal();
var deferredPublishCount = 0;
var closed = new LatestLibraryProjection<int, int>(
    (i, _) => i,
    callback => { deferred.Enqueue(callback); deferredReady.TrySetResult(); },
    errors.Enqueue);
var closePending = closed.Submit(1, (_, _) => deferredPublishCount++);
await deferredReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
closed.CancelPending(close: true);
await closePending.WaitAsync(TimeSpan.FromSeconds(5));
while (deferred.TryDequeue(out var late)) late();
await closed.Submit(2, (_, _) => deferredPublishCount++);
Need(deferredPublishCount == 0 && errors.IsEmpty, "Close must invalidate even already-posted callbacks.");

var fast = new LatestLibraryProjection<int, int>((i, _) => i, fn => fn(), errors.Enqueue);
fast.CancelPending();
var recovery = 0;
await fast.Submit(10, (_, y) => recovery = y).WaitAsync(TimeSpan.FromSeconds(5));
Need(recovery == 10 && errors.IsEmpty, "Immediate path cancellation must not close worker.");

var currentFailures = new ConcurrentQueue<int>();
var failureErrors = new ConcurrentQueue<Exception>();
var failedWorker = new LatestLibraryProjection<int, int>(
    (_, _) => throw new InvalidOperationException("synthetic projection fault"),
    fn => fn(),
    failureErrors.Enqueue);
await failedWorker.Submit(11, (_, _) => throw new InvalidOperationException("Fault published data."),
    (i, reason) => { if (reason is InvalidOperationException) currentFailures.Enqueue(i); })
    .WaitAsync(TimeSpan.FromSeconds(5));
Need(currentFailures.SequenceEqual([11]) && failureErrors.Count == 1,
    "Current failure must notify owner once before idle.");

var faultQueue = new ConcurrentQueue<Action>();
var queuedFault = Signal();
var deliveredFault = 0;
var replacedCommit = Signal();
var supersededFault = new LatestLibraryProjection<int, int>(
    (i, _) => i == 11 ? throw new InvalidOperationException("superseded failure") : i,
    fn => { faultQueue.Enqueue(fn); queuedFault.TrySetResult(); }, _ => {});
var faultIdle = supersededFault.Submit(11, (_, _) => {}, (_, _) => deliveredFault++);
await queuedFault.Task.WaitAsync(TimeSpan.FromSeconds(5));
var newIdle = supersededFault.Submit(12, (_, _) => replacedCommit.TrySetResult());
Need(ReferenceEquals(faultIdle, newIdle), "Successor must own idle completion.");
using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
{
    while (!newIdle.IsCompleted)
    {
        while (faultQueue.TryDequeue(out var callback)) callback();
        await Task.Delay(1, deadline.Token);
    }
}
Need(replacedCommit.Task.IsCompleted && deliveredFault == 0, "Superseded failure reached owner.");

var sampleComparer = StringComparer.Create(CultureInfo.GetCultureInfo("en-US"), true);
var sampleTokens = ProfileSearchText.Tokens("test");
var expected = Reference(rows, sampleTokens, reachable: false, "latencyAsc", sampleComparer).ToList();
Need(expected.SequenceEqual(LibraryProjection.Build(rows, sampleTokens, reachable: false, "latencyAsc", sampleComparer, default)), "Benchmark workload result differed.");
static (double Milliseconds, long Bytes, int Output) Measure(Func<List<int>> stage, int reps)
{
    var t = Stopwatch.GetTimestamp();
    var initialAlloc = GC.GetAllocatedBytesForCurrentThread();
    var result = 0;
    for (var i = 0; i < reps; i++) result += stage().Count;
    return (Stopwatch.GetElapsedTime(t).TotalMilliseconds / reps, (GC.GetAllocatedBytesForCurrentThread() - initialAlloc) / reps, result / reps);
}
var previous = Measure(() => Reference(rows, sampleTokens, reachable: false, "latencyAsc", sampleComparer).ToList(), 4);
var optimized = Measure(() => LibraryProjection.Build(rows, sampleTokens, reachable: false, "latencyAsc", sampleComparer, default), 4);
var copyAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
var copyStart = Stopwatch.GetTimestamp();
var replica = new LibraryProjectionItem<int>[rows.Length];
for (var i = 0; i < replica.Length; i++)
{
    var row = rows[i];
    replica[i] = new(row.Row, row.Id, row.Name, row.SearchKey, row.PriorOrder, row.Latency);
}
var copyElapsed = Stopwatch.GetElapsedTime(copyStart).TotalMilliseconds;
var copyAllocated = GC.GetAllocatedBytesForCurrentThread() - copyAllocatedStart;
Need(replica.Length == 10_000 && previous.Output == optimized.Output, "Benchmark synthetic rows differ.");
Console.WriteLine($"PASS: {parity} ordered 10,000-row cases with locale/state/duplicate ties; 500 overwritten requests with one worker; queued commit cancelled on close; cancel-then-resume; identity-safe failure dispatch.");
Console.WriteLine($"One isolated run of four reps (CPU-only, not application frame/latency or RAM): old enumeration {previous.Milliseconds:F3} ms / {previous.Bytes} B per run; new worker computation {optimized.Milliseconds:F3} ms / {optimized.Bytes} B per run; both {optimized.Output} output. An illustrative 10k value-array copy costs {copyElapsed:F3} ms / {copyAllocated} B, not a UI benchmark.");
