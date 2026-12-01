using MasterProgulov.Core.Models;

namespace MasterProgulov.StudentClient.Models;

public sealed record SemesterSummary(
    Guid SessionId,
    int DaysProcessed,
    int TotalPleasure,
    double AveragePleasurePerDay,
    bool Eliminated,
    IReadOnlyList<DayResult> Days);
