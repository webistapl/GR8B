using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class SettlementDraftConfiguration : IEntityTypeConfiguration<SettlementDraft>
{
    public void Configure(EntityTypeBuilder<SettlementDraft> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SettlementDraft", t =>
        {
            t.HasCheckConstraint("CK_SettlementDraft_Status", "\"Status\" IN ('Draft','Cancelled')");
            t.HasCheckConstraint("CK_SettlementDraft_Version", "\"ConfirmationVersionNo\" >= 1");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.DraftNumber).HasMaxLength(50).IsRequired();
        entity.Property(e => e.Status).HasMaxLength(20).IsUnicode(false).IsRequired();
        entity.Property(e => e.Notes).HasMaxLength(500);
        entity.Property(e => e.NetAmount).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.ProposedDate).HasColumnType("date");
        entity.Property(e => e.CreatedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CreatedByAccount).HasMaxLength(450);
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasIndex(e => new { e.DataAreaId, e.DraftNumber }, "UQ_SettlementDraft_Company_Number").IsUnique();
        entity.HasIndex(e => new { e.SalesOrderRecId, e.RequestKey }, "UQ_SettlementDraft_Order_RequestKey").IsUnique();
        entity.HasIndex(e => e.SalesOrderRecId, "IX_SettlementDraft_Order");
        entity.HasAlternateKey(e => new { e.RecId, e.SalesOrderRecId }).HasName("AK_SettlementDraft_RecId_Order");
        entity.HasOne<SalesOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SalesOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SettlementDraft_Order");
    }
}

public sealed class SettlementDraftLineConfiguration : IEntityTypeConfiguration<SettlementDraftLine>
{
    public void Configure(EntityTypeBuilder<SettlementDraftLine> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SettlementDraftLine", t =>
        {
            t.HasCheckConstraint("CK_SettlementDraftLine_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_SettlementDraftLine_Discount", "\"DiscountPercentage\" BETWEEN 0 AND 100");
        });
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.SalesPrice).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.DiscountPercentage).HasColumnType("numeric(9, 4)");
        entity.Property(e => e.NetAmount).HasColumnType("numeric(18, 2)");
        entity.HasIndex(e => new { e.DraftRecId, e.FulfillmentLineRecId }, "UQ_SettlementDraftLine_Draft_Fulfillment").IsUnique();
        entity.HasIndex(e => e.FulfillmentLineRecId, "IX_SettlementDraftLine_Fulfillment");
        // TSK-034: baza nie przyjmie pozycji z innego zamówienia niż szkic ani realizacji innej pozycji niż wskazana
        // (podmiana źródła, mieszanie zamówień), także przy zapisie z pominięciem serwisu.
        entity.HasOne(e => e.Draft).WithMany(d => d.Lines)
            .HasForeignKey(e => new { e.DraftRecId, e.SalesOrderRecId })
            .HasPrincipalKey(d => new { d.RecId, d.SalesOrderRecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SettlementDraftLine_Draft");
        entity.HasOne<SalesOrderLine>().WithMany()
            .HasForeignKey(e => new { e.SalesOrderLineRecId, e.SalesOrderRecId })
            .HasPrincipalKey(l => new { l.RecId, l.SalesOrderId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SettlementDraftLine_OrderLine");
        entity.HasOne<SalesFulfillmentLine>().WithMany()
            .HasForeignKey(e => new { e.FulfillmentLineRecId, e.SalesOrderLineRecId })
            .HasPrincipalKey(l => new { l.RecId, l.SalesOrderLineRecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SettlementDraftLine_FulfillmentLine");
    }
}
