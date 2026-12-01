using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;

namespace MasterProgulov.Tests.Fakes;

public sealed class FixedStrategy : IStudentStrategy
{
    private readonly Func<Subject, int, bool> _decision;

    public FixedStrategy(bool alwaysAttend)
        : this((_, _) => alwaysAttend)
    {
    }

    public FixedStrategy(Func<Subject, int, bool> decision)
    {
        _decision = decision;
    }

    public bool WillAttend(
        Subject subject,
        IReadOnlyDictionary<Subject, bool> yesterday,
        IReadOnlyList<IReadOnlyDictionary<Subject, bool>> askedHistory) =>
        _decision(subject, askedHistory.Count + 1);
}
