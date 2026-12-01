using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Models;
using MasterProgulov.TeacherService.Abstractions;
using MasterProgulov.TeacherService.Options;
using MasterProgulov.TeacherService.Services;
using MasterProgulov.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace MasterProgulov.Tests.Unit;

[TestFixture]
public sealed class LessonProcessorQueueTests
{
    [Test]
    public async Task ProcessLesson_PublishesEventToQueueAndReadsYesterdaySynchronously()
    {
        var sid = Guid.NewGuid();
        var historyClient = new StubHistoryClient(wasAskedYesterday: true);
        var publisher = new InMemoryEventPublisher();
        var options = Options.Create(new TeacherServiceOptions
        {
            Subject = Subject.LinearAlgebra,
            FixedRuleKind = TeacherRuleKind.AskedYesterdayForSubject,
            FixedSubjectA = Subject.Calculus,
            FixedSubjectB = Subject.Physics
        });

        var random = new SequenceRandomSource();
        var ruleProvider = new TeacherRuleProvider(options, random, NullLogger<TeacherRuleProvider>.Instance);
        var processor = new LessonProcessor(
            ruleProvider,
            historyClient,
            publisher,
            random,
            NullLogger<LessonProcessor>.Instance);

        var response = await processor.ProcessLessonAsync(new LessonAttendRequest(sid, 2, StudentAttended: true));

        Assert.Multiple(() =>
        {
            Assert.That(response.WasAsked, Is.True);
            Assert.That(response.Eliminated, Is.False);
            Assert.That(publisher.Published, Has.Count.EqualTo(1));
            Assert.That(publisher.Published[0].SessionId, Is.EqualTo(sid));
            Assert.That(publisher.Published[0].DayNumber, Is.EqualTo(2));
            Assert.That(publisher.Published[0].Subject, Is.EqualTo(Subject.LinearAlgebra));
            Assert.That(publisher.Published[0].WasAsked, Is.True);
        });
    }

    private sealed class StubHistoryClient : IHistoryClient
    {
        private readonly bool _wasAskedYesterday;

        public StubHistoryClient(bool wasAskedYesterday) => _wasAskedYesterday = wasAskedYesterday;

        public Task<bool> WasAskedYesterdayAsync(
            Guid sessionId,
            Subject subject,
            int currentDay,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_wasAskedYesterday);
    }
}
