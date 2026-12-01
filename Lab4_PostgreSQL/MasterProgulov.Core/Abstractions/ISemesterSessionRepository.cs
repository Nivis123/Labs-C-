using MasterProgulov.Core.Models;

namespace MasterProgulov.Core.Abstractions;

public interface ISemesterSessionRepository
{
    Task<Guid> CreateSessionAsync(
        SimulationSnapshot initialSnapshot,
        CancellationToken cancellationToken = default);

    Task SaveDayAsync(
        Guid sessionId,
        DayResult dayResult,
        SimulationStatus updatedStatus,
        CancellationToken cancellationToken = default);

    Task<SimulationSnapshot?> GetSessionAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SessionSummary>> GetResumableSessionsAsync(
        CancellationToken cancellationToken = default);
}
