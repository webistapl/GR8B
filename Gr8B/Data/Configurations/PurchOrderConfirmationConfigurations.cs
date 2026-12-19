using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class PurchOrderConfirmationConfiguration : IEntityTypeConfiguration<PurchOrderConfirmation>
{
    public void Configure(EntityTypeBuilder<PurchOrderConfirmation> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("PurchOrderConfirmation", t => t.HasCheckConstraint("CK_PurchOrderConfirmation_Version", "\"VersionNo\" >= 1"));
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.PurchOrderNumber).HasMaxLength(20).IsRequired();
        entity.Property(e => e.Notes).HasMaxLength(500);
        entity.Property(e => e.TotalAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.ConfirmationDate).HasColumnType("date");
        entity.Property(e => e.ConfirmedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ConfirmedByAccount).HasMaxLength(450);
        entity.HasIndex(e => new { e.PurchOrderRecId, e.VersionNo }, "UQ_PurchOrderConfirmation_Order_Version").IsUnique();
        entity.HasIndex(e => new { e.PurchOrderRecId, e.RequestKey }, "UQ_PurchOrderConfirmation_Order_RequestKey").IsUnique();
        entity.HasOne<PurchOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.PurchOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderConfirmation_Order");
    }
}

public sealed class PurchOrderConfirmationLineConfiguration : IEntityTypeConfiguration<PurchOrderConfirmationLine>
{
    public void Configure(EntityTypeBuilder<PurchOrderConfirmationLine> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("PurchOrderConfirmationLine", t => t.HasCheckConstraint("CK_PurchOrderConfirmationLine_Qty", "\"Qty\" > 0"));
        entity.Property(e => e.ItemCode).HasMaxLength(50).IsRequired();
        entity.Property(e => e.ItemName).HasMaxLength(250).IsRequired();
        entity.Property(e => e.UnitCode).HasMaxLength(20).IsRequired();
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.Price).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.DiscountPercentage).HasColumnType("numeric(5, 2)");
        entity.Property(e => e.DiscountAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.TotalAmount).HasColumnType("numeric(19, 4)");
        entity.HasIndex(e => e.ConfirmationRecId, "IX_PurchOrderConfirmationLine_Confirmation");
        entity.HasOne(e => e.Confirmation).WithMany(c => c.Lines).HasForeignKey(e => e.ConfirmationRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderConfirmationLine_Confirmation");
        entity.HasOne<PurchOrderLine>().WithMany().HasForeignKey(e => e.PurchOrderLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderConfirmationLine_Line");
    }
}

public sealed class PurchOrderChangeConfiguration : IEntityTypeConfiguration<PurchOrderChange>
{
    public void Configure(EntityTypeBuilder<PurchOrderChange> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("PurchOrderChange", t =>
        {
            t.HasCheckConstraint("CK_PurchOrderChange_Action", "\"Action\" IN ('Reopen','CancelRemainder','CancelDraft')");
            t.HasCheckConstraint("CK_PurchOrderChange_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
            t.HasCheckConstraint("CK_PurchOrderChange_Qty", "\"Qty\" IS NULL OR \"Qty\" > 0");
        });
        entity.Property(e => e.Action).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ChangedByAccount).HasMaxLength(450);
        entity.HasIndex(e => e.PurchOrderRecId, "IX_PurchOrderChange_Order");
        entity.HasOne<PurchOrder>().WithMany().HasForeignKey(e => e.PurchOrderRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderChange_Order");
    }
}
