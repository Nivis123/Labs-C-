using MasterProgulov.Core.Models;

namespace MasterProgulov.Infrastructure.Persistence.Entities;

public sealed class SemesterSessionEntity
{
    public Guid Id { get; set; }
    public int TargetDays { get; set; }
    public int DaysProcessed { get; set; }
    public int TotalPleasure { get; set; }
    public bool IsEliminated { get; set; }
    public SimulationStatus Status { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }

    public ICollection<TeacherRuleEntity> TeacherRules { get; set; } = new List<TeacherRuleEntity>();
    public ICollection<SimulationDayEntity> Days { get; set; } = new List<SimulationDayEntity>();
}
