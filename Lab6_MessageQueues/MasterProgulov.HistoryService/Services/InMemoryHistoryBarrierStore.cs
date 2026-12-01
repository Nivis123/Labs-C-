using System.Collections.Concurrent;
using MasterProgulov.Core.Models;
using MasterProgulov.HistoryService.Abstractions;

namespace MasterProgulov.HistoryService.Services;

public sealed class InMemoryHistoryBarrierStore : IHistoryBarrierStore
{
    private readonly ConcurrentDictionary<(Guid SessionId, int Day, Subject Subject), TaskCompletionSource<bool>> _entries = new();

    public void Record(Guid sessionId, int dayNumber, Subject subject, bool wasAsked)
    {
        if (dayNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dayNumber), "Номер дня должен быть >= 1.");
        }

        var key = (sessionId, dayNumber, subject);
        var tcs = _entries.GetOrAdd(
            key,
            _ => new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));

        tcs.TrySetResult(wasAsked);
    }

    public async Task<bool> WaitAndGetAsync(
        Guid sessionId,
        int dayNumber,
        Subject subject,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        if (dayNumber <= 0)
        {
            return false;
        }

        var key = (sessionId, dayNumber, subject);
        var tcs = _entries.GetOrAdd(
            key,
            _ => new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));

        if (tcs.Task.IsCompletedSuccessfully)
        {
            return tcs.Task.Result;
        }

        return await tcs.Task.WaitAsync(timeout, cancellationToken);
    }

    public IReadOnlyDictionary<Subject, bool> GetCompletedDay(Guid sessionId, int dayNumber)
    {
        var result = new Dictionary<Subject, bool>();
        foreach (var subject in Enum.GetValues<Subject>())
        {
            if (_entries.TryGetValue((sessionId, dayNumber, subject), out var tcs) &&
                tcs.Task.IsCompletedSuccessfully)
            {
                result[subject] = tcs.Task.Result;
            }
        }

        return result;
    }

    public void ClearSession(Guid sessionId)
    {
        foreach (var key in _entries.Keys)
        {
            if (key.SessionId == sessionId)
            {
                _entries.TryRemove(key, out _);
            }
        }
    }
}
