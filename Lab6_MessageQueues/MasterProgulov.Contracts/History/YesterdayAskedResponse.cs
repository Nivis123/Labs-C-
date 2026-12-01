using MasterProgulov.Core.Models;

namespace MasterProgulov.Contracts.History;

public sealed record YesterdayAskedResponse(
    Guid SessionId,
    int TargetDayNumber,
    Subject Subject,
    bool WasAsked);
