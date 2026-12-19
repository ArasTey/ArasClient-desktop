namespace ArasClient.Desktop.Common;

/// <summary>A fast read must never show a placeholder; ready data never waits for a minimum display time.</summary>
internal static class AdaptiveLoading
{
    internal const int ThresholdMilliseconds = 115;

    internal static (bool Show, double WakeAfterMilliseconds) Decide(bool pending, bool visible, double elapsedMilliseconds) =>
        !pending || !visible ? (false, 0)
        : elapsedMilliseconds >= ThresholdMilliseconds ? (true, 0)
        : (false, ThresholdMilliseconds - Math.Max(0, elapsedMilliseconds));
}
