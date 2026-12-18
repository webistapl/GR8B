using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class SalesOrderConfirmationConfiguration : IEntityTypeConfiguration<SalesOrderConfirmation>
{
    public void Configure(EntityTypeBuilder<SalesOrderConfirmation> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesOrderConfirmation", t =>
        {
            t.HasCheckConstraint("CK_SalesOrderConfirmation_Version", "\"VersionNo\" >= 1");
            t.HasCheckConstraint("CK_SalesOrderConfirmation_Total", "\"TotalAmount\" >= 0");
        });

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.SalesOrderNumber).HasMaxLength(50);
        entity.Property(e => e.ConfirmedByAccount).HasMaxLength(450);
        entity.Property(e => e.Notes).HasMaxLength(500);
        entity.Property(e => e.TotalAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.ConfirmedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ConfirmationDate).HasColumnType("date");

        // Wersja potwierdzenia i klucz idempotencji są unikalne w obrębie zamówienia (równoległe powtórzenie nie zdubluje wpisu).
        entity.HasIndex(e => new { e.SalesOrderRecId, e.VersionNo }, "UQ_SalesOrderConfirmation_Order_Version").IsUnique();
        entity.HasIndex(e => new { e.SalesOrderRecId, e.RequestKey }, "UQ_SalesOrderConfirmation_Order_RequestKey").IsUnique();

        // Zamówienie, projekt i spółka muszą być spójne: złożone klucze obce przez (DataAreaId, RecId).
        entity.HasOne<SalesOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SalesOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderConfirmation_Order");
        entity.HasOne<ProjTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ProjectRecId })
            .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderConfirmation_Project");
    }
}

public sealed class SalesOrderConfirmationLineConfiguration : IEntityTypeConfiguration<SalesOrderConfirmationLine>
{
    public void Configure(EntityTypeBuilder<SalesOrderConfirmationLine> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesOrderConfirmationLine", t =>
        {
            t.HasCheckConstraint("CK_SalesOrderConfirmationLine_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_SalesOrderConfirmationLine_Amounts", "\"SalesPrice\" >= 0 AND \"TotalLineAmount\" >= 0");
        });

        entity.Property(e => e.ItemCode).HasMaxLength(50);
        entity.Property(e => e.ItemName).HasMaxLength(250);
        entity.Property(e => e.UnitCode).HasMaxLength(20);
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.SalesPrice).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.DiscountPercentage).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.DiscountAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.TotalLineAmount).HasColumnType("numeric(19, 4)");

        entity.HasIndex(e => new { e.ConfirmationRecId, e.SalesOrderLineRecId }, "UQ_SalesOrderConfirmationLine_Confirmation_Line").IsUnique();

        entity.HasOne(e => e.Confirmation).WithMany(c => c.Lines)
            .HasForeignKey(e => e.ConfirmationRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderConfirmationLine_Confirmation");
        entity.HasOne<SalesOrderLine>().WithMany()
            .HasForeignKey(e => e.SalesOrderLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderConfirmationLine_OrderLine");
    }
}
