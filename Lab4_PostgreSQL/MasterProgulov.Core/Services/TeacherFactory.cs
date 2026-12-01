using MasterProgulov.Core.Abstractions;
using MasterProgulov.Core.Models;

namespace MasterProgulov.Core.Services;

public static class TeacherFactory
{
    public static IReadOnlyList<Teacher> CreateRandom(IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(random);

        var subjects = Enum.GetValues<Subject>();
        var teachers = new List<Teacher>(subjects.Length);

        foreach (var subject in subjects)
        {
            var kind = (TeacherRuleKind)random.Next(3);
            var subjectA = subjects[random.Next(subjects.Length)];
            var subjectBIndex = random.Next(subjects.Length - 1);
            var subjectB = (Subject)(subjectBIndex >= (int)subjectA ? subjectBIndex + 1 : subjectBIndex);

            teachers.Add(new Teacher(subject, new TeacherRule(kind, subjectA, subjectB)));
        }

        return teachers;
    }
}
