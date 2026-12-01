using MasterProgulov.Core.Models;
using MasterProgulov.HistoryService.Services;
using NUnit.Framework;

namespace MasterProgulov.Tests.Unit;

[TestFixture]
public sealed class HistoryBarrierStoreTests
{
    [Test]
    public async Task WaitAndGetAsync_WhenRecordAlreadyExists_ReturnsImmediately()
    {
        var store = new InMemoryHistoryBarrierStore();
        var sid = Guid.NewGuid();

        store.Record(sid, 1, Subject.Physics, wasAsked: true);

        var result = await store.WaitAndGetAsync(sid, 1, Subject.Physics, TimeSpan.FromSeconds(1));
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task WaitAndGetAsync_WhenRecordArrivesLaterFromQueue_WaitsAndReturnsExactValue()
    {
        var store = new InMemoryHistoryBarrierStore();
        var sid = Guid.NewGuid();

        var waitTask = store.WaitAndGetAsync(sid, 3, Subject.Calculus, TimeSpan.FromSeconds(5));
        Assert.That(waitTask.IsCompleted, Is.False);

        await Task.Delay(120);
        store.Record(sid, 3, Subject.Calculus, wasAsked: true);

        var result = await waitTask;
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task Record_DuplicateDelivery_IsIdempotent()
    {
        var store = new InMemoryHistoryBarrierStore();
        var sid = Guid.NewGuid();

        store.Record(sid, 2, Subject.English, wasAsked: true);
        store.Record(sid, 2, Subject.English, wasAsked: false);

        var result = await store.WaitAndGetAsync(sid, 2, Subject.English, TimeSpan.FromSeconds(1));
        Assert.That(result, Is.True);
    }

    [Test]
    public void WaitAndGetAsync_WhenMessageNeverArrives_ThrowsTimeoutException()
    {
        var store = new InMemoryHistoryBarrierStore();
        var sid = Guid.NewGuid();

        Assert.ThrowsAsync<TimeoutException>(async () =>
            await store.WaitAndGetAsync(sid, 4, Subject.DiscreteMath, TimeSpan.FromMilliseconds(100)));
    }
}
