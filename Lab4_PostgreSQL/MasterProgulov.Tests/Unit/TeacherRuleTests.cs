using MasterProgulov.Core.Models;
using MasterProgulov.Tests.Fakes;
using NUnit.Framework;

namespace MasterProgulov.Tests.Unit;

[TestFixture]
public sealed class TeacherRuleTests
{
    private static IReadOnlyDictionary<Subject, bool> History(bool a, bool b) => new Dictionary<Subject, bool>
    {
        [Subject.Calculus] = a,
        [Subject.LinearAlgebra] = b
    };

    [TestCase(0.49, true)]
    [TestCase(0.50, false)]
    [TestCase(0.99, false)]
    public void RandomRule_AsksWithProbabilityThreshold(double value, bool expected)
    {
        var rule = new TeacherRule(TeacherRuleKind.RandomHalf);
        var actual = rule.ShouldAsk(History(false, false), new SequenceRandomSource(new[] { value }));

        Assert.That(actual, Is.EqualTo(expected));
    }

    [TestCase(false, false, false)]
    [TestCase(false, true, false)]
    [TestCase(true, false, true)]
    [TestCase(true, true, true)]
    public void Rule2_FollowsSubjectA(bool a, bool b, bool expected)
    {
        var rule = new TeacherRule(TeacherRuleKind.AskedYesterdayForSubject, Subject.Calculus, Subject.LinearAlgebra);
        var actual = rule.ShouldAsk(History(a, b), new SequenceRandomSource());

        Assert.That(actual, Is.EqualTo(expected));
    }

    [TestCase(false, false, false)]
    [TestCase(false, true, true)]
    [TestCase(true, false, true)]
    [TestCase(true, true, false)]
    public void Rule3_IsExclusiveOr(bool a, bool b, bool expected)
    {
        var rule = new TeacherRule(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Calculus, Subject.LinearAlgebra);
        var actual = rule.ShouldAsk(History(a, b), new SequenceRandomSource());

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void TeacherRule_RejectsSameSubjectsAAndB()
    {
        Assert.Throws<ArgumentException>(() =>
            new TeacherRule(TeacherRuleKind.ExclusiveOrYesterdaySubjects, Subject.Physics, Subject.Physics));
    }

    [Test]
    public void FirstDay_EmptyHistoryMeansNobodyWasAsked()
    {
        var rule = new TeacherRule(TeacherRuleKind.AskedYesterdayForSubject, Subject.English, Subject.Physics);
        var actual = rule.ShouldAsk(new Dictionary<Subject, bool>(), new SequenceRandomSource());

        Assert.That(actual, Is.False);
    }
}
