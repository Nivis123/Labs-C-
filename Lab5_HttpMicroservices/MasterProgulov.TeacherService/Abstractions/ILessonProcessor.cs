using MasterProgulov.Contracts.Teacher;

namespace MasterProgulov.TeacherService.Abstractions;

public interface ILessonProcessor
{
    Task<LessonAttendResponse> ProcessLessonAsync(
        LessonAttendRequest request,
        CancellationToken cancellationToken = default);
}
