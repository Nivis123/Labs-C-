using MasterProgulov.Core.Models;

namespace MasterProgulov.Infrastructure.Persistence.Entities;

public sealed class TeacherRuleEntity
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Subject Subject { get; set; }
    public TeacherRuleKind RuleKind { get; set; }
    public Subject SubjectA { get; set; }
    public Subject SubjectB { get; set; }

    public SemesterSessionEntity Session { get; set; } = null!;
}
