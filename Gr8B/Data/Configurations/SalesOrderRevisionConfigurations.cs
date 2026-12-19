using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class SalesOrderStatusChangeConfiguration : IEntityTypeConfiguration<SalesOrderStatusChange>
{
    public void Configure(EntityTypeBuilder<SalesOrderStatusChange> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesOrderStatusChange", t =>
        {
            t.HasCheckConstraint("CK_SalesOrderStatusChange_Action", "\"Action\" IN ('Confirm','Reconfirm','Reopen','RevertRevision')");
            // Powód jest obowiązkowy dla zmian, które cofają potwierdzone warunki.
            t.HasCheckConstraint("CK_SalesOrderStatusChange_Reason",
                "\"Action\" IN ('Confirm','Reconfirm') OR COALESCE(length(btrim(\"Reason\")),0) > 0");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Action).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.ActorAccount).HasMaxLength(450);
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
        entity.HasIndex(e => new { e.SalesOrderRecId, e.ChangedDateTime }, "IX_SalesOrderStatusChange_Order_Changed");
        entity.HasOne<SalesOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SalesOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderStatusChange_Order");
    }
}

public sealed class SalesOrderRemainderCancellationConfiguration : IEntityTypeConfiguration<SalesOrderRemainderCancellation>
{
    public void Configure(EntityTypeBuilder<SalesOrderRemainderCancellation> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("SalesOrderRemainderCancellation", t =>
        {
            t.HasCheckConstraint("CK_SalesOrderRemainderCancellation_Qty", "\"Qty\" > 0");
            t.HasCheckConstraint("CK_SalesOrderRemainderCancellation_Reason", "COALESCE(length(btrim(\"Reason\")),0) > 0");
        });
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.AcceptedQtyAtTime).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.ActorAccount).HasMaxLength(450);
        entity.Property(e => e.CancelledDateTime).HasColumnType("timestamp with time zone");
        entity.HasIndex(e => e.SalesOrderLineRecId, "IX_SalesOrderRemainderCancellation_Line");
        entity.HasOne<SalesOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SalesOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderRemainderCancellation_Order");
        entity.HasOne<SalesOrderLine>().WithMany()
            .HasForeignKey(e => e.SalesOrderLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderRemainderCancellation_Line");
    }
}
