using MasterProgulov.Core.Models;

namespace MasterProgulov.TeacherService.Options;

public sealed class TeacherServiceOptions
{
    public const string SectionName = "Teacher";

    public Subject Subject { get; set; } = Subject.Calculus;
    public string HistoryServiceUrl { get; set; } = "http://localhost:5100";
    public int? Seed { get; set; }
    
    public TeacherRuleKind? FixedRuleKind { get; set; }
    public Subject? FixedSubjectA { get; set; }
    public Subject? FixedSubjectB { get; set; }
}
