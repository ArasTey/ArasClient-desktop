namespace ServiceLib.Manager;

/// <summary>Opt-in, monotonic timing. Stage labels are static; no endpoints, profile data, payloads or secrets.</summary>
public static class DesktopSessionTrace
{
    private static readonly bool Enabled = Environment.GetEnvironmentVariable("ARAS_DESKTOP_LIFECYCLE_TRACE") == "1";
    private static readonly long Origin = Stopwatch.GetTimestamp();
    public static void Mark(string stage)
    {
        if (Enabled)
            Logging.SaveLog(FormattableString.Invariant($"[desktop-lifecycle] {Stopwatch.GetElapsedTime(Origin).TotalMilliseconds:F3}ms {stage}"));
    }
}
