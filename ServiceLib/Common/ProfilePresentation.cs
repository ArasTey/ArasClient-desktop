namespace ServiceLib.Common;

/// <summary>Successful measurements always precede the other states, in either direction.
/// Equal samples retain their previous manual order and then use the stable ordinal ID.</summary>
public enum LatencyState { Success, Pending, Unknown, Timeout, Unavailable, Error, Cancelled }

public readonly record struct ProfileLatency(LatencyState State, int? Milliseconds)
{
    public static ProfileLatency Unknown => new(LatencyState.Unknown, null);
    public static ProfileLatency FromMeasurement(int ms) => ms > 0
        ? new(LatencyState.Success, ms) : ms < 0 ? new(LatencyState.Timeout, null) : Unknown;
    public bool Valid => State == LatencyState.Success && Milliseconds is > 0;
    private int Rank => Valid ? 0 : State == LatencyState.Success ? (int)LatencyState.Unknown : (int)State;
    public (int Rank, int Milliseconds) SortKey(bool asc) =>
        (Rank, Valid ? (asc ? Milliseconds!.Value : -Milliseconds!.Value) : 0);
    public int StorageValue => Valid ? Milliseconds!.Value : State == LatencyState.Timeout ? -1 : 0;

    public static IEnumerable<T> Order<T>(IEnumerable<T> items, Func<T, ProfileLatency> sample,
        Func<T, int> priorOrder, Func<T, string> identity, bool ascending) =>
        items.OrderBy(item => sample(item).SortKey(ascending)).ThenBy(priorOrder).ThenBy(identity, StringComparer.Ordinal);
}

/// <summary>A lease belongs to a profile ID, not a row or a collection position. Superseded callbacks may neither
/// update the persistent numeric sample nor the UI. No database schema or exported profile is changed.</summary>
public sealed class ProfileProbeBook
{
    private readonly object _gate = new();
    private readonly Dictionary<string, long> _owners = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ProfileLatency> _samples = new(StringComparer.Ordinal);
    private long _generation;

    public long Begin(IEnumerable<string> ids)
    {
        lock (_gate)
        {
            var stamp = ++_generation;
            foreach (var id in ids)
                if (!string.IsNullOrEmpty(id)) _owners[id] = stamp;
            return stamp;
        }
    }

    public bool IsCurrent(string id, long stamp)
    {
        lock (_gate) return stamp == 0 || (_owners.TryGetValue(id, out var current) && current == stamp);
    }

    public bool Apply(string id, long stamp, ProfileLatency? sample, Action commit)
    {
        lock (_gate)
        {
            if (!IsCurrent(id, stamp)) return false;
            if (sample.HasValue) _samples[id] = sample.Value;
            commit();
            return true;
        }
    }

    public ProfileLatency Read(string id, int persisted)
    {
        lock (_gate) return _samples.TryGetValue(id, out var sample) ? sample : ProfileLatency.FromMeasurement(persisted);
    }

    public void Forget(string id, Action? invalidate = null)
    {
        lock (_gate) { _owners.Remove(id); _samples.Remove(id); invalidate?.Invoke(); }
    }

    public void Clear()
    {
        lock (_gate) { _owners.Clear(); _samples.Clear(); }
    }
}

public static class ProfileSearchText
{
    // Search keys only. Never normalize the actual title, endpoint, metadata or exported profile.
    public static string Fold(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return raw.Trim().Normalize(System.Text.NormalizationForm.FormKC).Replace('ي', 'ی').Replace('ى', 'ی')
            .Replace('ك', 'ک').Replace('\u200c',' ').ToUpperInvariant();
    }
    public static string[] Tokens(string? raw) => Fold(raw).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    public static bool Matches(string haystack, string[] tokens)
    {
        foreach (var token in tokens)
            if (!haystack.Contains(token, StringComparison.Ordinal)) return false;
        return true;
    }
}

public static class ProfileSelectionIdentity
{
    public static T? Select<T>(IReadOnlyList<T> visible, Func<T, string> identity, string? remembered,
        string? active, bool filtered) where T : class
    {
        var preferred = remembered ?? active;
        var selected = visible.FirstOrDefault(r => string.Equals(identity(r), preferred, StringComparison.Ordinal));
        if (selected != null || filtered) return selected;
        return visible.FirstOrDefault(r => string.Equals(identity(r), active, StringComparison.Ordinal)) ?? visible.FirstOrDefault();
    }
}
