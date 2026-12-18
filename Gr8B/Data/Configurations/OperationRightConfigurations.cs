using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class OperationRightAssignmentConfiguration : IEntityTypeConfiguration<OperationRightAssignment>
{
    public void Configure(EntityTypeBuilder<OperationRightAssignment> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("OperationRightAssignment", t =>
        {
            t.HasCheckConstraint("CK_OperationRightAssignment_Code", "COALESCE(length(btrim(\"RightCode\")),0) > 0");
            t.HasCheckConstraint("CK_OperationRightAssignment_Revoke",
                "(\"RevokedDateTime\" IS NULL AND \"RevokedBy\" IS NULL) OR (\"RevokedDateTime\" IS NOT NULL AND \"RevokedBy\" IS NOT NULL)");
        });
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin

        entity.HasIndex(e => new { e.CompanyRecId, e.UserId, e.RightCode }, "UQ_OperationRightAssignment_Company_User_Right").IsUnique();
        entity.HasIndex(e => e.UserId, "IX_OperationRightAssignment_UserId");

        entity.Property(e => e.UserId).HasMaxLength(450);
        entity.Property(e => e.RightCode).HasMaxLength(60).IsUnicode(false);
        entity.Property(e => e.GrantedBy).HasMaxLength(450);
        entity.Property(e => e.RevokedBy).HasMaxLength(450);
        entity.Property(e => e.GrantedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.RevokedDateTime).HasColumnType("timestamp with time zone");

        entity.HasOne(e => e.Company).WithMany()
            .HasForeignKey(e => e.CompanyRecId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_OperationRightAssignment_Company");
    }
}

public sealed class RoleOperationRightConfiguration : IEntityTypeConfiguration<RoleOperationRight>
{
    public void Configure(EntityTypeBuilder<RoleOperationRight> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("RoleOperationRight");
        entity.HasIndex(e => new { e.RoleName, e.RightCode }, "UQ_RoleOperationRight_Role_Right").IsUnique();
        entity.Property(e => e.RoleName).HasMaxLength(256);
        entity.Property(e => e.RightCode).HasMaxLength(60).IsUnicode(false);
    }
}

public sealed class OperationRightChangeLogConfiguration : IEntityTypeConfiguration<OperationRightChangeLog>
{
    public void Configure(EntityTypeBuilder<OperationRightChangeLog> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("OperationRightChangeLog", t =>
        {
            t.HasCheckConstraint("CK_OperationRightChangeLog_Kind", "\"Kind\" IN ('Assignment','Matrix')");
            t.HasCheckConstraint("CK_OperationRightChangeLog_Action", "\"Action\" IN ('Grant','Revoke')");
        });
        entity.HasIndex(e => new { e.CompanyRecId, e.ChangedDateTime }, "IX_OperationRightChangeLog_Company_Changed");

        entity.Property(e => e.Kind).HasMaxLength(12).IsUnicode(false);
        entity.Property(e => e.Action).HasMaxLength(8).IsUnicode(false);
        entity.Property(e => e.RightCode).HasMaxLength(60).IsUnicode(false);
        entity.Property(e => e.UserId).HasMaxLength(450);
        entity.Property(e => e.RoleName).HasMaxLength(256);
        entity.Property(e => e.ActorUserId).HasMaxLength(450);
        entity.Property(e => e.Source).HasMaxLength(300);
        entity.Property(e => e.ChangedDateTime).HasColumnType("timestamp with time zone");
    }
}
