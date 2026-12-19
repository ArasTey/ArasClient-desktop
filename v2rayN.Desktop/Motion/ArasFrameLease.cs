namespace ArasClient.Desktop.Motion;

/// <summary>
/// One root attachment's next-frame ticket. Render queues own the delegate until delivery,
/// which could be indefinitely later on a hidden window. Cancel both disarms it and severs
/// its callback; a new root starts with an independent ticket. Reuse the delegate each frame.
/// </summary>
internal sealed class ArasFrameLease
{
    private Action? _tick;
    private bool _pending;
    internal readonly Action<TimeSpan> Deliver;
    internal ArasFrameLease(Action tick) { _tick = tick; Deliver = OnFrame; }
    internal bool TryQueue()
    {
        if (_tick is null || _pending) return false;
        _pending = true;
        return true;
    }
    internal void Cancel() { _tick = null; _pending = false; }
    private void OnFrame(TimeSpan _)
    {
        if (!_pending) return;
        _pending = false;
        _tick?.Invoke();
    }
}
