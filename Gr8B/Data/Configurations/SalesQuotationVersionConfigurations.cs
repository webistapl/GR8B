using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class SalesQuotationVersionConfiguration : IEntityTypeConfiguration<SalesQuotationVersion>
{
    public void Configure(EntityTypeBuilder<SalesQuotationVersion> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesQuotationVersion", t =>
        {
            t.HasCheckConstraint("CK_SalesQuotationVersion_Version", "\"VersionNo\" >= 1");
            t.HasCheckConstraint("CK_SalesQuotationVersion_Total", "\"TotalAmount\" >= 0");
            t.HasCheckConstraint("CK_SalesQuotationVersion_Validity", "\"ValidUntilDate\" >= \"QuotationDate\"");
            // Przekazanie jest odnotowane w całości (data, kanał, autor i czas) albo wcale.
            t.HasCheckConstraint("CK_SalesQuotationVersion_Handover",
                "(\"HandoverDate\" IS NULL AND \"HandoverChannel\" IS NULL AND \"HandoverRecordedDateTime\" IS NULL AND \"HandoverRecordedByEmployeeId\" IS NULL AND \"HandoverRecordedByAccount\" IS NULL)"
                + " OR (\"HandoverDate\" IS NOT NULL AND COALESCE(length(btrim(\"HandoverChannel\")),0) > 0 AND \"HandoverRecordedDateTime\" IS NOT NULL AND \"HandoverRecordedByEmployeeId\" IS NOT NULL AND \"HandoverRecordedByAccount\" IS NOT NULL)");
        });

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.ReleasedByAccount).HasMaxLength(450);
        entity.Property(e => e.ProfileVersion).HasMaxLength(50);
        entity.Property(e => e.QuotationNumber).HasMaxLength(20);
        entity.Property(e => e.CustAlias).HasMaxLength(50);
        entity.Property(e => e.CustName).HasMaxLength(250);
        entity.Property(e => e.CurrencyCode).HasMaxLength(10);
        entity.Property(e => e.PaymentTermsName).HasMaxLength(100);
        entity.Property(e => e.DeliveryTermsName).HasMaxLength(100);
        entity.Property(e => e.HandoverChannel).HasMaxLength(100);
        entity.Property(e => e.HandoverRecordedByAccount).HasMaxLength(450);
        entity.Property(e => e.TotalAmount).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.ReleasedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.HandoverRecordedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.QuotationDate).HasColumnType("date");
        entity.Property(e => e.ValidUntilDate).HasColumnType("date");
        entity.Property(e => e.HandoverDate).HasColumnType("date");

        // Numer wersji i klucz idempotencji są unikalne w obrębie oferty: równoległe wydanie nie zdubluje wersji.
        entity.HasIndex(e => new { e.QuotationRecId, e.VersionNo }, "UQ_SalesQuotationVersion_Quotation_Version").IsUnique();
        entity.HasIndex(e => new { e.QuotationRecId, e.RequestKey }, "UQ_SalesQuotationVersion_Quotation_RequestKey").IsUnique();
        // Konwersja (TSK-023) wskazuje wersję tej samej spółki przez (DataAreaId, RecId).
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_SalesQuotationVersion_DataAreaId_RecId");

        // Oferta, klient i projekt wersji należą do tej samej spółki: złożone klucze obce przez (DataAreaId, RecId).
        entity.HasOne<SalesQuotationTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.QuotationRecId })
            .HasPrincipalKey(q => new { q.DataAreaId, q.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationVersion_Quotation");
        entity.HasOne<CustTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.CustId })
            .HasPrincipalKey(c => new { c.DataAreaId, c.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationVersion_Customer");
        entity.HasOne<ProjTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ProjectRecId })
            .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationVersion_Project");
        entity.HasOne<CurrencyTable>().WithMany()
            .HasForeignKey(e => e.CurrencyRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationVersion_Currency");
    }
}

public sealed class SalesQuotationVersionLineConfiguration : IEntityTypeConfiguration<SalesQuotationVersionLine>
{
    public void Configure(EntityTypeBuilder<SalesQuotationVersionLine> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesQuotationVersionLine", t =>
        {
            t.HasCheckConstraint("CK_SalesQuotationVersionLine_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_SalesQuotationVersionLine_Amounts", "\"SalesPrice\" >= 0 AND \"LineAmount\" >= 0");
            t.HasCheckConstraint("CK_SalesQuotationVersionLine_Discount", "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 100");
            t.HasCheckConstraint("CK_SalesQuotationVersionLine_DiscountAmount", "\"DiscountAmount\" >= 0");
        });

        entity.Property(e => e.ItemCode).HasMaxLength(50);
        entity.Property(e => e.ItemName).HasMaxLength(255);
        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.UnitCode).HasMaxLength(50);
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.SalesPrice).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.DiscountPercent).HasColumnType("numeric(5, 2)");
        entity.Property(e => e.DiscountAmount).HasColumnType("numeric(18, 6)").HasDefaultValue(0m);
        entity.Property(e => e.LineAmount).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.RequestedDate).HasColumnType("date");

        entity.HasIndex(e => new { e.VersionRecId, e.LineNum }, "UQ_SalesQuotationVersionLine_Version_LineNum").IsUnique();

        entity.HasOne(e => e.Version).WithMany(v => v.Lines)
            .HasForeignKey(e => e.VersionRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationVersionLine_Version");
        entity.HasOne<InventTable>().WithMany()
            .HasForeignKey(e => e.ItemId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationVersionLine_Item");
        entity.HasOne<UnitTable>().WithMany()
            .HasForeignKey(e => e.UnitId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationVersionLine_Unit");
    }
}

public sealed class SalesQuotationStatusChangeConfiguration : IEntityTypeConfiguration<SalesQuotationStatusChange>
{
    public void Configure(EntityTypeBuilder<SalesQuotationStatusChange> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesQuotationStatusChange", t =>
        {
            t.HasCheckConstraint("CK_SalesQuotationStatusChange_Action", "\"Action\" IN ('Release','NewRevision','Handover','Convert','MarkLost')");
            t.HasCheckConstraint("CK_SalesQuotationStatusChange_Version", "\"VersionNo\" >= 1");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Action).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.ActorAccount).HasMaxLength(450);
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
        entity.HasIndex(e => new { e.QuotationRecId, e.ChangedDateTime }, "IX_SalesQuotationStatusChange_Quotation_Changed");
        entity.HasOne<SalesQuotationTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.QuotationRecId })
            .HasPrincipalKey(q => new { q.DataAreaId, q.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationStatusChange_Quotation");
    }
}
