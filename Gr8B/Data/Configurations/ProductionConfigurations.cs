using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class ProductionTemplateConfiguration : IEntityTypeConfiguration<ProductionTemplate>
{
    public void Configure(EntityTypeBuilder<ProductionTemplate> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProductionTemplate", t =>
        {
            t.HasCheckConstraint("CK_ProductionTemplate_BaseQty", "\"BaseQty\" > 0");
            t.HasCheckConstraint("CK_ProductionTemplate_Version", "\"VersionNo\" >= 1");
            t.HasCheckConstraint("CK_ProductionTemplate_Name", "COALESCE(length(btrim(\"Name\")),0) > 0");
        });
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_ProductionTemplate_Company_RecId");
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
        entity.Property(e => e.BaseQty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.CreatedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CreatedByAccount).HasMaxLength(450).IsRequired();
        entity.HasIndex(e => new { e.DataAreaId, e.ItemId, e.VersionNo }, "UQ_ProductionTemplate_Company_Item_Version").IsUnique();
        entity.HasOne<InventTable>().WithMany().HasForeignKey(e => e.ItemId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionTemplate_Item");
    }
}

public sealed class ProductionTemplateOperationConfiguration : IEntityTypeConfiguration<ProductionTemplateOperation>
{
    public void Configure(EntityTypeBuilder<ProductionTemplateOperation> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProductionTemplateOperation", t =>
        {
            t.HasCheckConstraint("CK_ProductionTemplateOperation_No", "\"OperationNo\" > 0");
            t.HasCheckConstraint("CK_ProductionTemplateOperation_Hours", "\"PlannedHours\" >= 0");
            t.HasCheckConstraint("CK_ProductionTemplateOperation_Name", "COALESCE(length(btrim(\"Name\")),0) > 0");
        });
        entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
        entity.Property(e => e.PlannedHours).HasColumnType("numeric(9, 2)");
        entity.HasIndex(e => new { e.TemplateRecId, e.OperationNo }, "UQ_ProductionTemplateOperation_Template_No").IsUnique();
        entity.HasOne<ProductionTemplate>().WithMany(t => t.Operations).HasForeignKey(e => e.TemplateRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionTemplateOperation_Template");
    }
}

