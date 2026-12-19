using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class PurchOrderReceiptConfiguration : IEntityTypeConfiguration<PurchOrderReceipt>
{
    public void Configure(EntityTypeBuilder<PurchOrderReceipt> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("PurchOrderReceipt", t => t.HasCheckConstraint("CK_PurchOrderReceipt_Qty", "\"Qty\" > 0"));
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_PurchOrderReceipt_Company_RecId");
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.ReceiptDate).HasColumnType("date");
        entity.Property(e => e.DocumentRef).HasMaxLength(100);
        entity.Property(e => e.Notes).HasMaxLength(500);
        entity.Property(e => e.ReceivedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ReceivedByAccount).HasMaxLength(450).IsRequired();
        entity.HasIndex(e => new { e.PurchOrderRecId, e.RequestKey }, "UQ_PurchOrderReceipt_Order_RequestKey").IsUnique();
        entity.HasIndex(e => e.PurchOrderLineRecId, "IX_PurchOrderReceipt_Line");
        entity.HasOne<PurchOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.PurchOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderReceipt_Order");
        entity.HasOne<PurchOrderLine>().WithMany().HasForeignKey(e => e.PurchOrderLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderReceipt_Line");
    }
}

public sealed class PurchOrderReceiptReversalConfiguration : IEntityTypeConfiguration<PurchOrderReceiptReversal>
{
    public void Configure(EntityTypeBuilder<PurchOrderReceiptReversal> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("PurchOrderReceiptReversal", t => t.HasCheckConstraint("CK_PurchOrderReceiptReversal_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0"));
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
        entity.Property(e => e.ReversedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ReversedByAccount).HasMaxLength(450).IsRequired();
        entity.HasIndex(e => e.ReceiptRecId, "UQ_PurchOrderReceiptReversal_Receipt").IsUnique();
        entity.HasOne<PurchOrderReceipt>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ReceiptRecId })
            .HasPrincipalKey(r => new { r.DataAreaId, r.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderReceiptReversal_Receipt");
    }
}
