using MasterProgulov.Core.Models;

namespace MasterProgulov.HistoryService.Abstractions;

public interface IHistoryRepository
{
    void Record(Guid sessionId, int dayNumber, Subject subject, bool wasAsked);
    bool TryGet(Guid sessionId, int dayNumber, Subject subject, out bool wasAsked);
    IReadOnlyDictionary<Subject, bool> GetDay(Guid sessionId, int dayNumber);
    void ClearSession(Guid sessionId);
}
