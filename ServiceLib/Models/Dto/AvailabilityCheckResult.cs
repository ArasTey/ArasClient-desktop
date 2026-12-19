namespace ServiceLib.Models.Dto;

public sealed record AvailabilityCheckResult(int Time, string Ip)
{
    public long ProbeGeneration { get; init; }

    public string? GetValidIp() => Ip == Global.None ? null : Ip;
}