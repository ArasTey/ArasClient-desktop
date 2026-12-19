namespace ServiceLib.Events;

public enum NoticeKind { Information, Success, Warning, Error }

/// <summary>Data only: queueing a notice never retains a view model, window or command.</summary>
public sealed record UiNotice(string Text, NoticeKind Kind = NoticeKind.Information, bool Logged = false);

/// <summary>One visible item is owned by the presenter. Eight pending items, priority then arrival order.</summary>
public sealed class UiNoticeQueue
{
    public const int Capacity = 8;
    private readonly List<UiNotice> _pending = new(Capacity);
    public int Count => _pending.Count;
    private static int Priority(NoticeKind kind) => kind switch { NoticeKind.Error => 2, NoticeKind.Warning => 1, _ => 0 };
    public void Enqueue(UiNotice item)
    {
        if (_pending.Contains(item)) return;
        if (_pending.Count >= Capacity)
        {
            int victim = _pending.FindIndex(x => Priority(x.Kind) <= Priority(item.Kind));
            if (victim < 0) return;
            // Evict the oldest event of lowest priority, never an error while an info event is waiting.
            int lowest = _pending.Min(x => Priority(x.Kind));
            victim = _pending.FindIndex(x => Priority(x.Kind) == lowest);
            _pending.RemoveAt(victim);
        }
        _pending.Add(item);
    }
    public UiNotice? Take()
    {
        if (_pending.Count == 0) return null;
        int top = _pending.Max(x => Priority(x.Kind));
        int i = _pending.FindIndex(x => Priority(x.Kind) == top);
        var result = _pending[i];
        _pending.RemoveAt(i);
        return result;
    }
    public void Clear() => _pending.Clear();
}
