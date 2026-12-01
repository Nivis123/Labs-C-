namespace MasterProgulov.Core.Models;

public sealed record DaySubjectOutcome(
    Subject Subject,
    bool WasAsked,
    bool StudentAttended);
