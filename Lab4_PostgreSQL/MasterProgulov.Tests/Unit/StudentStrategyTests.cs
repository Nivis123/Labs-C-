using MasterProgulov.Core.Models;
using MasterProgulov.Core.Services;
using NUnit.Framework;

namespace MasterProgulov.Tests.Unit;

[TestFixture]
public sealed class StudentStrategyTests
{
    private static Dictionary<Subject, bool> All(bool asked) =>
        Enum.GetValues<Subject>().ToDictionary(s => s, _ => asked);

    [Test]
    public void EmptyHistory_StrategyAttendsDuringObservationWarmup()
    {
        var strategy = new ObservationalStudentStrategy(minObservationDays: 3);
        var attends = strategy.WillAttend(Subject.Programming, All(false), Array.Empty<IReadOnlyDictionary<Subject, bool>>());

        Assert.That(attends, Is.True);
    }

    [Test]
    public void StableNotAsked_AfterObservationWindow_StrategySkipsWhenYesterdayAllFalse()
    {
        var strategy = new ObservationalStudentStrategy(minObservationDays: 3);
        var history = Enumerable.Range(0, 3)
            .Select(_ => (IReadOnlyDictionary<Subject, bool>)All(false))
            .ToArray();

        var attends = strategy.WillAttend(Subject.Programming, All(false), history);

        Assert.That(attends, Is.False);
    }

    [Test]
    public void RandomBehaviorInHistory_EliminatesAllDeterministicHypotheses_StrategyAlwaysAttends()
    {
        var strategy = new ObservationalStudentStrategy(minObservationDays: 2);
        // День 1: вчера никого не спрашивали, но по Programming спросили -> ни одно детерминированное правило не подходит.
        var day1 = All(false);
        day1[Subject.Programming] = true;
        var day2 = All(false);

        var history = new IReadOnlyDictionary<Subject, bool>[] { day1, day2 };

        var attends = strategy.WillAttend(Subject.Programming, All(false), history);

        Assert.That(attends, Is.True);
    }

    [Test]
    public void DecisionsAreIndependentForEachSubject()
    {
        var strategy = new ObservationalStudentStrategy(minObservationDays: 2);

        // День 1: спросили только по Calculus (случайное правило для Calculus).
        var day1 = All(false);
        day1[Subject.Calculus] = true;

        // День 2: спросили только по Physics (правило "вчера спросили Calculus").
        var day2 = All(false);
        day2[Subject.Physics] = true;

        var history = new IReadOnlyDictionary<Subject, bool>[] { day1, day2 };
        var yesterday = day2;

        // Для Calculus нет детерминированных гипотез -> идти (true).
        // Для Physics единственная гипотеза AskedYesterday(Calculus); вчера Calculus=false -> можно прогулять (false).
        Assert.That(strategy.WillAttend(Subject.Calculus, yesterday, history), Is.True);
        Assert.That(strategy.WillAttend(Subject.Physics, yesterday, history), Is.False);
    }
}
