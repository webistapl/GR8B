using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class WorkExecutionCardConfiguration : IEntityTypeConfiguration<WorkExecutionCard>
{
    public void Configure(EntityTypeBuilder<WorkExecutionCard> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("WorkExecutionCard", t =>
        {
            t.HasCheckConstraint("CK_WorkExecutionCard_Status", "\"Status\" IN ('Draft','Submitted','Approved','Rejected','Withdrawn')");
            t.HasCheckConstraint("CK_WorkExecutionCard_Hours", "\"Hours\" > 0 AND \"Hours\" <= 24");
            t.HasCheckConstraint("CK_WorkExecutionCard_Qty", "(\"Qty\" IS NULL AND \"UnitCode\" IS NULL) OR (\"Qty\" > 0 AND COALESCE(length(btrim(\"UnitCode\")),0) > 0)");
            t.HasCheckConstraint("CK_WorkExecutionCard_Result", "COALESCE(length(btrim(\"Result\")),0) > 0");
            t.HasCheckConstraint("CK_WorkExecutionCard_Reason", "\"Status\" NOT IN ('Rejected','Withdrawn') OR COALESCE(length(btrim(\"StatusReason\")),0) > 0");
            t.HasCheckConstraint("CK_WorkExecutionCard_No", "\"CardNo\" >= 1");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.WorkDate).HasColumnType("date");
        entity.Property(e => e.Hours).HasColumnType("numeric(9, 2)");
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.UnitCode).HasMaxLength(20);
        entity.Property(e => e.Result).HasMaxLength(1000).IsRequired();
        entity.Property(e => e.Comment).HasMaxLength(1000);
        entity.Property(e => e.Status).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.StatusReason).HasMaxLength(500);
        entity.Property(e => e.CreatedByAccount).HasMaxLength(450);
        entity.Property(e => e.CreatedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasIndex(e => new { e.WorkOrderRecId, e.CardNo }, "UQ_WorkExecutionCard_Order_No").IsUnique();
        entity.HasIndex(e => new { e.WorkOrderRecId, e.RequestKey }, "UQ_WorkExecutionCard_Order_RequestKey").IsUnique();
        entity.HasOne<WorkOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.WorkOrderRecId })
            .HasPrincipalKey(w => new { w.DataAreaId, w.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkExecutionCard_WorkOrder");
        entity.HasOne<Employee>().WithMany().HasForeignKey(e => e.ExecutorEmployeeId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkExecutionCard_Executor");
    }
}

public sealed class WorkExecutionReviewConfiguration : IEntityTypeConfiguration<WorkExecutionReview>
{
    public void Configure(EntityTypeBuilder<WorkExecutionReview> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("WorkExecutionReview", t =>
        {
            t.HasCheckConstraint("CK_WorkExecutionReview_Action", "\"Action\" IN ('Submit','Approve','Reject','Withdraw')");
            t.HasCheckConstraint("CK_WorkExecutionReview_Reason", "\"Action\" NOT IN ('Reject','Withdraw') OR COALESCE(length(btrim(\"Reason\")),0) > 0");
        });
        entity.Property(e => e.Action).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.ChangedByAccount).HasMaxLength(450);
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
        entity.HasIndex(e => e.CardRecId, "IX_WorkExecutionReview_Card");
        entity.HasOne<WorkExecutionCard>().WithMany().HasForeignKey(e => e.CardRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkExecutionReview_Card");
    }
}

public sealed class WorkExecutionReversalConfiguration : IEntityTypeConfiguration<WorkExecutionReversal>
{
    public void Configure(EntityTypeBuilder<WorkExecutionReversal> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("WorkExecutionReversal", t => t.HasCheckConstraint("CK_WorkExecutionReversal_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0"));
        entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
        entity.Property(e => e.ReversedByAccount).HasMaxLength(450);
        entity.Property(e => e.ReversedDateTime).HasColumnType("timestamp with time zone");
        entity.HasIndex(e => e.CardRecId, "UQ_WorkExecutionReversal_Card").IsUnique(); // jedna karta może być odwrócona raz
        entity.HasOne<WorkExecutionCard>().WithMany().HasForeignKey(e => e.CardRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkExecutionReversal_Card");
    }
}
