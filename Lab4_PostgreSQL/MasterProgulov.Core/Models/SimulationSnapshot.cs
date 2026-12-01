namespace MasterProgulov.Core.Models;


public sealed record SimulationSnapshot(
    Guid SessionId,
    int TargetDays,
    int DaysProcessed,
    int TotalPleasure,
    bool IsEliminated,
    SimulationStatus Status,
    IReadOnlyList<Teacher> Teachers,
    IReadOnlyDictionary<Subject, bool> Yesterday,
    IReadOnlyList<IReadOnlyDictionary<Subject, bool>> AskedHistory,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record SessionSummary(
    Guid SessionId,
    int DaysProcessed,
    int TargetDays,
    int TotalPleasure,
    SimulationStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);
