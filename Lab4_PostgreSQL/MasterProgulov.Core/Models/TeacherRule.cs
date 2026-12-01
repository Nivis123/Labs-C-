using MasterProgulov.Core.Abstractions;

namespace MasterProgulov.Core.Models;

public sealed class TeacherRule : IEquatable<TeacherRule>
{
    public TeacherRuleKind Kind { get; }
    public Subject SubjectA { get; }
    public Subject SubjectB { get; }

    public TeacherRule(
        TeacherRuleKind kind,
        Subject subjectA = Subject.Calculus,
        Subject subjectB = Subject.LinearAlgebra)
    {
        if (subjectA == subjectB)
        {
            throw new ArgumentException(
                "Предметы A и B должны различаться.",
                nameof(subjectB));
        }

        Kind = kind;
        SubjectA = subjectA;
        SubjectB = subjectB;
    }

    public bool ShouldAsk(IReadOnlyDictionary<Subject, bool> yesterday, IRandomSource random) =>
        Kind switch
        {
            TeacherRuleKind.RandomHalf => random.NextDouble() < 0.5,
            TeacherRuleKind.AskedYesterdayForSubject => WasAsked(yesterday, SubjectA),
            TeacherRuleKind.ExclusiveOrYesterdaySubjects =>
                WasAsked(yesterday, SubjectA) != WasAsked(yesterday, SubjectB),
            _ => throw new InvalidOperationException($"Неизвестное правило преподавателя: {Kind}")
        };

    public bool PredictDeterministic(IReadOnlyDictionary<Subject, bool> yesterday) =>
        Kind switch
        {
            TeacherRuleKind.AskedYesterdayForSubject => WasAsked(yesterday, SubjectA),
            TeacherRuleKind.ExclusiveOrYesterdaySubjects =>
                WasAsked(yesterday, SubjectA) != WasAsked(yesterday, SubjectB),
            _ => throw new InvalidOperationException(
                $"Правило {Kind} не является детерминированным.")
        };

    private static bool WasAsked(IReadOnlyDictionary<Subject, bool> history, Subject subject) =>
        history.TryGetValue(subject, out var asked) && asked;

    public bool Equals(TeacherRule? other)
    {
        if (ReferenceEquals(null, other)) return false;
        if (ReferenceEquals(this, other)) return true;
        return Kind == other.Kind && SubjectA == other.SubjectA && SubjectB == other.SubjectB;
    }

    public override bool Equals(object? obj) => obj is TeacherRule other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Kind, SubjectA, SubjectB);

    public override string ToString() => Kind switch
    {
        TeacherRuleKind.RandomHalf => "RandomHalf (50%)",
        TeacherRuleKind.AskedYesterdayForSubject => $"AskedYesterday({SubjectA})",
        TeacherRuleKind.ExclusiveOrYesterdaySubjects => $"XorYesterday({SubjectA}, {SubjectB})",
        _ => Kind.ToString()
    };
}
