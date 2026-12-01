using MasterProgulov.Contracts.Teacher;
using MasterProgulov.Core.Models;
using MasterProgulov.TeacherService.Options;
using MasterProgulov.TeacherService.Services;
using MasterProgulov.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace MasterProgulov.Tests.Unit;

[TestFixture]
public sealed class LessonProcessorTests
{
    [Test]
    public async Task ProcessLesson_AskedYesterdayRule_ReadsHistoryAndRecordsOutcome()
    {
        var sessionId = Guid.NewGuid();
        var historyClient = new InMemoryHistoryClient();
        await historyClient.RecordAskedAsync(sessionId, 1, Subject.Physics, true);

        var options = Options.Create(new TeacherServiceOptions
        {
            Subject = Subject.Calculus,
            FixedRuleKind = TeacherRuleKind.AskedYesterdayForSubject,
            FixedSubjectA = Subject.Physics,
            FixedSubjectB = Subject.English
        });

        var random = new SequenceRandomSource();
        var ruleProvider = new TeacherRuleProvider(options, random, NullLogger<TeacherRuleProvider>.Instance);
        var processor = new LessonProcessor(ruleProvider, historyClient, random, NullLogger<LessonProcessor>.Instance);

        var response = await processor.ProcessLessonAsync(new LessonAttendRequest(sessionId, 2, StudentAttended: false));

        Assert.Multiple(() =>
        {
            Assert.That(response.Subject, Is.EqualTo(Subject.Calculus));
            Assert.That(response.WasAsked, Is.True);
            Assert.That(response.Eliminated, Is.True);
            Assert.That(historyClient.TryGetRecorded(sessionId, 2, Subject.Calculus, out var recorded), Is.True);
            Assert.That(recorded, Is.True);
        });
    }

    [Test]
    public async Task ProcessLesson_XorRule_EvaluatesExclusiveOrCorrectly()
    {
        var sessionId = Guid.NewGuid();
        var historyClient = new InMemoryHistoryClient();
        await historyClient.RecordAskedAsync(sessionId, 1, Subject.Calculus, true);
        await historyClient.RecordAskedAsync(sessionId, 1, Subject.English, true);

        var options = Options.Create(new TeacherServiceOptions
        {
            Subject = Subject.Programming,
            FixedRuleKind = TeacherRuleKind.ExclusiveOrYesterdaySubjects,
            FixedSubjectA = Subject.Calculus,
            FixedSubjectB = Subject.English
        });

        var random = new SequenceRandomSource();
        var ruleProvider = new TeacherRuleProvider(options, random, NullLogger<TeacherRuleProvider>.Instance);
        var processor = new LessonProcessor(ruleProvider, historyClient, random, NullLogger<LessonProcessor>.Instance);

        var response = await processor.ProcessLessonAsync(new LessonAttendRequest(sessionId, 2, StudentAttended: false));

        Assert.Multiple(() =>
        {
            Assert.That(response.WasAsked, Is.False);
            Assert.That(response.Eliminated, Is.False);
            Assert.That(historyClient.TryGetRecorded(sessionId, 2, Subject.Programming, out var recorded), Is.True);
            Assert.That(recorded, Is.False);
        });
    }
}
