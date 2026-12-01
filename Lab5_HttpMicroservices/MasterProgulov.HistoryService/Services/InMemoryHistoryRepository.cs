using System.Collections.Concurrent;
using MasterProgulov.Core.Models;
using MasterProgulov.HistoryService.Abstractions;

namespace MasterProgulov.HistoryService.Services;

public sealed class InMemoryHistoryRepository : IHistoryRepository
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<(int Day, Subject Subject), bool>> _storage = new();

    public void Record(Guid sessionId, int dayNumber, Subject subject, bool wasAsked)
    {
        if (dayNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dayNumber), "Номер дня должен быть >= 1.");
        }

        var sessionMap = _storage.GetOrAdd(sessionId, _ => new ConcurrentDictionary<(int, Subject), bool>());
        sessionMap[(dayNumber, subject)] = wasAsked;
    }

    public bool TryGet(Guid sessionId, int dayNumber, Subject subject, out bool wasAsked)
    {
        wasAsked = false;
        if (dayNumber <= 0)
        {
            return true;
        }

        if (_storage.TryGetValue(sessionId, out var sessionMap) &&
            sessionMap.TryGetValue((dayNumber, subject), out var value))
        {
            wasAsked = value;
            return true;
        }

        return false;
    }

    public IReadOnlyDictionary<Subject, bool> GetDay(Guid sessionId, int dayNumber)
    {
        var result = new Dictionary<Subject, bool>();
        if (_storage.TryGetValue(sessionId, out var sessionMap))
        {
            foreach (var subject in Enum.GetValues<Subject>())
            {
                if (sessionMap.TryGetValue((dayNumber, subject), out var asked))
                {
                    result[subject] = asked;
                }
            }
        }

        return result;
    }

    public void ClearSession(Guid sessionId)
    {
        _storage.TryRemove(sessionId, out _);
    }
}
