using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Data.Configurations;

public sealed class CompanyEntityConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("Company");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin

        entity.HasIndex(e => e.DataAreaId, "UQ_Company_DataAreaId").IsUnique();

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false);
        entity.Property(e => e.CompanyName).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedDateTime)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnType("timestamp with time zone");
    }
}

public sealed class DocumentCreateOperationEntityConfiguration : IEntityTypeConfiguration<DocumentCreateOperation>
{
    public void Configure(EntityTypeBuilder<DocumentCreateOperation> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("DocumentCreateOperation", t =>
            t.HasCheckConstraint("CK_DocumentCreateOperation_RequestHash", "char_length(\"RequestHash\") = 64"));

        // Jedna operacja = spółka, rodzaj dokumentu, konto i token; ponowienie trafia na ten sam wiersz (US-007).
        entity.HasIndex(e => new { e.DataAreaId, e.DocumentType, e.AccountId, e.OperationToken }, "UQ_DocumentCreateOperation_Operation").IsUnique();

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false);
        entity.Property(e => e.DocumentType).HasMaxLength(40).IsUnicode(false);
        entity.Property(e => e.AccountId).HasMaxLength(450);
        entity.Property(e => e.RequestHash).HasMaxLength(64).IsUnicode(false);
        entity.Property(e => e.CreatedDateTime)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnType("timestamp with time zone");

        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_DocumentCreateOperation_Company");
    }
}

public sealed class CompanyMembershipEntityConfiguration : IEntityTypeConfiguration<CompanyMembership>
{
    public void Configure(EntityTypeBuilder<CompanyMembership> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("CompanyMembership");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin

        entity.HasIndex(e => new { e.CompanyRecId, e.UserId }, "UQ_CompanyMembership_Company_User").IsUnique();
        entity.HasIndex(e => e.UserId, "IX_CompanyMembership_UserId");

        entity.Property(e => e.UserId).HasMaxLength(450);
        entity.Property(e => e.CreatedDateTime)
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .HasColumnType("timestamp with time zone");
        entity.Property(e => e.RevokedDateTime).HasColumnType("timestamp with time zone");

        entity.HasOne(e => e.Company).WithMany(c => c.Memberships)
            .HasForeignKey(e => e.CompanyRecId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CompanyMembership_Company");
    }
}