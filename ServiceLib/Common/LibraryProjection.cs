namespace ServiceLib.Common;

/// <summary>Per-request values copied on the owning thread. Row is only carried as an identity; no worker code
/// accesses its properties, the observable collection, or the UI.</summary>
internal readonly record struct LibraryProjectionItem<T>(
    T Row, string Id, string? Name, string SearchKey, int PriorOrder, ProfileLatency Latency);

internal static class LibraryProjection
{
    internal const int BackgroundThreshold = 512;

    internal static List<T> Build<T>(LibraryProjectionItem<T>[] items, string[] tokens, bool reachable,
        string order, StringComparer nameComparer, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (order is not ("latencyAsc" or "latencyDesc" or "nameAsc" or "nameDesc"))
        {
            var unsorted = new List<T>();
            for (var i = 0; i < items.Length; i++)
            {
                if ((i & 63) == 0) ct.ThrowIfCancellationRequested();
                var item = items[i];
                if ((!reachable || item.Latency.Valid) && ProfileSearchText.Matches(item.SearchKey, tokens))
                    unsorted.Add(item.Row);
            }
            ct.ThrowIfCancellationRequested();
            return unsorted;
        }

        var matching = new List<int>();
        for (var i = 0; i < items.Length; i++)
        {
            if ((i & 63) == 0) ct.ThrowIfCancellationRequested();
            var item = items[i];
            if ((!reachable || item.Latency.Valid) && ProfileSearchText.Matches(item.SearchKey, tokens))
                matching.Add(i);
        }

        ct.ThrowIfCancellationRequested();
        var latencyOrder = order is "latencyAsc" or "latencyDesc";
        var ascending = order is "latencyAsc" or "nameAsc";
        matching.Sort((left, right) =>
        {
            ref readonly var a = ref items[left];
            ref readonly var b = ref items[right];
            int c;
            if (latencyOrder)
            {
                c = a.Latency.SortKey(ascending).CompareTo(b.Latency.SortKey(ascending));
                if (c == 0) c = a.PriorOrder.CompareTo(b.PriorOrder);
            }
            else c = ascending ? nameComparer.Compare(a.Name, b.Name) : nameComparer.Compare(b.Name, a.Name);
            if (c == 0) c = StringComparer.Ordinal.Compare(a.Id, b.Id);
            // Preserve LINQ's original stable order even if all displayed keys happen to tie.
            return c == 0 ? left.CompareTo(right) : c;
        });

        ct.ThrowIfCancellationRequested();
        var ordered = new List<T>(matching.Count);
        for (var i = 0; i < matching.Count; i++)
        {
            if ((i & 63) == 0) ct.ThrowIfCancellationRequested();
            ordered.Add(items[matching[i]].Row);
        }
        return ordered;
    }
}

/// <summary>At most one running computation and one replaceable pending request. No resident worker at idle.</summary>
internal sealed class LatestLibraryProjection<TIn, TOut>(
    Func<TIn, CancellationToken, TOut> build, Action<Action> dispatch, Action<Exception> reportError)
{
    private sealed class Request : IDisposable
    {
        private readonly CancellationTokenSource _cancel = new();
        private Task? _cancelCompletion;
        public TIn Input { get; }
        public Action<TIn, TOut> Commit { get; }
        public Action<TIn, Exception>? Failed { get; }
        public CancellationToken Token { get; }

        public Request(TIn input, Action<TIn, TOut> commit, Action<TIn, Exception>? failed)
        {
            Input = input;
            Commit = commit;
            Failed = failed;
            Token = _cancel.Token;
        }

        // The cancelled wait's continuation must not run inline on the UI initiator.
        public void Cancel() => _cancelCompletion ??= _cancel.CancelAsync();
        public Task WaitForCancellationCallbacks() => _cancelCompletion ?? Task.CompletedTask;
        public void Dispose() => _cancel.Dispose();
    }

    private readonly object _gate = new();
    private Request? _next, _running;
    private TaskCompletionSource? _idle;
    private bool _closed;

    public Task Submit(TIn input, Action<TIn, TOut> commit, Action<TIn, Exception>? failed = null)
    {
        lock (_gate)
        {
            if (_closed) return Task.CompletedTask;
            _next?.Dispose(); // Never published to a worker.
            _next = new(input, commit, failed);
            // Install the successor before cancelling a running predecessor.
            var start = _idle == null;
            var idle = _idle ??= new(TaskCreationOptions.RunContinuationsAsynchronously);
            _running?.Cancel();
            if (start) _ = Task.Run(DrainAsync);
            return idle.Task;
        }
    }

    public void CancelPending(bool close = false)
    {
        lock (_gate)
        {
            _closed |= close;
            _running?.Cancel();
            _next?.Dispose();
            _next = null;
        }
    }

    private async Task DrainAsync()
    {
        while (true)
        {
            Request current;
            lock (_gate)
            {
                if (_next == null)
                {
                    var idle = _idle;
                    _idle = null;
                    idle?.TrySetResult();
                    return;
                }
                current = _running = _next;
                _next = null;
            }

            try
            {
                var token = current.Token;
                var result = build(current.Input, token);
                token.ThrowIfCancellationRequested();
                await OnOwnerAsync(current, () => current.Commit(current.Input, result)).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (current.Token.IsCancellationRequested) { }
            catch (Exception error)
            {
                reportError(error);
                if (current.Failed != null && !current.Token.IsCancellationRequested)
                {
                    try { await OnOwnerAsync(current, () => current.Failed(current.Input, error)).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (current.Token.IsCancellationRequested) { }
                    catch (Exception dispatchError) { reportError(dispatchError); }
                }
            }
            finally
            {
                lock (_gate) _running = null;
                try { await current.WaitForCancellationCallbacks().ConfigureAwait(false); }
                catch (Exception error) { reportError(error); }
                finally { current.Dispose(); }
            }
        }
    }

    private Task OnOwnerAsync(Request request, Action publish)
    {
        var token = request.Token;
        token.ThrowIfCancellationRequested();
        var applied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        dispatch(() =>
        {
            // Cancellation may have happened while this callback waited in the dispatcher.
            if (token.IsCancellationRequested) { applied.TrySetResult(); return; }
            try
            {
                publish();
                applied.TrySetResult();
            }
            catch (Exception error)
            {
                if (token.IsCancellationRequested)
                {
                    reportError(error);
                    applied.TrySetResult();
                }
                else applied.TrySetException(error);
            }
        });
        return applied.Task.WaitAsync(token);
    }

}
