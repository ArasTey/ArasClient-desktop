using System.Diagnostics;

namespace ServiceLib.Models.Dto;

/// <summary>The actual local data stage, not connection availability or the visual spinner phase.</summary>
public enum LocalFetchStage { Preparing, Reading, Ready, Failed, Cancelled }

public readonly record struct LocalFetchState(LocalFetchStage Stage, bool HasSnapshot = false, long StartedAt = 0)
{
    public bool NeedsPlaceholder => Stage == LocalFetchStage.Reading && !HasSnapshot;
    public bool BlocksPreviousContent => !HasSnapshot && Stage != LocalFetchStage.Ready;

    public static LocalFetchState Reading(bool snapshot) =>
        new(LocalFetchStage.Reading, snapshot, Stopwatch.GetTimestamp());
}
