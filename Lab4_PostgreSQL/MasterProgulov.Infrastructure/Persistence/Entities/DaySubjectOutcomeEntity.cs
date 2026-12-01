using MasterProgulov.Core.Models;

namespace MasterProgulov.Infrastructure.Persistence.Entities;

public sealed class DaySubjectOutcomeEntity
{
    public Guid Id { get; set; }
    public Guid SimulationDayId { get; set; }
    public Subject Subject { get; set; }
    public bool WasAsked { get; set; }
    public bool StudentAttended { get; set; }

    public SimulationDayEntity SimulationDay { get; set; } = null!;
}
