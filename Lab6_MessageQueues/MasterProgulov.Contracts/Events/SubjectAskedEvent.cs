using MasterProgulov.Core.Models;

namespace MasterProgulov.Contracts.Events;


public sealed record SubjectAskedEvent(
    Guid SessionId,
    int DayNumber,
    Subject Subject,
    bool WasAsked,
    DateTimeOffset OccurredAtUtc);
