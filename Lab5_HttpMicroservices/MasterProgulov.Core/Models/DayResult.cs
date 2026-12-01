namespace MasterProgulov.Core.Models;

public sealed record DayResult(
    int DayNumber,
    int TotalPleasure,
    double AveragePleasurePerDay,
    bool Eliminated,
    bool SemesterStopped,
    IReadOnlyDictionary<Subject, bool> AskedToday,
    IReadOnlyList<DaySubjectOutcome> SubjectOutcomes,
    int PleasureGainedToday);
