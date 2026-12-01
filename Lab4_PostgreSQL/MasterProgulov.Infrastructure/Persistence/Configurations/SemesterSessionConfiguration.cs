using MasterProgulov.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MasterProgulov.Infrastructure.Persistence.Configurations;

public sealed class SemesterSessionConfiguration : IEntityTypeConfiguration<SemesterSessionEntity>
{
    public void Configure(EntityTypeBuilder<SemesterSessionEntity> builder)
    {
        builder.ToTable("semester_sessions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.TargetDays)
            .HasColumnName("target_days")
            .IsRequired();

        builder.Property(x => x.DaysProcessed)
            .HasColumnName("days_processed")
            .IsRequired();

        builder.Property(x => x.TotalPleasure)
            .HasColumnName("total_pleasure")
            .IsRequired();

        builder.Property(x => x.IsEliminated)
            .HasColumnName("is_eliminated")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .IsRequired();

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("ix_semester_sessions_status");

        builder.HasMany(x => x.TeacherRules)
            .WithOne(x => x.Session)
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Days)
            .WithOne(x => x.Session)
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
