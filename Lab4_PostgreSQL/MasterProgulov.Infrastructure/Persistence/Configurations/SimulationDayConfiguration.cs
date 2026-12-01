using MasterProgulov.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MasterProgulov.Infrastructure.Persistence.Configurations;

public sealed class SimulationDayConfiguration : IEntityTypeConfiguration<SimulationDayEntity>
{
    public void Configure(EntityTypeBuilder<SimulationDayEntity> builder)
    {
        builder.ToTable("simulation_days");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.SessionId)
            .HasColumnName("session_id")
            .IsRequired();

        builder.Property(x => x.DayNumber)
            .HasColumnName("day_number")
            .IsRequired();

        builder.Property(x => x.PleasureGained)
            .HasColumnName("pleasure_gained")
            .IsRequired();

        builder.Property(x => x.TotalPleasure)
            .HasColumnName("total_pleasure")
            .IsRequired();

        builder.Property(x => x.AveragePleasure)
            .HasColumnName("average_pleasure")
            .IsRequired();

        builder.Property(x => x.Eliminated)
            .HasColumnName("eliminated")
            .IsRequired();

        builder.Property(x => x.ProcessedAtUtc)
            .HasColumnName("processed_at_utc")
            .IsRequired();

        builder.HasIndex(x => new { x.SessionId, x.DayNumber })
            .IsUnique()
            .HasDatabaseName("ux_simulation_days_session_day");

        builder.HasMany(x => x.SubjectOutcomes)
            .WithOne(x => x.SimulationDay)
            .HasForeignKey(x => x.SimulationDayId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
