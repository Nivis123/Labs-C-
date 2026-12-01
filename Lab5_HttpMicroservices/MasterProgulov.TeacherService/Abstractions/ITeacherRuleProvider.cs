using MasterProgulov.Core.Models;

namespace MasterProgulov.TeacherService.Abstractions;

public interface ITeacherRuleProvider
{
    Subject Subject { get; }
    TeacherRule GetOrCreateRule(Guid sessionId);
}
