using MasterProgulov.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace MasterProgulov.Infrastructure.Persistence;

public sealed class MasterProgulovDbContext : DbContext
{
    public MasterProgulovDbContext(DbContextOptions<MasterProgulovDbContext> options)
        : base(options)
    {
    }

    public DbSet<SemesterSessionEntity> SemesterSessions => Set<SemesterSessionEntity>();
    public DbSet<TeacherRuleEntity> TeacherRules => Set<TeacherRuleEntity>();
    public DbSet<SimulationDayEntity> SimulationDays => Set<SimulationDayEntity>();
    public DbSet<DaySubjectOutcomeEntity> DaySubjectOutcomes => Set<DaySubjectOutcomeEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MasterProgulovDbContext).Assembly);
    }
}
