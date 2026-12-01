using MasterProgulov.Core.Models;

namespace MasterProgulov.TeacherService.Abstractions;

public interface IHistoryClient
{
    Task<bool> WasAskedYesterdayAsync(
        Guid sessionId,
        Subject subject,
        int currentDay,
        CancellationToken cancellationToken = default);

    Task RecordAskedAsync(
        Guid sessionId,
        int dayNumber,
        Subject subject,
        bool wasAsked,
        CancellationToken cancellationToken = default);
}
