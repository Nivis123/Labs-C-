namespace MasterProgulov.Contracts.Teacher;

public sealed record LessonAttendRequest(
    Guid SessionId,
    int DayNumber,
    bool StudentAttended);
