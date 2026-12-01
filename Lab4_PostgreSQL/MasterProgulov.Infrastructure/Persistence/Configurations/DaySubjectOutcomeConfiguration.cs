using MasterProgulov.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MasterProgulov.Infrastructure.Persistence.Configurations;

public sealed class DaySubjectOutcomeConfiguration : IEntityTypeConfiguration<DaySubjectOutcomeEntity>
{
    public void Configure(EntityTypeBuilder<DaySubjectOutcomeEntity> builder)
    {
        builder.ToTable("day_subject_outcomes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.SimulationDayId)
            .HasColumnName("simulation_day_id")
            .IsRequired();

        builder.Property(x => x.Subject)
            .HasColumnName("subject")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.WasAsked)
            .HasColumnName("was_asked")
            .IsRequired();

        builder.Property(x => x.StudentAttended)
            .HasColumnName("student_attended")
            .IsRequired();

        builder.HasIndex(x => new { x.SimulationDayId, x.Subject })
            .IsUnique()
            .HasDatabaseName("ux_day_subject_outcomes_day_subject");
    }
}
