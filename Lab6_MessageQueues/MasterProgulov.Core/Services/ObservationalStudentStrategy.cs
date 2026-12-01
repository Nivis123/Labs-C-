using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;

namespace MasterProgulov.Core.Services;


public sealed class ObservationalStudentStrategy : IStudentStrategy
{
    private static readonly IReadOnlyList<TeacherRule> AllDeterministicHypotheses = BuildAllDeterministicHypotheses();
    private static readonly IReadOnlyDictionary<Subject, bool> EmptyYesterday =
        Enum.GetValues<Subject>().ToDictionary(s => s, _ => false);

    public int MinObservationDays { get; }

    public ObservationalStudentStrategy(int minObservationDays = 6)
    {
        if (minObservationDays < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minObservationDays),
                "Минимальное число дней наблюдений не может быть отрицательным.");
        }

        MinObservationDays = minObservationDays;
    }

    public bool WillAttend(
        Subject subject,
        IReadOnlyDictionary<Subject, bool> yesterday,
        IReadOnlyList<IReadOnlyDictionary<Subject, bool>> askedHistory)
    {
        ArgumentNullException.ThrowIfNull(yesterday);
        ArgumentNullException.ThrowIfNull(askedHistory);

        if (askedHistory.Count < MinObservationDays)
        {
            return true;
        }

        var consistentHypotheses = FindConsistentHypotheses(subject, askedHistory);

        if (consistentHypotheses.Count == 0)
        {
            return true;
        }

        foreach (var hypothesis in consistentHypotheses)
        {
            if (hypothesis.PredictDeterministic(yesterday))
            {
                return true;
            }
        }

        return false;
    }

    public static IReadOnlyList<TeacherRule> FindConsistentHypotheses(
        Subject subject,
        IReadOnlyList<IReadOnlyDictionary<Subject, bool>> askedHistory)
    {
        var candidates = new List<TeacherRule>(AllDeterministicHypotheses);

        for (var dayIndex = 0; dayIndex < askedHistory.Count && candidates.Count > 0; dayIndex++)
        {
            var prevDay = dayIndex == 0 ? EmptyYesterday : askedHistory[dayIndex - 1];
            var actualAsked = askedHistory[dayIndex].TryGetValue(subject, out var asked) && asked;

            candidates.RemoveAll(rule => rule.PredictDeterministic(prevDay) != actualAsked);
        }

        return candidates;
    }

    private static IReadOnlyList<TeacherRule> BuildAllDeterministicHypotheses()
    {
        var subjects = Enum.GetValues<Subject>();
        var list = new List<TeacherRule>();

        foreach (var a in subjects)
        {
            var fallbackB = a == Subject.Calculus ? Subject.LinearAlgebra : Subject.Calculus;
            list.Add(new TeacherRule(TeacherRuleKind.AskedYesterdayForSubject, a, fallbackB));
        }

        for (var i = 0; i < subjects.Length; i++)
        {
            for (var j = i + 1; j < subjects.Length; j++)
            {
                list.Add(new TeacherRule(
                    TeacherRuleKind.ExclusiveOrYesterdaySubjects,
                    subjects[i],
                    subjects[j]));
            }
        }

        return list;
    }
}
