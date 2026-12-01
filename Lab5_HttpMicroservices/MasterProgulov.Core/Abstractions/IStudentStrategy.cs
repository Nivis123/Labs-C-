using MasterProgulov.Core.Models;

namespace MasterProgulov.Core.Abstractions;


public interface IStudentStrategy
{
    bool WillAttend(
        Subject subject,
        IReadOnlyDictionary<Subject, bool> yesterday,
        IReadOnlyList<IReadOnlyDictionary<Subject, bool>> askedHistory);
}
