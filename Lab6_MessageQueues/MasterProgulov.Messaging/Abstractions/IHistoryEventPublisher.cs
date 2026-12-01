using MasterProgulov.Contracts.Events;

namespace MasterProgulov.Messaging.Abstractions;

public interface IHistoryEventPublisher
{
    Task PublishAsync(SubjectAskedEvent message, CancellationToken cancellationToken = default);
}
