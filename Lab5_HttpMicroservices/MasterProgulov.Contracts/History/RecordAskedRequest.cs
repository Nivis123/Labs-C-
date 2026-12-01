using MasterProgulov.Core.Models;

namespace MasterProgulov.Contracts.History;

public sealed record RecordAskedRequest(
    Guid SessionId,
    int DayNumber,
    Subject Subject,
    bool WasAsked);
