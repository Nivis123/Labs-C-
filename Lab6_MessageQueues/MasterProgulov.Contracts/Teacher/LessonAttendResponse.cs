using MasterProgulov.Core.Models;

namespace MasterProgulov.Contracts.Teacher;

public sealed record LessonAttendResponse(
    Guid SessionId,
    int DayNumber,
    Subject Subject,
    bool StudentAttended,
    bool WasAsked,
    bool Eliminated);
