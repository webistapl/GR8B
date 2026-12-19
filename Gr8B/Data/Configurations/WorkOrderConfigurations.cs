using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class WorkOrderConfiguration : IEntityTypeConfiguration<WorkOrder>
{
    public void Configure(EntityTypeBuilder<WorkOrder> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("WorkOrder", t =>
        {
            t.HasCheckConstraint("CK_WorkOrder_Status", "\"Status\" IN ('Draft','Released','OnHold','Closed','Cancelled')");
            t.HasCheckConstraint("CK_WorkOrder_Dates", "\"PlannedEnd\" >= \"PlannedStart\"");
            t.HasCheckConstraint("CK_WorkOrder_Hours", "\"PlannedHours\" IS NULL OR \"PlannedHours\" >= 0");
            t.HasCheckConstraint("CK_WorkOrder_Text", "COALESCE(length(btrim(\"Name\")),0) > 0 AND COALESCE(length(btrim(\"Scope\")),0) > 0");
            t.HasCheckConstraint("CK_WorkOrder_ProductionSource", "(\"ProductionOrderRecId\" IS NULL) = (\"ProductionOperationRecId\" IS NULL)");
            t.HasCheckConstraint("CK_WorkOrder_SingleSource", "\"SalesOrderLineRecId\" IS NULL OR \"ProductionOrderRecId\" IS NULL");
            t.HasCheckConstraint("CK_WorkOrder_Reason", "\"Status\" NOT IN ('OnHold','Cancelled') OR COALESCE(length(btrim(\"StatusReason\")),0) > 0");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.WorkOrderNo).HasMaxLength(50).IsRequired();
        entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
        entity.Property(e => e.Scope).HasMaxLength(2000).IsRequired();
        entity.Property(e => e.Status).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.StatusReason).HasMaxLength(500);
        entity.Property(e => e.PlannedStart).HasColumnType("date");
        entity.Property(e => e.PlannedEnd).HasColumnType("date");
        entity.Property(e => e.PlannedHours).HasColumnType("numeric(9, 2)");
        entity.Property(e => e.CreatedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CreatedByAccount).HasMaxLength(450);
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_WorkOrder_DataAreaId_RecId");
        entity.HasIndex(e => new { e.DataAreaId, e.WorkOrderNo }, "UQ_WorkOrder_Company_No").IsUnique();
        entity.HasIndex(e => new { e.DataAreaId, e.RequestKey }, "UQ_WorkOrder_Company_RequestKey").IsUnique();
        entity.HasIndex(e => e.ProjectRecId, "IX_WorkOrder_Project");
        entity.HasOne<ProjTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ProjectRecId })
            .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkOrder_Project");
        entity.HasOne<SalesOrderLine>().WithMany().HasForeignKey(e => e.SalesOrderLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkOrder_SalesOrderLine");
        entity.HasIndex(e => e.ProductionOperationRecId, "IX_WorkOrder_ProductionOperation");
        // OP11-B: zlecenie produkcyjne tej samej spółki i tego samego projektu; operacja należy do tego zlecenia.
        entity.HasOne<ProductionOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ProductionOrderRecId, e.ProjectRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId, o.ProjectRecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkOrder_ProductionOrder");
        entity.HasOne<ProductionOrderOperation>().WithMany()
            .HasForeignKey(e => new { e.ProductionOrderRecId, e.ProductionOperationRecId })
            .HasPrincipalKey(o => new { o.ProductionOrderRecId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkOrder_ProductionOperation");
        entity.HasOne<Employee>().WithMany().HasForeignKey(e => e.ResponsibleEmployeeId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkOrder_Responsible");
    }
}

public sealed class WorkOrderStatusChangeConfiguration : IEntityTypeConfiguration<WorkOrderStatusChange>
{
    public void Configure(EntityTypeBuilder<WorkOrderStatusChange> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("WorkOrderStatusChange", t =>
        {
            t.HasCheckConstraint("CK_WorkOrderStatusChange_Action", "\"Action\" IN ('Create','Release','Hold','Resume','Cancel','Close')");
            t.HasCheckConstraint("CK_WorkOrderStatusChange_Reason", "\"Action\" NOT IN ('Hold','Cancel') OR COALESCE(length(btrim(\"Reason\")),0) > 0");
        });
        entity.Property(e => e.Action).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.FromStatus).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.ToStatus).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ChangedByAccount).HasMaxLength(450);
        entity.HasIndex(e => e.WorkOrderRecId, "IX_WorkOrderStatusChange_WorkOrder");
        entity.HasOne<WorkOrder>().WithMany().HasForeignKey(e => e.WorkOrderRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_WorkOrderStatusChange_WorkOrder");
    }
}
