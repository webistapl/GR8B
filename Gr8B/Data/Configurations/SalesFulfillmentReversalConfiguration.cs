using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class SalesFulfillmentReversalConfiguration : IEntityTypeConfiguration<SalesFulfillmentReversal>
{
    public void Configure(EntityTypeBuilder<SalesFulfillmentReversal> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesFulfillmentReversal", t =>
        {
            t.HasCheckConstraint("CK_SalesFulfillmentReversal_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_SalesFulfillmentReversal_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
        entity.Property(e => e.ReversedByAccount).HasMaxLength(450);
        entity.Property(e => e.ReversedDateTime).HasColumnType("timestamp with time zone");
        entity.HasIndex(e => new { e.SalesOrderRecId, e.RequestKey }, "UQ_SalesFulfillmentReversal_Order_RequestKey").IsUnique();
        entity.HasIndex(e => e.FulfillmentLineRecId, "IX_SalesFulfillmentReversal_Line");
        entity.HasOne(e => e.FulfillmentLine).WithMany()
            .HasForeignKey(e => e.FulfillmentLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesFulfillmentReversal_Line");
        entity.HasOne<SalesOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SalesOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesFulfillmentReversal_Order");
    }
}
