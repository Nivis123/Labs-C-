using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Models;

namespace MasterProgulov.StudentClient.Abstractions;

public interface ITeacherClient
{
    Task<LessonAttendResponse> AttendLessonAsync(
        Subject subject,
        LessonAttendRequest request,
        CancellationToken cancellationToken = default);
}
