using MasterProgulov.Core.Models;
using MasterProgulov.TeacherService.Abstractions;

namespace MasterProgulov.Tests.Fakes;

public sealed class InMemoryHistoryClient : IHistoryClient
{
    private readonly Dictionary<(Guid SessionId, int Day, Subject Subject), bool> _records = new();

    public Task<bool> WasAskedYesterdayAsync(
        Guid sessionId,
        Subject subject,
        int currentDay,
        CancellationToken cancellationToken = default)
    {
        if (currentDay <= 1)
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(_records.TryGetValue((sessionId, currentDay - 1, subject), out var val) && val);
    }

    public Task RecordAskedAsync(
        Guid sessionId,
        int dayNumber,
        Subject subject,
        bool wasAsked,
        CancellationToken cancellationToken = default)
    {
        _records[(sessionId, dayNumber, subject)] = wasAsked;
        return Task.CompletedTask;
    }

    public bool TryGetRecorded(Guid sessionId, int dayNumber, Subject subject, out bool wasAsked) =>
        _records.TryGetValue((sessionId, dayNumber, subject), out wasAsked);
}
