using MasterProgulov.Contracts.Events;
using MasterProgulov.Messaging.Abstractions;

namespace MasterProgulov.Tests.Fakes;

public sealed class InMemoryEventPublisher : IHistoryEventPublisher
{
    private readonly List<SubjectAskedEvent> _published = new();
    public IReadOnlyList<SubjectAskedEvent> Published => _published;

    public Task PublishAsync(SubjectAskedEvent message, CancellationToken cancellationToken = default)
    {
        _published.Add(message);
        return Task.CompletedTask;
    }
}
