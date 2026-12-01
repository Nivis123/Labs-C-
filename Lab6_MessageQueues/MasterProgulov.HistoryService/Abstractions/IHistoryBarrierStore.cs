using MasterProgulov.Core.Models;

namespace MasterProgulov.HistoryService.Abstractions;


public interface IHistoryBarrierStore
{
    void Record(Guid sessionId, int dayNumber, Subject subject, bool wasAsked);

    Task<bool> WaitAndGetAsync(
        Guid sessionId,
        int dayNumber,
        Subject subject,
        TimeSpan timeout,
        CancellationToken cancellationToken = default);

    IReadOnlyDictionary<Subject, bool> GetCompletedDay(Guid sessionId, int dayNumber);

    void ClearSession(Guid sessionId);
}