public sealed class ProductionTemplateComponentConfiguration : IEntityTypeConfiguration<ProductionTemplateComponent>
{
    public void Configure(EntityTypeBuilder<ProductionTemplateComponent> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProductionTemplateComponent", t =>
        {
            t.HasCheckConstraint("CK_ProductionTemplateComponent_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_ProductionTemplateComponent_No", "\"LineNo\" > 0");
        });
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.HasIndex(e => new { e.TemplateRecId, e.LineNo }, "UQ_ProductionTemplateComponent_Template_No").IsUnique();
        entity.HasOne<ProductionTemplate>().WithMany(t => t.Components).HasForeignKey(e => e.TemplateRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionTemplateComponent_Template");
        entity.HasOne<InventTable>().WithMany().HasForeignKey(e => e.ItemId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionTemplateComponent_Item");
        entity.HasOne<UnitTable>().WithMany().HasForeignKey(e => e.UnitId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionTemplateComponent_Unit");
    }
}

public sealed class ProductionOrderConfiguration : IEntityTypeConfiguration<ProductionOrder>
{
    public void Configure(EntityTypeBuilder<ProductionOrder> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProductionOrder", t =>
        {
            t.HasCheckConstraint("CK_ProductionOrder_Status", "\"Status\" IN ('Created','Planned','Released','Cancelled')");
            t.HasCheckConstraint("CK_ProductionOrder_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_ProductionOrder_Dates", "\"PlannedEnd\" >= \"PlannedStart\"");
            t.HasCheckConstraint("CK_ProductionOrder_Reason", "\"Status\" <> 'Cancelled' OR COALESCE(length(btrim(\"StatusReason\")),0) > 0");
        });
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_ProductionOrder_Company_RecId");
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.OrderNo).HasMaxLength(50).IsRequired();
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.Status).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.StatusReason).HasMaxLength(500);
        entity.Property(e => e.PlannedStart).HasColumnType("date");
        entity.Property(e => e.PlannedEnd).HasColumnType("date");
        entity.Property(e => e.CreatedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CreatedByAccount).HasMaxLength(450).IsRequired();
        entity.Property(e => e.Version).IsRowVersion();
        entity.HasIndex(e => new { e.DataAreaId, e.OrderNo }, "UQ_ProductionOrder_Company_No").IsUnique();
        entity.HasIndex(e => new { e.DataAreaId, e.RequestKey }, "UQ_ProductionOrder_Company_RequestKey").IsUnique();
        entity.HasIndex(e => e.ProjectRecId, "IX_ProductionOrder_Project");
        entity.HasIndex(e => e.SalesOrderLineRecId, "IX_ProductionOrder_SalesLine");
        entity.HasOne<ProjTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ProjectRecId })
            .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrder_Project");
        entity.HasOne<SalesOrderLine>().WithMany().HasForeignKey(e => e.SalesOrderLineRecId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrder_SalesOrderLine");
        entity.HasOne<InventTable>().WithMany().HasForeignKey(e => e.ItemId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrder_Item");
        entity.HasOne<UnitTable>().WithMany().HasForeignKey(e => e.UnitId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrder_Unit");
        entity.HasOne<Employee>().WithMany().HasForeignKey(e => e.ResponsibleEmployeeId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrder_Responsible");
        entity.HasOne<ProductionTemplate>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.TemplateRecId })
            .HasPrincipalKey(t => new { t.DataAreaId, t.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrder_Template");
    }
}

public sealed class ProductionOrderOperationConfiguration : IEntityTypeConfiguration<ProductionOrderOperation>
{
    public void Configure(EntityTypeBuilder<ProductionOrderOperation> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProductionOrderOperation", t =>
        {
            t.HasCheckConstraint("CK_ProductionOrderOperation_No", "\"OperationNo\" > 0");
            t.HasCheckConstraint("CK_ProductionOrderOperation_Hours", "\"PlannedHours\" >= 0");
            t.HasCheckConstraint("CK_ProductionOrderOperation_Name", "COALESCE(length(btrim(\"Name\")),0) > 0");
        });
        entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
        entity.Property(e => e.PlannedHours).HasColumnType("numeric(9, 2)");
        entity.HasIndex(e => new { e.ProductionOrderRecId, e.OperationNo }, "UQ_ProductionOrderOperation_Order_No").IsUnique();
        entity.HasOne<ProductionOrder>().WithMany(o => o.Operations).HasForeignKey(e => e.ProductionOrderRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrderOperation_Order");
    }
}

public sealed class ProductionOrderComponentConfiguration : IEntityTypeConfiguration<ProductionOrderComponent>
{
    public void Configure(EntityTypeBuilder<ProductionOrderComponent> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProductionOrderComponent", t =>
        {
            t.HasCheckConstraint("CK_ProductionOrderComponent_Qty", "\"QtyRequired\" > 0");
            t.HasCheckConstraint("CK_ProductionOrderComponent_No", "\"LineNo\" > 0");
        });
        entity.Property(e => e.QtyRequired).HasColumnType("numeric(18, 4)");
        entity.HasIndex(e => new { e.ProductionOrderRecId, e.LineNo }, "UQ_ProductionOrderComponent_Order_No").IsUnique();
        entity.HasOne<ProductionOrder>().WithMany(o => o.Components).HasForeignKey(e => e.ProductionOrderRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrderComponent_Order");
        entity.HasOne<InventTable>().WithMany().HasForeignKey(e => e.ItemId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrderComponent_Item");
        entity.HasOne<UnitTable>().WithMany().HasForeignKey(e => e.UnitId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrderComponent_Unit");
    }
}

public sealed class ProductionOrderStatusChangeConfiguration : IEntityTypeConfiguration<ProductionOrderStatusChange>
{
    public void Configure(EntityTypeBuilder<ProductionOrderStatusChange> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("ProductionOrderStatusChange", t =>
        {
            t.HasCheckConstraint("CK_ProductionOrderStatusChange_Action", "\"Action\" IN ('Create','Plan','Release','Cancel')");
            t.HasCheckConstraint("CK_ProductionOrderStatusChange_Reason", "\"Action\" <> 'Cancel' OR COALESCE(length(btrim(\"Reason\")),0) > 0");
        });
        entity.Property(e => e.Action).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.FromStatus).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.ToStatus).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ChangedByAccount).HasMaxLength(450).IsRequired();
        entity.HasIndex(e => e.ProductionOrderRecId, "IX_ProductionOrderStatusChange_Order");
        entity.HasOne<ProductionOrder>().WithMany().HasForeignKey(e => e.ProductionOrderRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionOrderStatusChange_Order");
    }
}
