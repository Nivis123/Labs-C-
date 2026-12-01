using MasterProgulov.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MasterProgulov.Infrastructure.Persistence.Configurations;

public sealed class TeacherRuleConfiguration : IEntityTypeConfiguration<TeacherRuleEntity>
{
    public void Configure(EntityTypeBuilder<TeacherRuleEntity> builder)
    {
        builder.ToTable("teacher_rules");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.SessionId)
            .HasColumnName("session_id")
            .IsRequired();

        builder.Property(x => x.Subject)
            .HasColumnName("subject")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.RuleKind)
            .HasColumnName("rule_kind")
            .HasConversion<string>()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.SubjectA)
            .HasColumnName("subject_a")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.SubjectB)
            .HasColumnName("subject_b")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(x => new { x.SessionId, x.Subject })
            .IsUnique()
            .HasDatabaseName("ux_teacher_rules_session_subject");
    }
}
