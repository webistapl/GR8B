using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class SalesFulfillmentConfiguration : IEntityTypeConfiguration<SalesFulfillment>
{
    public void Configure(EntityTypeBuilder<SalesFulfillment> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesFulfillment", t => t.HasCheckConstraint("CK_SalesFulfillment_No", "\"FulfillmentNo\" >= 1"));
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Notes).HasMaxLength(500);
        entity.Property(e => e.ConfirmedByAccount).HasMaxLength(450);
        entity.Property(e => e.ActualDate).HasColumnType("date");
        entity.Property(e => e.ConfirmedDateTime).HasColumnType("timestamp with time zone");
        entity.HasIndex(e => new { e.SalesOrderRecId, e.FulfillmentNo }, "UQ_SalesFulfillment_Order_No").IsUnique();
        entity.HasIndex(e => new { e.SalesOrderRecId, e.RequestKey }, "UQ_SalesFulfillment_Order_RequestKey").IsUnique();
        entity.HasOne<SalesOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SalesOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesFulfillment_Order");
    }
}

public sealed class SalesFulfillmentLineConfiguration : IEntityTypeConfiguration<SalesFulfillmentLine>
{
    public void Configure(EntityTypeBuilder<SalesFulfillmentLine> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesFulfillmentLine", t =>
        {
            t.HasCheckConstraint("CK_SalesFulfillmentLine_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_SalesFulfillmentLine_Kind", "\"Kind\" IN ('Goods','Service')");
            t.HasCheckConstraint("CK_SalesFulfillmentLine_Goods",
                "\"Kind\" <> 'Goods' OR COALESCE(length(btrim(\"DeliveryPlace\")),0) > 0");
            t.HasCheckConstraint("CK_SalesFulfillmentLine_Service",
                "\"Kind\" <> 'Service' OR (COALESCE(length(btrim(\"ServiceDescription\")),0) > 0 AND COALESCE(length(btrim(\"AcceptedByPerson\")),0) > 0)");
        });
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.Kind).HasMaxLength(10).IsUnicode(false);
        entity.Property(e => e.DeliveryPlace).HasMaxLength(250);
        entity.Property(e => e.ProofReference).HasMaxLength(250);
        entity.Property(e => e.ServiceDescription).HasMaxLength(500);
        entity.Property(e => e.AcceptedByPerson).HasMaxLength(150);
        entity.HasIndex(e => e.SalesOrderLineRecId, "IX_SalesFulfillmentLine_OrderLine");
        entity.HasIndex(e => new { e.FulfillmentRecId, e.SalesOrderLineRecId }, "UQ_SalesFulfillmentLine_Fulfillment_Line").IsUnique();
        entity.HasOne(e => e.Fulfillment).WithMany(f => f.Lines)
            .HasForeignKey(e => e.FulfillmentRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesFulfillmentLine_Fulfillment");
        entity.HasOne<SalesOrderLine>().WithMany()
            .HasForeignKey(e => e.SalesOrderLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesFulfillmentLine_OrderLine");
    }
}
