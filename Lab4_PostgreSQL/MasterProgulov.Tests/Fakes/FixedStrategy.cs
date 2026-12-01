using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;

namespace MasterProgulov.Tests.Fakes;

public sealed class FixedStrategy : IStudentStrategy
{
    private readonly Func<Subject, IReadOnlyDictionary<Subject, bool>, IReadOnlyList<IReadOnlyDictionary<Subject, bool>>, bool> _attend;

    public FixedStrategy(Func<Subject, IReadOnlyDictionary<Subject, bool>, bool> attend)
        : this((subject, yesterday, _) => attend(subject, yesterday))
    {
    }

    public FixedStrategy(
        Func<Subject, IReadOnlyDictionary<Subject, bool>, IReadOnlyList<IReadOnlyDictionary<Subject, bool>>, bool> attend)
    {
        _attend = attend;
    }

    public bool WillAttend(
        Subject subject,
        IReadOnlyDictionary<Subject, bool> yesterday,
        IReadOnlyList<IReadOnlyDictionary<Subject, bool>> askedHistory) =>
        _attend(subject, yesterday, askedHistory);
}
