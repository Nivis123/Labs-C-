namespace MasterProgulov.Infrastructure.Persistence.Entities;

public sealed class SimulationDayEntity
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public int DayNumber { get; set; }
    public int PleasureGained { get; set; }
    public int TotalPleasure { get; set; }
    public double AveragePleasure { get; set; }
    public bool Eliminated { get; set; }
    public DateTimeOffset ProcessedAtUtc { get; set; }

    public SemesterSessionEntity Session { get; set; } = null!;
    public ICollection<DaySubjectOutcomeEntity> SubjectOutcomes { get; set; } = new List<DaySubjectOutcomeEntity>();
}
