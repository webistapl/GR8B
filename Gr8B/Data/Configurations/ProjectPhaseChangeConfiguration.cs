using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

/// <summary>Dziennik zmian fazy projektu (TSK-029): złożony FK do projektu w spółce, idempotencja przez klucz żądania.</summary>
public sealed class ProjectPhaseChangeConfiguration : IEntityTypeConfiguration<ProjectPhaseChange>
{
    public void Configure(EntityTypeBuilder<ProjectPhaseChange> entity)
    {
        const string phases = "('CREATED','IN_PROGRESS','EXECUTED','CLOSED','ON_HOLD','CANCELLED')";
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProjectPhaseChange", t =>
        {
            t.HasCheckConstraint("CK_ProjectPhaseChange_FromPhase", "\"FromPhase\" IN " + phases);
            t.HasCheckConstraint("CK_ProjectPhaseChange_ToPhase", "\"ToPhase\" IN " + phases);
            t.HasCheckConstraint("CK_ProjectPhaseChange_Exception", "NOT \"IsException\" OR (\"ToPhase\" = 'CLOSED' AND \"Reason\" IS NOT NULL)");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.FromPhase).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.ToPhase).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.OpenIssues).HasMaxLength(4000);
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ChangedByAccount).HasMaxLength(450).IsRequired();
        entity.HasIndex(e => new { e.ProjectRecId, e.RequestKey }, "UQ_ProjectPhaseChange_Project_RequestKey").IsUnique();
        entity.HasOne<ProjTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ProjectRecId })
            .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProjectPhaseChange_Project");
    }
}
