using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Route = Gr8B.Models.Route;

namespace Gr8B.Data.Configurations;

internal sealed class AttachmentCategoryConfiguration : IEntityTypeConfiguration<AttachmentCategory>
{
    public void Configure(EntityTypeBuilder<AttachmentCategory> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("AttachmentCategory");

        entity.HasIndex(e => e.CategoryCode, "UQ_AttachmentCategory_Code").IsUnique();

        entity.Property(e => e.CategoryCode)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.CategoryName).HasMaxLength(100);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(500);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
    }
}

internal sealed class AttachmentFileTypeConfiguration : IEntityTypeConfiguration<AttachmentFileType>
{
    public void Configure(EntityTypeBuilder<AttachmentFileType> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("AttachmentFileType");

        entity.HasIndex(e => e.TypeCode, "UQ_AttachmentFileType_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.FileExtension)
        .HasMaxLength(10)
        .IsUnicode(false);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.MaxAllowedSizeKb).HasColumnName("MaxAllowedSizeKB");
        entity.Property(e => e.MimeType)
        .HasMaxLength(100)
        .IsUnicode(false);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TypeCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.TypeName).HasMaxLength(50);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.HasIndex(e => e.ChangeDate, "IX_AuditLogs_ChangeDate").IsDescending();

        entity.HasIndex(e => e.ChangedBy, "IX_AuditLogs_ChangedBy");

        entity.HasIndex(e => new { e.EntityType, e.EntityId }, "IX_AuditLogs_Entity");

        entity.Property(e => e.ChangeDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.ChangeDescription).HasMaxLength(500);
        entity.Property(e => e.ChangeType).HasMaxLength(20);
        entity.Property(e => e.ChangedByName).HasMaxLength(100);
        entity.Property(e => e.ChangedByAccountId).HasMaxLength(450);
        entity.HasIndex(e => e.ChangedByAccountId, "IX_AuditLogs_ChangedByAccountId");
        entity.Property(e => e.EntityType).HasMaxLength(50);
        entity.Property(e => e.IpAddress).HasMaxLength(50);
        entity.Property(e => e.UserAgent).HasMaxLength(255);
    }
}

internal sealed class BillOfMaterialConfiguration : IEntityTypeConfiguration<BillOfMaterial>
{
    public void Configure(EntityTypeBuilder<BillOfMaterial> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__BillOfMa__360414DFEDF8F0C8");

        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Version).HasMaxLength(20);
    }
}

internal sealed class BomlineConfiguration : IEntityTypeConfiguration<Bomline>
{
    public void Configure(EntityTypeBuilder<Bomline> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__BOMLine__360414DF69887798");

        entity.ToTable("BOMLine");

        entity.Property(e => e.Bomid).HasColumnName("BOMId");
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 3)");
    }
}

internal sealed class CompanyConfigurationConfiguration : IEntityTypeConfiguration<CompanyConfiguration>
{
    public void Configure(EntityTypeBuilder<CompanyConfiguration> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("CompanyConfiguration");

        entity.Property(e => e.AdminEmail).HasMaxLength(250);
        entity.Property(e => e.ReportFontName).HasMaxLength(50);
        entity.Property(e => e.ReportListFontName).HasMaxLength(250);
        entity.Property(e => e.SelectedRecordColor).HasMaxLength(50);
        entity.Property(e => e.TempDir)
        .HasMaxLength(250)
        .HasColumnName("tempDir");
    }
}

internal sealed class CompanyInfoConfiguration : IEntityTypeConfiguration<CompanyInfo>
{
    public void Configure(EntityTypeBuilder<CompanyInfo> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("CompanyInfo");

        entity.Property(e => e.CompanyAddressCity).HasMaxLength(50);
        entity.Property(e => e.CompanyAddressStreet).HasMaxLength(50);
        entity.Property(e => e.CompanyAddressZip)
        .HasMaxLength(10)
        .HasColumnName("CompanyAddressZIP");
        entity.Property(e => e.CompanyBankAccount).HasMaxLength(50);
        entity.Property(e => e.CompanyEmail).HasMaxLength(50);
        entity.Property(e => e.CompanyName).HasMaxLength(50);
        entity.Property(e => e.CompanyPhone).HasMaxLength(50);
        entity.Property(e => e.CompanyWebPage).HasMaxLength(50);
        entity.Property(e => e.Nip)
        .HasMaxLength(50)
        .HasColumnName("NIP");
        entity.Property(e => e.Regon)
        .HasMaxLength(50)
        .HasColumnName("REGON");
    }
}

internal sealed class ContractTypeDictionaryConfiguration : IEntityTypeConfiguration<ContractTypeDictionary>
{
    public void Configure(EntityTypeBuilder<ContractTypeDictionary> entity)
    {
        entity.HasKey(e => e.ContractTypeId).HasName("PK__Contract__68A61565CD7FCE4A");

        entity.ToTable("ContractTypeDictionary");

        entity.Property(e => e.ContractTypeId).ValueGeneratedNever();
        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.Name).HasMaxLength(50);
    }
}

internal sealed class CountryTableConfiguration : IEntityTypeConfiguration<CountryTable>
{
    public void Configure(EntityTypeBuilder<CountryTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("CountryTable");

        entity.Property(e => e.CountryAlias).HasMaxLength(50);
        entity.Property(e => e.CountryName).HasMaxLength(50);
    }
}

internal sealed class CrmActivityTableConfiguration : IEntityTypeConfiguration<CrmActivityTable>
{
    public void Configure(EntityTypeBuilder<CrmActivityTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmActiv__360414DFDE62AD2B");

        entity.ToTable("CrmActivityTable", tb =>
        {
            tb.HasCheckConstraint("CK_CrmActivity_Status", "\"Status\" IN ('Planned', 'InProgress', 'Done', 'Cancelled')");
            // Stany końcowe zapisują datę i autora; anulowanie wymaga niepustego powodu, stany otwarte nie mają danych zamknięcia.
            tb.HasCheckConstraint("CK_CrmActivity_Closure",
                "(\"Status\" IN ('Planned', 'InProgress') AND \"ClosedDate\" IS NULL AND \"ClosedBy\" IS NULL AND \"CloseReason\" IS NULL) " +
                "OR (\"Status\" = 'Done' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL) " +
                "OR (\"Status\" = 'Cancelled' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL AND COALESCE(length(btrim(\"CloseReason\")), 0) > 0)");
        });

        entity.HasIndex(e => new { e.DataAreaId, e.Status, e.OwnerId, e.ActivityDate }, "IX_CrmActivity_Company_Status_Owner_Date");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.CreatedByAccountId).HasMaxLength(450);
        entity.Property(e => e.ModifiedByAccountId).HasMaxLength(450);
        entity.Property(e => e.Subject).HasMaxLength(200);
        entity.Property(e => e.Status).HasMaxLength(16).IsUnicode(false).HasDefaultValue(ActivityStatus.Planned);
        entity.Property(e => e.CloseReason).HasMaxLength(500);
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmActivity_Company");

        entity.HasOne(d => d.ActivityType).WithMany(p => p.CrmActivityTables)
        .HasForeignKey(d => d.ActivityTypeId)
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK__CrmActivi__Activ__0CC5D56F");

        // Klient, kontakt klienta i szansa należą do tej samej spółki co aktywność; kontakt obcego klienta odrzuca baza.
        entity.HasOne(d => d.Cust).WithMany(p => p.CrmActivityTables)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmActivity_CustTable");

        entity.HasOne(d => d.ContactPersonRec).WithMany(p => p.CrmActivityTables)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId, d.ContactPersonRecId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.CustAccount, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmActivity_ContactPerson");

        entity.HasOne(d => d.Opportunity).WithMany(p => p.Activities)
        .HasForeignKey(d => new { d.DataAreaId, d.OpportunityId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmActivity_Opportunity");

        entity.HasOne(d => d.Owner).WithMany(p => p.CrmActivityTables)
        .HasForeignKey(d => d.OwnerId)
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK__CrmActivi__Owner__0DB9F9A8");
    }
}

internal sealed class CrmActivityTypeTableConfiguration : IEntityTypeConfiguration<CrmActivityTypeTable>
{
    public void Configure(EntityTypeBuilder<CrmActivityTypeTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmActiv__360414DF83503487");

        entity.ToTable("CrmActivityTypeTable");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(100);
        entity.HasKey(e => e.RecId);
    }
}

internal sealed class CrmContactPersonConfiguration : IEntityTypeConfiguration<CrmContactPerson>
{
    public void Configure(EntityTypeBuilder<CrmContactPerson> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmConta__360414DF60657B69");

        entity.ToTable("CrmContactPerson");

        entity.HasIndex(e => e.CustAccount, "IX_CrmContactPerson_CustAccount");
        // Cel złożonego FK szansy: kontakt jest identyfikowany razem z klientem i spółką.
        entity.HasAlternateKey(e => new { e.DataAreaId, e.CustAccount, e.RecId }).HasName("AK_CrmContactPerson_Company_Cust_RecId");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.Email).HasMaxLength(150);
        entity.Property(e => e.FirstName).HasMaxLength(100);
        entity.Property(e => e.FullName)
        .HasMaxLength(201)
        .HasComputedColumnSql("\"FirstName\" || ' ' || \"LastName\"", stored: true);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.LastName).HasMaxLength(100);
        entity.Property(e => e.Phone).HasMaxLength(50);

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmContactPerson_Company");

        // Kontakt i klient są w tej samej spółce: baza odrzuca kontakt wskazujący klienta innej spółki.
        entity.HasOne(d => d.CustAccountNavigation).WithMany(p => p.CrmContactPeople)
        .HasForeignKey(d => new { d.DataAreaId, d.CustAccount })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict) // klient z kontaktami nie znika po cichu
        .HasConstraintName("FK_CrmContactPerson_CustTable");

        entity.HasOne(d => d.DepartmentNavigation).WithMany(p => p.CrmContactPeople)
        .HasForeignKey(d => d.Department)
        .OnDelete(DeleteBehavior.SetNull)
        .HasConstraintName("FK_CrmContactPerson_Department");

        entity.HasOne(d => d.PositionNavigation).WithMany(p => p.CrmContactPeople)
        .HasForeignKey(d => d.Position)
        .OnDelete(DeleteBehavior.SetNull)
        .HasConstraintName("FK_CrmContactPerson_Position");
        entity.HasKey(e => e.RecId);
    }
}

internal sealed class CrmDepartmentTableConfiguration : IEntityTypeConfiguration<CrmDepartmentTable>
{
    public void Configure(EntityTypeBuilder<CrmDepartmentTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmDepar__360414DF9F917AF8");

        entity.ToTable("CrmDepartmentTable");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.DepartmentName).HasMaxLength(150);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
    }
}

internal sealed class CrmLeadStatusTableConfiguration : IEntityTypeConfiguration<CrmLeadStatusTable>
{
    public void Configure(EntityTypeBuilder<CrmLeadStatusTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmLeadS__360414DF83715132");

        entity.ToTable("CrmLeadStatusTable");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(50);
    }
}

internal sealed class CrmLeadTableConfiguration : IEntityTypeConfiguration<CrmLeadTable>
{
    public void Configure(EntityTypeBuilder<CrmLeadTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmLeadT__360414DF2566486B");

        entity.ToTable("CrmLeadTable");

        entity.Property(e => e.ContactPerson).HasMaxLength(100);
        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.Email).HasMaxLength(100);
        entity.Property(e => e.LeadName).HasMaxLength(150);
        entity.Property(e => e.Phone).HasMaxLength(30);

        entity.HasOne(d => d.ConvertedToCust).WithMany(p => p.CrmLeadTables)
        .HasForeignKey(d => d.ConvertedToCustId)
        .HasConstraintName("FK__CrmLeadTa__Conve__174363E2");

        entity.HasOne(d => d.Status).WithMany(p => p.CrmLeadTables)
        .HasForeignKey(d => d.StatusId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK__CrmLeadTa__Statu__164F3FA9");
    }
}

internal sealed class CrmOpportunityStageTableConfiguration : IEntityTypeConfiguration<CrmOpportunityStageTable>
{
    public void Configure(EntityTypeBuilder<CrmOpportunityStageTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmOppor__360414DF557E756D");

        entity.ToTable("CrmOpportunityStageTable");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(50);

        // Słownik spółki: etapy, ich kolejność i aktywność dobiera każda spółka osobno; szansa i historia wskazują
        // wyłącznie etap własnej spółki (złożone FK po DataAreaId).
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmOpportunityStage_Company");
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_CrmOpportunityStage_DataAreaId_RecId");
        entity.HasIndex(e => new { e.DataAreaId, e.Name }, "UQ_CrmOpportunityStage_Company_Name").IsUnique();
    }
}

internal sealed class CrmOpportunityTableConfiguration : IEntityTypeConfiguration<CrmOpportunityTable>
{
    public void Configure(EntityTypeBuilder<CrmOpportunityTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmOppor__360414DF9A0B288E");

        entity.ToTable("CrmOpportunityTable", tb =>
        {
            tb.HasCheckConstraint("CK_CrmOpportunity_Outcome", "\"Outcome\" IN ('Open', 'Won', 'Lost', 'Cancelled')");
            // Wynik końcowy zapisuje datę i autora; przegrana i anulowanie wymagają niepustego powodu.
            tb.HasCheckConstraint("CK_CrmOpportunity_Closure",
                "(\"Outcome\" = 'Open' AND \"ClosedDate\" IS NULL AND \"ClosedBy\" IS NULL AND \"CloseReason\" IS NULL) " +
                "OR (\"Outcome\" = 'Won' AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL AND \"WonSalesOrderRecId\" IS NOT NULL) " +
                "OR (\"Outcome\" IN ('Lost', 'Cancelled') AND \"ClosedDate\" IS NOT NULL AND \"ClosedBy\" IS NOT NULL " +
                "AND COALESCE(length(btrim(\"CloseReason\")), 0) > 0)");
            // Zamówienie wygranej istnieje tylko przy wyniku Won (TSK-017).
            tb.HasCheckConstraint("CK_CrmOpportunity_WonOrder", "\"WonSalesOrderRecId\" IS NULL OR \"Outcome\" = 'Won'");
            tb.HasCheckConstraint("CK_CrmOpportunity_Probability", "\"Probability\" IS NULL OR (\"Probability\" BETWEEN 0 AND 100)");
            tb.HasCheckConstraint("CK_CrmOpportunity_AmountCurrency", "\"EstRevenue\" IS NULL OR (\"EstRevenue\" >= 0 AND \"CurrencyId\" IS NOT NULL)");
        });

        entity.HasIndex(e => new { e.DataAreaId, e.Outcome, e.ResponsibleId }, "IX_CrmOpportunity_Company_Outcome_Responsible");
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_CrmOpportunity_DataAreaId_RecId");
        // Cel klucza FK_SalesQuotationTable_OpportunityCustomer (oferta wskazuje szansę razem z klientem; review P1 TSK-017).
        // Indeks, a nie klucz alternatywny EF: klient szansy bez ofert pozostaje zmienny.
        entity.HasIndex(e => new { e.DataAreaId, e.RecId, e.CustId }, "UQ_CrmOpportunity_Company_RecId_Cust").IsUnique();
        entity.HasOne<SalesOrder>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.WonSalesOrderRecId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmOpportunity_WonSalesOrder");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.EstRevenue).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
        entity.Property(e => e.Source).HasMaxLength(100);
        entity.Property(e => e.Outcome).HasMaxLength(16).IsUnicode(false).HasDefaultValue(OpportunityOutcome.Open);
        entity.Property(e => e.CloseReason).HasMaxLength(500);

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmOpportunity_Company");

        // Klient szansy jest z tej samej spółki, co szansa.
        entity.HasOne(d => d.Cust).WithMany(p => p.CrmOpportunityTables)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmOpportunity_CustTable");

        // Kontakt musi należeć do TEGO klienta i tej samej spółki; kontakt obcej firmy odrzuca baza.
        entity.HasOne(d => d.ContactPersonRec).WithMany(p => p.CrmOpportunityTables)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId, d.ContactPersonRecId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.CustAccount, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmOpportunity_ContactPerson");

        entity.HasOne(d => d.Lead).WithMany(p => p.CrmOpportunityTables)
        .HasForeignKey(d => d.LeadId)
        .HasConstraintName("FK__CrmOpport__LeadI__25918339");

        entity.HasOne(d => d.Responsible).WithMany(p => p.CrmOpportunityTables)
        .HasForeignKey(d => d.ResponsibleId)
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK__CrmOpport__Respo__286DEFE4");

        // Etap pochodzi ze słownika tej samej spółki, co szansa.
        entity.HasOne(d => d.Stage).WithMany(p => p.CrmOpportunityTables)
        .HasForeignKey(d => new { d.DataAreaId, d.StageId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmOpportunity_Stage");

        entity.HasOne(d => d.Currency).WithMany()
        .HasForeignKey(d => d.CurrencyId)
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmOpportunity_Currency");
    }
}

internal sealed class CrmOpportunityStageHistoryConfiguration : IEntityTypeConfiguration<CrmOpportunityStageHistory>
{
    public void Configure(EntityTypeBuilder<CrmOpportunityStageHistory> entity)
    {
        entity.HasKey(e => e.RecId);
        entity.ToTable("CrmOpportunityStageHistory");
        entity.HasIndex(e => new { e.DataAreaId, e.OpportunityId }, "IX_CrmOpportunityStageHistory_Opportunity");

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.ChangedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmOpportunityStageHistory_Company");

        // Historia należy do szansy tej samej spółki i nie znika razem z nią po cichu.
        entity.HasOne(d => d.Opportunity).WithMany(p => p.StageHistory)
        .HasForeignKey(d => new { d.DataAreaId, d.OpportunityId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_CrmOpportunityStageHistory_Opportunity");

        entity.HasOne(d => d.FromStage).WithMany().HasForeignKey(d => new { d.DataAreaId, d.FromStageId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmOpportunityStageHistory_FromStage");
        entity.HasOne(d => d.ToStage).WithMany().HasForeignKey(d => new { d.DataAreaId, d.ToStageId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CrmOpportunityStageHistory_ToStage");
    }
}

internal sealed class CrmPositionTableConfiguration : IEntityTypeConfiguration<CrmPositionTable>
{
    public void Configure(EntityTypeBuilder<CrmPositionTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__CrmPosit__360414DF7224CFDA");

        entity.ToTable("CrmPositionTable");

        entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.PositionName).HasMaxLength(150);
    }
}

internal sealed class CurrencyTableConfiguration : IEntityTypeConfiguration<CurrencyTable>
{
    public void Configure(EntityTypeBuilder<CurrencyTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("CurrencyTable", tb => tb.HasTrigger("trg_UpdateModifiedDateTime"));

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.CurrencyCode).HasMaxLength(10);
        entity.Property(e => e.CurrencyName).HasMaxLength(100);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
    }
}

internal sealed class CustTableConfiguration : IEntityTypeConfiguration<CustTable>
{
    public void Configure(EntityTypeBuilder<CustTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("CustTable");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_CustTable_DataAreaId_RecId");
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_CustTable_Company");

        entity.Property(e => e.City).HasMaxLength(50);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.CustAlias).HasMaxLength(20);
        entity.Property(e => e.CustName).HasMaxLength(100);
        entity.Property(e => e.Email).HasMaxLength(255);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Nip)
        .HasMaxLength(20)
        .HasColumnName("NIP");
        entity.Property(e => e.PhoneNumber).HasMaxLength(50);
        entity.Property(e => e.Street).HasMaxLength(50);
        entity.Property(e => e.Zip)
        .HasMaxLength(10)
        .HasColumnName("ZIP");

        entity.HasOne(d => d.CustomerType).WithMany(p => p.CustTables)
        .HasForeignKey(d => d.CustomerTypeId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_CustTable_CustomerType");
    }
}

internal sealed class CustomerTypeTableConfiguration : IEntityTypeConfiguration<CustomerTypeTable>
{
    public void Configure(EntityTypeBuilder<CustomerTypeTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__Customer__360414DFE7776BF8");

        entity.ToTable("CustomerTypeTable");

        entity.HasIndex(e => e.TypeCode, "UQ__Customer__3E1CDC7C10EA81A3").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TypeCode).HasMaxLength(50);
        entity.Property(e => e.TypeName).HasMaxLength(100);
    }
}

internal sealed class DeliveryTermConfiguration : IEntityTypeConfiguration<DeliveryTerm>
{
    public void Configure(EntityTypeBuilder<DeliveryTerm> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__Delivery__360414DF46601054");

        entity.HasIndex(e => e.DeliveryTermCode, "UQ__Delivery__874D4E021ECC1034").IsUnique();

        entity.Property(e => e.DefaultShippingMethod)
        .HasMaxLength(50)
        .IsUnicode(false);
        entity.Property(e => e.DeliveryTermCode)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.Description).HasMaxLength(500);
        entity.Property(e => e.IncotermsVersion)
        .HasMaxLength(50)
        .IsUnicode(false);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(100);
        entity.Property(e => e.SortOrder).HasDefaultValue(0);
    }
}

internal sealed class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("DocumentType");

        entity.HasIndex(e => e.TypeCode, "UQ_DocumentType_Code").IsUnique();

        entity.Property(e => e.Category)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.ColorCode)
        .HasMaxLength(10)
        .IsUnicode(false);
        entity.Property(e => e.FinancialImpact)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.IconName)
        .HasMaxLength(50)
        .IsUnicode(false);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Module)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.TypeCode)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.TypeName).HasMaxLength(100);
        entity.Property(e => e.WorkflowType)
        .HasMaxLength(30)
        .IsUnicode(false);
    }
}

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable(tb => tb.HasTrigger("trg_AutoGenerateEmployeeCode"));

        entity.HasIndex(e => e.DepartmentId, "IX_Employees_DepartmentId");

        entity.HasIndex(e => e.IsActive, "IX_Employees_IsActive");

        entity.HasIndex(e => e.ManagerId, "IX_Employees_ManagerId");

        entity.HasIndex(e => e.PositionId, "IX_Employees_PositionId");

        entity.HasIndex(e => e.EmployeeCode, "UQ_Employees_EmployeeCode").IsUnique();

        entity.Property(e => e.CreatedBy).HasMaxLength(50);
        entity.Property(e => e.CreatedDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Email).HasMaxLength(100);
        entity.Property(e => e.EmployeeCode).HasMaxLength(20);
        entity.Property(e => e.FirstName).HasMaxLength(50);
        entity.Property(e => e.FullName)
        .HasMaxLength(102)
        .HasComputedColumnSql("btrim(\"LastName\") || ', ' || btrim(\"FirstName\")", stored: true);
        entity.Property(e => e.Gender)
        .HasMaxLength(1)
        .IsUnicode(false)
        .IsFixedLength();
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.LastName).HasMaxLength(50);
        entity.Property(e => e.Mobile).HasMaxLength(20);
        entity.Property(e => e.ModifiedBy).HasMaxLength(50);
        entity.Property(e => e.ModifiedDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Phone).HasMaxLength(20);

        entity.HasOne(d => d.Location).WithMany(p => p.Employees)
        .HasForeignKey(d => d.LocationId)
        .HasConstraintName("FK_Employees_Locations");
        entity.HasKey(e => e.RecId);
        entity.Ignore(e => e.InvoiceAttachmentSignatureUsers);
        entity.Ignore(e => e.InvoiceAttachmentUploadedByNavigations);
        entity.Ignore(e => e.NumberSequenceCreatedByNavigations);
        entity.Ignore(e => e.NumberSequenceModifiedByNavigations);
        entity.Ignore(e => e.PaymentTermsTableCreatedByNavigations);
        entity.Ignore(e => e.PaymentTermsTableModifiedByNavigations);
        entity.Ignore(e => e.SalesOrderCreatedUserNavigations);
        entity.Ignore(e => e.SalesOrderModifiedByNavigations);
        entity.Ignore(e => e.CreatedBy);
        entity.Ignore(e => e.ModifiedBy);
    }
}

internal sealed class EmployeeContractConfiguration : IEntityTypeConfiguration<EmployeeContract>
{
    public void Configure(EntityTypeBuilder<EmployeeContract> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.Property(e => e.ContractNumber).HasMaxLength(50);
        entity.Property(e => e.Currency).HasMaxLength(3);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Salary).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.WorkingHours).HasColumnType("numeric(5, 2)");

        entity.HasOne(d => d.Employee).WithMany(p => p.EmployeeContracts)
        .HasForeignKey(d => d.EmployeeId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_EmployeeContracts_Employees");
    }
}

internal sealed class EmployeeSkillConfiguration : IEntityTypeConfiguration<EmployeeSkill>
{
    public void Configure(EntityTypeBuilder<EmployeeSkill> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.HasOne(d => d.Employee).WithMany(p => p.EmployeeSkills)
        .HasForeignKey(d => d.EmployeeId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_EmployeeSkills_Employees");

        entity.HasOne(d => d.Skill).WithMany(p => p.EmployeeSkills)
        .HasForeignKey(d => d.SkillId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_EmployeeSkills_Skills");
    }
}

internal sealed class InventBatchTableConfiguration : IEntityTypeConfiguration<InventBatchTable>
{
    public void Configure(EntityTypeBuilder<InventBatchTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InventBatchTable");

        entity.Property(e => e.BatchId).HasMaxLength(50);
        entity.Property(e => e.BatchName).HasMaxLength(50);
        entity.Property(e => e.Description).HasMaxLength(50);
    }
}

internal sealed class InventDimTableConfiguration : IEntityTypeConfiguration<InventDimTable>
{
    public void Configure(EntityTypeBuilder<InventDimTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK_InventoryDim");

        entity.ToTable("InventDimTable");

        entity.Property(e => e.WmslocationId).HasColumnName("WMSLocationId");
    }
}

internal sealed class InventGroupTableConfiguration : IEntityTypeConfiguration<InventGroupTable>
{
    public void Configure(EntityTypeBuilder<InventGroupTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InventGroupTable");

        entity.Property(e => e.CreatedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.InventGroupAlias).HasMaxLength(50);
        entity.Property(e => e.InventGroupName).HasMaxLength(50);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
    }
}

internal sealed class InventLocationTableConfiguration : IEntityTypeConfiguration<InventLocationTable>
{
    public void Configure(EntityTypeBuilder<InventLocationTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InventLocationTable");

        entity.Property(e => e.Description).HasMaxLength(50);
        entity.Property(e => e.LocationId).HasMaxLength(50);
        entity.Property(e => e.LocationName).HasMaxLength(50);
    }
}

internal sealed class InventPalletTableConfiguration : IEntityTypeConfiguration<InventPalletTable>
{
    public void Configure(EntityTypeBuilder<InventPalletTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InventPalletTable");

        entity.Property(e => e.Description).HasMaxLength(50);
        entity.Property(e => e.PalletId).HasMaxLength(50);
        entity.Property(e => e.PalletName).HasMaxLength(50);
    }
}

internal sealed class InventSerialTableConfiguration : IEntityTypeConfiguration<InventSerialTable>
{
    public void Configure(EntityTypeBuilder<InventSerialTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InventSerialTable");

        entity.Property(e => e.Description).HasMaxLength(50);
        entity.Property(e => e.SerialId).HasMaxLength(50);
        entity.Property(e => e.SerialName).HasMaxLength(50);
    }
}

internal sealed class InventSiteTableConfiguration : IEntityTypeConfiguration<InventSiteTable>
{
    public void Configure(EntityTypeBuilder<InventSiteTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InventSiteTable");

        entity.Property(e => e.Description).HasMaxLength(50);
        entity.Property(e => e.SiteId).HasMaxLength(50);
        entity.Property(e => e.SiteName).HasMaxLength(50);
    }
}

internal sealed class InventTableConfiguration : IEntityTypeConfiguration<InventTable>
{
    public void Configure(EntityTypeBuilder<InventTable> entity)
    {
        entity.HasKey(e => e.RecId)
        .HasName("PK_ProductTable")
        ;

        entity.ToTable("InventTable", tb =>
        {
            // TSK-015: rodzaj (towar/usługa) i sposób realizacji (zakup/produkcja/praca własna) to dwa niezależne kody.
            tb.HasCheckConstraint("CK_InventTable_ItemKind", "\"ItemKind\" IN ('GOODS', 'SERVICE')");
            tb.HasCheckConstraint("CK_InventTable_FulfillmentMethod", "\"FulfillmentMethod\" IN ('PURCHASE', 'PRODUCTION', 'OWN_WORK')");
            tb.HasCheckConstraint("CK_InventTable_ItemId", "length(btrim(\"ItemId\")) > 0");
        });
        entity.Property(e => e.ItemKind).HasMaxLength(16).IsUnicode(false).IsRequired();
        entity.Property(e => e.FulfillmentMethod).HasMaxLength(16).IsUnicode(false).IsRequired();
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin

        // Kartoteka spółki (decyzja 4.1): pozycje dokumentów wskazują ją złożonym kluczem (DataAreaId, RecId).
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_InventTable_DataAreaId_RecId");
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_InventTable_Company");

        // TSK-015: słowniki kartoteki są wskazywane kluczem obcym; bez domyślnych RecId (np. waluta 11, typ 1).
        entity.HasOne<UnitTable>().WithMany().HasForeignKey(e => e.UnitId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_InventTable_Unit");
        entity.HasOne<CurrencyTable>().WithMany().HasForeignKey(e => e.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_InventTable_Currency");
        entity.HasOne<InventGroupTable>().WithMany().HasForeignKey(e => e.InventGroupId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_InventTable_InventGroup");
        entity.HasOne<VendTable>().WithMany().HasForeignKey(e => e.VendorId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_InventTable_Vendor");

        entity.HasIndex(e => e.CurrencyId, "IDX_InventTable_Currency");

        entity.HasIndex(e => e.CurrencyId, "IDX_InventTable_CurrencyId");

        entity.HasIndex(e => e.InventGroupId, "IDX_InventTable_InventGroupId");

        entity.HasIndex(e => e.ItemId, "IDX_InventTable_ItemId");

        entity.HasIndex(e => e.VendorId, "IDX_InventTable_VendorId");

        entity.HasIndex(e => e.RecId, "PK_InventTable")
        .IsUnique()
        ;

        // Ten sam kod może istnieć w każdej spółce; w jednej spółce jest unikalny.
        entity.HasIndex(e => new { e.DataAreaId, e.ItemId }, "UQ_InventTable_Company_ItemId").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Ean)
        .HasMaxLength(50)
        .HasColumnName("EAN");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ItemId).HasMaxLength(50);
        entity.Property(e => e.ItemName).HasMaxLength(255);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Price).HasColumnType("numeric(19, 4)");

        entity.HasOne(d => d.InventType).WithMany(p => p.InventTables)
        .HasForeignKey(d => d.InventTypeId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_InventTable_InventType");
    }
}

internal sealed class InventTypeTableConfiguration : IEntityTypeConfiguration<InventTypeTable>
{
    public void Configure(EntityTypeBuilder<InventTypeTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__InventTy__360414DF756882CE");

        entity.ToTable("InventTypeTable", tb => tb.HasTrigger("trg_UpdateInventTypeModifiedDateTime"));

        entity.HasIndex(e => e.TypeCode, "UQ__InventTy__3E1CDC7C5BF44B7F").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TypeCode).HasMaxLength(50);
        entity.Property(e => e.TypeName).HasMaxLength(100);
    }
}

internal sealed class InvoiceAttachmentConfiguration : IEntityTypeConfiguration<InvoiceAttachment>
{
    public void Configure(EntityTypeBuilder<InvoiceAttachment> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable(tb => tb.HasTrigger("tr_InvoiceAttachments_ValidateFileSize"));

        entity.HasIndex(e => e.CategoryId, "IX_InvoiceAttachments_Category");

        entity.HasIndex(e => e.FileTypeId, "IX_InvoiceAttachments_FileType");

        entity.HasIndex(e => e.InvoiceId, "IX_InvoiceAttachments_InvoiceId");

        entity.Property(e => e.AttachmentNumber)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.Checksum)
        .HasMaxLength(64)
        .IsUnicode(false);
        entity.Property(e => e.Description).HasMaxLength(500);
        entity.Property(e => e.FileName).HasMaxLength(255);
        entity.Property(e => e.FileSizeKb).HasColumnName("FileSizeKB");
        entity.Property(e => e.IsCurrentVersion).HasDefaultValue(true);
        entity.Property(e => e.IsSigned).HasDefaultValue(false);
        entity.Property(e => e.ModifiedOn).HasColumnType("timestamp with time zone");
        entity.Property(e => e.SignatureDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.StoragePath).HasMaxLength(500);
        entity.Property(e => e.StorageSystem)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.UploadedOn)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Version).HasDefaultValue(1);

        entity.HasOne(d => d.Category).WithMany(p => p.InvoiceAttachments)
        .HasForeignKey(d => d.CategoryId)
        .HasConstraintName("FK_InvoiceAttachments_Category");

        entity.HasOne(d => d.FileType).WithMany(p => p.InvoiceAttachments)
        .HasForeignKey(d => d.FileTypeId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_InvoiceAttachments_FileType");

        entity.HasOne(d => d.Invoice).WithMany(p => p.InvoiceAttachments)
        .HasForeignKey(d => d.InvoiceId)
        .HasConstraintName("FK_InvoiceAttachments_SalesInvoice");


        entity.HasOne(d => d.UploadedByNavigation).WithMany(p => p.InvoiceAttachmentUploadedByNavigations)
        .HasForeignKey(d => d.UploadedBy)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_InvoiceAttachments_UploadedBy");
    }
}

internal sealed class InvoiceLineStatusConfiguration : IEntityTypeConfiguration<InvoiceLineStatus>
{
    public void Configure(EntityTypeBuilder<InvoiceLineStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InvoiceLineStatus");

        entity.HasIndex(e => e.StatusCode, "UQ_InvoiceLineStatus_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.StatusCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.StatusName).HasMaxLength(50);
    }
}

internal sealed class InvoiceLineTypeConfiguration : IEntityTypeConfiguration<InvoiceLineType>
{
    public void Configure(EntityTypeBuilder<InvoiceLineType> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InvoiceLineType");

        entity.HasIndex(e => e.TypeCode, "UQ_InvoiceLineType_Code").IsUnique();

        entity.Property(e => e.AccountingCategory)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.IsDiscountAllowed).HasDefaultValue(true);
        entity.Property(e => e.IsTaxable).HasDefaultValue(true);
        entity.Property(e => e.TypeCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.TypeName).HasMaxLength(50);
    }
}

internal sealed class InvoicePaymentScheduleConfiguration : IEntityTypeConfiguration<InvoicePaymentSchedule>
{
    public void Configure(EntityTypeBuilder<InvoicePaymentSchedule> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InvoicePaymentSchedule", tb => tb.HasTrigger("tr_InvoicePaymentSchedule_SetDefaultStatus"));

        entity.HasIndex(e => e.DueDate, "IX_InvoicePaymentSchedule_DueDate");

        entity.HasIndex(e => e.InvoiceId, "IX_InvoicePaymentSchedule_InvoiceId");

        entity.HasIndex(e => e.StatusId, "IX_InvoicePaymentSchedule_Status");

        entity.Property(e => e.ActualAmount).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.Amount).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.BankTransactionRef)
        .HasMaxLength(50)
        .IsUnicode(false);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Notes).HasMaxLength(500);
        entity.Property(e => e.ScheduleNumber)
        .HasMaxLength(20)
        .IsUnicode(false);

        entity.HasOne(d => d.Invoice).WithMany(p => p.InvoicePaymentSchedules)
        .HasForeignKey(d => d.InvoiceId)
        .HasConstraintName("FK_InvoicePaymentSchedule_SalesInvoice");

        entity.HasOne(d => d.PaymentMethod).WithMany(p => p.InvoicePaymentSchedules)
        .HasForeignKey(d => d.PaymentMethodId)
        .HasConstraintName("FK_InvoicePaymentSchedule_PaymentMethod");

        entity.HasOne(d => d.Status).WithMany(p => p.InvoicePaymentSchedules)
        .HasForeignKey(d => d.StatusId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_InvoicePaymentSchedule_PaymentScheduleStatus");
    }
}

internal sealed class InvoiceStatusConfiguration : IEntityTypeConfiguration<InvoiceStatus>
{
    public void Configure(EntityTypeBuilder<InvoiceStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InvoiceStatus");

        entity.HasIndex(e => e.StatusCode, "UQ_InvoiceStatus_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.StatusCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.StatusName).HasMaxLength(50);
    }
}

internal sealed class InvoiceTypeConfiguration : IEntityTypeConfiguration<InvoiceType>
{
    public void Configure(EntityTypeBuilder<InvoiceType> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("InvoiceType");

        entity.HasIndex(e => e.TypeCode, "UQ_InvoiceType_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TypeCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.TypeName).HasMaxLength(50);
    }
}

internal sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.HasIndex(e => e.LocationCode, "UQ_Locations_LocationCode").IsUnique();

        entity.Property(e => e.Address).HasMaxLength(200);
        entity.Property(e => e.City).HasMaxLength(50);
        entity.Property(e => e.Country).HasMaxLength(50);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.LocationCode).HasMaxLength(20);
        entity.Property(e => e.LocationName).HasMaxLength(100);
        entity.Property(e => e.PostalCode).HasMaxLength(20);
    }
}

internal sealed class LogConfiguration : IEntityTypeConfiguration<Log>
{
    public void Configure(EntityTypeBuilder<Log> entity)
    {
        entity.HasKey(e => e.LogId).HasName("pk_logs");

        entity.Property(e => e.AdditionalInfo).IsUnicode(false);
        entity.Property(e => e.CallSite).IsUnicode(false);
        entity.Property(e => e.InnerException).IsUnicode(false);
        entity.Property(e => e.Level).IsUnicode(false);
        entity.Property(e => e.LoggedOnDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Message).IsUnicode(false);
        entity.Property(e => e.StackTrace).IsUnicode(false);
        entity.Property(e => e.Type).IsUnicode(false);
    }
}

internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> entity)
    {
        entity.HasIndex(e => e.IsActive, "IX_MenuItems_IsActive");

        entity.HasIndex(e => e.OrderPosition, "IX_MenuItems_Order");

        entity.HasIndex(e => e.ParentId, "IX_MenuItems_ParentId");

        entity.Property(e => e.CollapseTarget).HasMaxLength(50);
        entity.Property(e => e.CreatedBy).HasMaxLength(100);
        entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.Icon).HasMaxLength(50);
        entity.Property(e => e.IconColor)
        .HasMaxLength(20)
        .HasDefaultValue("text-white");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.MenuGroup).HasMaxLength(50);
        entity.Property(e => e.ModifiedBy).HasMaxLength(100);
        entity.Property(e => e.RequiredRole).HasMaxLength(50);
        entity.Property(e => e.Title).HasMaxLength(50);
        entity.Property(e => e.Url).HasMaxLength(100);

        entity.HasOne(d => d.Parent).WithMany(p => p.InverseParent)
        .HasForeignKey(d => d.ParentId)
        .HasConstraintName("FK_MenuItems_MenuItems");
    }
}

internal sealed class NumberSequenceConfiguration : IEntityTypeConfiguration<NumberSequence>
{
    public void Configure(EntityTypeBuilder<NumberSequence> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__NumberSe__360414DF53227BF2");

        // Numerator = (spółka, kod); format, licznik i rok resetu są weryfikowane także przez bazę (TSK-013).
        entity.Property(e => e.Code).HasMaxLength(20);
        entity.Property(e => e.DataAreaId).HasColumnName("DataAreaId").HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasIndex(e => new { e.DataAreaId, e.Code }, "UQ_NumberSequence_Company_Code").IsUnique();
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_NumberSequence_Company");
        entity.ToTable("NumberSequence", t =>
        {
            t.HasCheckConstraint("CK_NumberSequence_NextNumber", "\"NextNumber\" >= 1");
            t.HasCheckConstraint("CK_NumberSequence_Format", "length(btrim(\"Format\")) > 0 AND \"Format\" ~ '\\{#{3,9}\\}'");
        });
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Format).HasMaxLength(100);
        entity.Property(e => e.LastReset)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        /*
        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.NumberSequenceCreatedByNavigations)
        .HasForeignKey(d => d.CreatedBy)
        .HasConstraintName("FK_NumberSequence_CreatedBy");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.NumberSequenceModifiedByNavigations)
        .HasForeignKey(d => d.ModifiedBy)
        .HasConstraintName("FK_NumberSequence_ModifiedBy");
        */
    }
}

internal sealed class OrderTypeTableConfiguration : IEntityTypeConfiguration<OrderTypeTable>
{
    public void Configure(EntityTypeBuilder<OrderTypeTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__OrderTyp__360414DF95D97C94");

        entity.ToTable("OrderTypeTable");

        entity.HasIndex(e => e.TypeCode, "UQ__OrderTyp__3E1CDC7C735BFDA7").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TypeCode).HasMaxLength(50);
        entity.Property(e => e.TypeName).HasMaxLength(100);
    }
}

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("PaymentMethod");

        entity.HasIndex(e => e.MethodCode, "UQ_PaymentMethod_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.MethodCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.MethodName).HasMaxLength(50);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
    }
}

internal sealed class PaymentScheduleStatusConfiguration : IEntityTypeConfiguration<PaymentScheduleStatus>
{
    public void Configure(EntityTypeBuilder<PaymentScheduleStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("PaymentScheduleStatus");

        entity.HasIndex(e => e.StatusCode, "UQ_PaymentScheduleStatus_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.StatusCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.StatusName).HasMaxLength(50);
    }
}

internal sealed class PaymentStatusConfiguration : IEntityTypeConfiguration<PaymentStatus>
{
    public void Configure(EntityTypeBuilder<PaymentStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("PaymentStatus");

        entity.HasIndex(e => e.StatusCode, "UQ_PaymentStatus_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.StatusCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.StatusName).HasMaxLength(50);
    }
}

internal sealed class PaymentTermsTableConfiguration : IEntityTypeConfiguration<PaymentTermsTable>
{
    public void Configure(EntityTypeBuilder<PaymentTermsTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__PaymentT__360414DF166FE4BC");

        entity.ToTable("PaymentTermsTable");

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Name).HasMaxLength(100);

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.PaymentTermsTableCreatedByNavigations)
        .HasForeignKey(d => d.CreatedBy)
        .HasConstraintName("FK_PaymentTermsTable_CreatedBy");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.PaymentTermsTableModifiedByNavigations)
        .HasForeignKey(d => d.ModifiedBy)
        .HasConstraintName("FK_PaymentTermsTable_ModifiedBy");
    }
}

internal sealed class PriorityLevelConfiguration : IEntityTypeConfiguration<PriorityLevel>
{
    public void Configure(EntityTypeBuilder<PriorityLevel> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__Priority__360414DF99C68520");

        entity.ToTable("PriorityLevel");

        entity.Property(e => e.Code).HasMaxLength(10);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(50);
    }
}

internal sealed class ProdIssueConfiguration : IEntityTypeConfiguration<ProdIssue>
{
    public void Configure(EntityTypeBuilder<ProdIssue> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProdIssu__360414DF313A3493");

        entity.ToTable("ProdIssue");

        entity.Property(e => e.IssueDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.ProdOrderId).HasMaxLength(20);
        entity.Property(e => e.Status).HasDefaultValue(1);
    }
}

internal sealed class ProdIssueLineConfiguration : IEntityTypeConfiguration<ProdIssueLine>
{
    public void Configure(EntityTypeBuilder<ProdIssueLine> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProdIssu__360414DFF3CC43F7");

        entity.ToTable("ProdIssueLine");

        entity.Property(e => e.Qty).HasColumnType("numeric(18, 3)");
    }
}

internal sealed class ProdOrderConfiguration : IEntityTypeConfiguration<ProdOrder>
{
    public void Configure(EntityTypeBuilder<ProdOrder> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProdOrde__33C3ADBF63BBE0BF");

        entity.ToTable("ProdOrder");

        entity.Property(e => e.CompletionPercent).HasDefaultValue(0.0);
        entity.Property(e => e.CreatedDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.EndDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ModifiedDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ProdOrderId).HasMaxLength(20);
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 3)");
        entity.Property(e => e.StartDate).HasColumnType("timestamp with time zone");
    }
}

internal sealed class ProdOrderComponentConfiguration : IEntityTypeConfiguration<ProdOrderComponent>
{
    public void Configure(EntityTypeBuilder<ProdOrderComponent> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProdOrde__360414DFD3E2D287");

        entity.ToTable("ProdOrderComponent");

        entity.Property(e => e.ProdOrderId).HasMaxLength(20);
        entity.Property(e => e.QtyIssued)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(18, 3)");
        entity.Property(e => e.QtyRequired).HasColumnType("numeric(18, 3)");
    }
}

internal sealed class ProdOrderLineConfiguration : IEntityTypeConfiguration<ProdOrderLine>
{
    public void Configure(EntityTypeBuilder<ProdOrderLine> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProdOrde__360414DFDA683EC7");

        entity.ToTable("ProdOrderLine");

        entity.Property(e => e.ActualHours).HasColumnType("numeric(10, 2)");
        entity.Property(e => e.CompletedQty)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(18, 3)");
        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.EndDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.PlannedHours).HasColumnType("numeric(10, 2)");
        entity.Property(e => e.ProdOrderId).HasMaxLength(20);
        entity.Property(e => e.StartDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Status).HasDefaultValue(1);

        entity.HasOne(d => d.WorkCenterResource).WithMany(p => p.ProdOrderLines)
        .HasForeignKey(d => d.WorkCenterResourceId)
        .HasConstraintName("FK_ProdOrderLine_WorkCenterResource");
    }
}

internal sealed class ProjActivityConfiguration : IEntityTypeConfiguration<ProjActivity>
{
    public void Configure(EntityTypeBuilder<ProjActivity> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.Property(e => e.ActivityId).HasMaxLength(50);
        entity.Property(e => e.ActivityName).HasMaxLength(100);
        entity.Property(e => e.EndDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.StartDate).HasColumnType("timestamp with time zone");

        entity.HasOne(d => d.Proj).WithMany(p => p.ProjActivities)
        .HasForeignKey(d => d.ProjId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_ProjActivities_ProjTable");
    }
}

internal sealed class ProjGroupConfiguration : IEntityTypeConfiguration<ProjGroup>
{
    public void Configure(EntityTypeBuilder<ProjGroup> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("ProjGroup");

        entity.Property(e => e.BudgetAmount).HasColumnType("numeric(32, 16)");
        entity.Property(e => e.GroupId)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.GroupName).HasMaxLength(100);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Notes).HasMaxLength(500);
    }
}

internal sealed class ProjTableConfiguration : IEntityTypeConfiguration<ProjTable>
{
    public void Configure(EntityTypeBuilder<ProjTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("ProjTable", tb =>
        {
            tb.HasComment("Tabela główna projektów - zawiera wszystkie podstawowe informacje o projektach");
            // Fazy projektu mają stabilne kody (TSK-029); faza sprzed wstrzymania istnieje tylko we wstrzymaniu.
            tb.HasCheckConstraint("CK_ProjTable_PhaseCode", "\"PhaseCode\" IN ('CREATED','IN_PROGRESS','EXECUTED','CLOSED','ON_HOLD','CANCELLED')");
            tb.HasCheckConstraint("CK_ProjTable_PhaseBeforeHold",
                "(\"PhaseCode\" = 'ON_HOLD' AND \"PhaseBeforeHold\" IS NOT NULL AND \"PhaseBeforeHold\" IN ('CREATED','IN_PROGRESS','EXECUTED')) OR (\"PhaseCode\" <> 'ON_HOLD' AND \"PhaseBeforeHold\" IS NULL)");
        });
        entity.Property(e => e.PhaseCode).HasMaxLength(20).IsUnicode(false).IsRequired().HasDefaultValue(Gr8B.Engine.ProjectPhaseCodes.Created);
        entity.Property(e => e.PhaseBeforeHold).HasMaxLength(20).IsUnicode(false);

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_ProjTable_DataAreaId_RecId");
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProjTable_Company");

        entity.HasIndex(e => e.CustId, "IX_ProjTable_CustId");

        entity.HasIndex(e => e.ManagerId, "IX_ProjTable_ManagerId");

        // Numer projektu jest unikalny w spółce (D02, COM-02): każda spółka numeruje od własnego PRJ-001.
        entity.HasIndex(e => new { e.DataAreaId, e.ProjId }, "UQ_ProjTable_Company_ProjId").IsUnique();

        entity.HasIndex(e => e.RiskLevelId, "IX_ProjTable_RiskLevelId");

        entity.HasIndex(e => e.VendId, "IX_ProjTable_VendId");

        entity.Property(e => e.ActualAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.BudgetAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.CreatedBy).HasMaxLength(50);
        entity.Property(e => e.CreatedDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.CustId).HasComment("Identyfikator klienta - powiązany z tabelą CustTable");
        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.EndDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ManagerId).HasComment("Identyfikator menedżera projektu - powiązany z tabelą Employees");
        entity.Property(e => e.ModifiedBy).HasMaxLength(50);
        entity.Property(e => e.ModifiedDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ProjId).HasMaxLength(50);
        entity.Property(e => e.ProjName).HasMaxLength(100);
        entity.Property(e => e.RiskLevelId).HasComment("Identyfikator poziomu ryzyka projektu - powiązany z tabelą RiskLevel");
        entity.Property(e => e.StartDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.VendId).HasComment("Identyfikator dostawcy/wykonawcy - powiązany z tabelą VendTable");

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.CurrencyCode)
        .HasConstraintName("FK_ProjTable_Currency");

        entity.HasOne(d => d.Cust).WithMany(p => p.ProjTables)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .HasConstraintName("FK_ProjTable_CustTable");

        entity.HasOne(d => d.Manager).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.ManagerId)
        .HasConstraintName("FK_ProjTable_Employees_Manager");

        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin (US-006)
        // US-006: projekt nadrzędny z tej samej spółki (złożony FK do AK_ProjTable_DataAreaId_RecId).
        entity.HasOne(d => d.ParentProj).WithMany(p => p.InverseParentProj)
        .HasForeignKey(d => new { d.DataAreaId, d.ParentProjId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_ProjTable_ParentProj");

        entity.HasOne(d => d.Phase).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.PhaseId)
        .HasConstraintName("FK_ProjTable_ProjectPhase");

        entity.HasOne(d => d.ProjGroup).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.ProjGroupId)
        .HasConstraintName("FK_ProjTable_ProjGroup");

        entity.HasOne(d => d.ProjPriorityNavigation).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.ProjPriority)
        .HasConstraintName("FK_ProjTable_ProjectPriority");

        entity.HasOne(d => d.ProjStatusNavigation).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.ProjStatus)
        .HasConstraintName("FK_ProjTable_ProjectStatus");

        entity.HasOne(d => d.ProjTypeNavigation).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.ProjType)
        .HasConstraintName("FK_ProjTable_ProjType");

        entity.HasOne(d => d.RiskLevel).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.RiskLevelId)
        .HasConstraintName("FK_ProjTable_RiskLevel");

        entity.HasOne(d => d.Vend).WithMany(p => p.ProjTables)
        .HasForeignKey(d => d.VendId)
        .HasConstraintName("FK_ProjTable_VendTable");
    }
}

internal sealed class ProjTypeConfiguration : IEntityTypeConfiguration<ProjType>
{
    public void Configure(EntityTypeBuilder<ProjType> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("ProjType");

        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.TypeId).HasMaxLength(20);
        entity.Property(e => e.TypeName).HasMaxLength(100);
    }
}

internal sealed class ProjectAttachmentConfiguration : IEntityTypeConfiguration<ProjectAttachment>
{
    public void Configure(EntityTypeBuilder<ProjectAttachment> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProjectA__360414DF14A81328");

        entity.Property(e => e.FileName).HasMaxLength(255);
        entity.Property(e => e.FilePath).HasMaxLength(500);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.UploadedBy).HasMaxLength(50);
        entity.Property(e => e.UploadedDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");

        entity.HasOne(d => d.Proj).WithMany(p => p.ProjectAttachments)
        .HasForeignKey(d => d.ProjId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK__ProjectAt__ProjI__1D114BD1");
    }
}

internal sealed class ProjectDocumentRelationConfiguration : IEntityTypeConfiguration<ProjectDocumentRelation>
{
    public void Configure(EntityTypeBuilder<ProjectDocumentRelation> entity)
    {
        entity.HasKey(e => e.RelationId);

        entity.ToTable("ProjectDocumentRelation");

        entity.HasIndex(e => new { e.PlannedDate, e.ActualDate }, "IX_ProjectDocumentRelation_Dates");

        entity.HasIndex(e => new { e.DocumentType, e.DocumentId }, "IX_ProjectDocumentRelation_Document");

        entity.HasIndex(e => new { e.ProjectId, e.Status }, "IX_ProjectDocumentRelation_Project");

        entity.Property(e => e.RelationId).HasDefaultValueSql("gen_random_uuid()");
        entity.Property(e => e.CreatedOn).HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.DocumentType)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.FinancialWeight).HasColumnType("numeric(5, 2)");
        entity.Property(e => e.IsCriticalPath).HasDefaultValue(false);
        entity.Property(e => e.RelationRole)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.Status)
        .HasMaxLength(20)
        .IsUnicode(false)
        .HasDefaultValue("ACTIVE");

        entity.HasOne(d => d.DocumentTypeNavigation).WithMany(p => p.ProjectDocumentRelations)
        .HasPrincipalKey(p => p.TypeCode)
        .HasForeignKey(d => d.DocumentType)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_ProjectDocumentRelation_DocumentType");

        entity.HasOne(d => d.Project).WithMany(p => p.ProjectDocumentRelations)
        .HasForeignKey(d => d.ProjectId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_ProjectDocumentRelation_Project");
    }
}

internal sealed class ProjectPhaseConfiguration : IEntityTypeConfiguration<ProjectPhase>
{
    public void Configure(EntityTypeBuilder<ProjectPhase> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProjectP__360414DFE2AAF2EF");

        entity.ToTable("ProjectPhase");

        entity.Property(e => e.Code).HasMaxLength(20);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(100);
    }
}

internal sealed class ProjectPriorytyConfiguration : IEntityTypeConfiguration<ProjectPrioryty>
{
    public void Configure(EntityTypeBuilder<ProjectPrioryty> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProjectP__360414DF5518837A");

        entity.ToTable("ProjectPrioryty");

        entity.Property(e => e.Code).HasMaxLength(20);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(100);
    }
}

internal sealed class ProjectStatusConfiguration : IEntityTypeConfiguration<ProjectStatus>
{
    public void Configure(EntityTypeBuilder<ProjectStatus> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProjectS__360414DFD7DB7EC8");

        entity.ToTable("ProjectStatus");

        entity.Property(e => e.Code).HasMaxLength(20);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(100);
    }
}

internal sealed class ProjectTagConfiguration : IEntityTypeConfiguration<ProjectTag>
{
    public void Configure(EntityTypeBuilder<ProjectTag> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProjectT__360414DFA880D97E");

        entity.HasIndex(e => e.TagName, "UQ__ProjectT__BDE0FD1DD1D75F59").IsUnique();

        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.TagName).HasMaxLength(100);
    }
}

internal sealed class ProjectTagLinkConfiguration : IEntityTypeConfiguration<ProjectTagLink>
{
    public void Configure(EntityTypeBuilder<ProjectTagLink> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__ProjectT__360414DF2C7446A1");

        entity.ToTable("ProjectTagLink");

        entity.Property(e => e.IsActive).HasDefaultValue(true);

        entity.HasOne(d => d.Proj).WithMany(p => p.ProjectTagLinks)
        .HasForeignKey(d => d.ProjId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK__ProjectTa__ProjI__1758727B");

        entity.HasOne(d => d.Tag).WithMany(p => p.ProjectTagLinks)
        .HasForeignKey(d => d.TagId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK__ProjectTa__TagId__184C96B4");
    }
}

internal sealed class PurchOrderConfiguration : IEntityTypeConfiguration<PurchOrder>
{
    public void Configure(EntityTypeBuilder<PurchOrder> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("PurchOrder", t =>
        {
            t.HasCheckConstraint("CK_PurchOrder_Status", "\"PurchOrderStatus\" IN (0,1,2,3)");
            t.HasCheckConstraint("CK_PurchOrder_Number", "COALESCE(length(btrim(\"PurchOrderId\")),0) > 0");
        });

        entity.Property(e => e.ConfirmedDeliveryDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CreatedDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.DeliveryDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(50);
        entity.Property(e => e.PurchOrderId).HasMaxLength(20);
        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.CreatedByAccount).HasMaxLength(450);
        entity.Property(e => e.VendId).IsRequired();
        entity.Property(e => e.ProjId).IsRequired();
        entity.Property(e => e.CurrencyCode).IsRequired();
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_PurchOrder_DataAreaId_RecId");
        entity.HasIndex(e => new { e.DataAreaId, e.PurchOrderId }, "UQ_PurchOrder_Company_Number").IsUnique();
        entity.HasIndex(e => new { e.DataAreaId, e.RequestKey }, "UQ_PurchOrder_Company_RequestKey").IsUnique();
        entity.HasIndex(e => e.ProjId, "IX_PurchOrder_Project");
        entity.HasOne<VendTable>().WithMany().HasForeignKey(e => e.VendId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrder_Vendor");
        entity.HasOne<ProjTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.ProjId })
            .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrder_Project");
        entity.HasOne<CurrencyTable>().WithMany().HasForeignKey(e => e.CurrencyCode)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrder_Currency");
    }
}

internal sealed class PurchOrderLineConfiguration : IEntityTypeConfiguration<PurchOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchOrderLine> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("PurchOrderLine", t =>
        {
            t.HasCheckConstraint("CK_PurchOrderLine_Qty", "\"QtyOrdered\" > 0");
            t.HasCheckConstraint("CK_PurchOrderLine_Price", "\"Price\" >= 0 AND \"DiscountAmount\" >= 0 AND \"DiscountPercentage\" BETWEEN 0 AND 100 AND \"TotalAmount\" >= 0");
            t.HasCheckConstraint("CK_PurchOrderLine_Executed", "\"QtyCancelled\" >= 0 AND COALESCE(\"QtyRecieved\",0) >= 0 AND \"QtyCancelled\" + COALESCE(\"QtyRecieved\",0) <= \"QtyOrdered\"");
            t.HasCheckConstraint("CK_PurchOrderLine_Number", "\"LineNumber\" >= 1");
        });

        entity.Property(e => e.ConfirmDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.DeliveryDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.DiscountAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.DiscountPercentage).HasColumnType("numeric(5, 2)");
        entity.Property(e => e.Price).HasColumnType("numeric(19, 4)").IsRequired();
        entity.Property(e => e.TotalAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.QtyOrdered).IsRequired();
        entity.Property(e => e.Unit).IsRequired();
        entity.Property(e => e.QtyCancelled).HasColumnType("numeric(18, 4)").HasDefaultValue(0m);
        entity.HasIndex(e => new { e.PurchOrderId, e.LineNumber }, "UQ_PurchOrderLine_Order_Number").IsUnique();
        entity.HasIndex(e => e.RefSalesOrderLine, "IX_PurchOrderLine_Source");
        entity.HasOne(e => e.PurchOrder).WithMany(o => o.Lines).HasForeignKey(e => e.PurchOrderId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderLine_Order");
        entity.HasOne<InventTable>().WithMany().HasForeignKey(e => e.ItemId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderLine_Item");
        entity.HasOne<UnitTable>().WithMany().HasForeignKey(e => e.Unit)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderLine_Unit");
        entity.HasOne<SalesOrderLine>().WithMany().HasForeignKey(e => e.RefSalesOrderLine)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PurchOrderLine_SourceSalesLine");
    }
}

internal sealed class RiskLevelConfiguration : IEntityTypeConfiguration<RiskLevel>
{
    public void Configure(EntityTypeBuilder<RiskLevel> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__RiskLeve__360414DFEF137CE9");

        entity.ToTable("RiskLevel");

        entity.Property(e => e.Code).HasMaxLength(20);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(100);
    }
}

internal sealed class RouteConfiguration : IEntityTypeConfiguration<Route>
{
    public void Configure(EntityTypeBuilder<Route> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__Route__360414DFFD91694D");

        entity.ToTable("Route");

        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Version).HasMaxLength(20);
    }
}

internal sealed class RouteOperationConfiguration : IEntityTypeConfiguration<RouteOperation>
{
    public void Configure(EntityTypeBuilder<RouteOperation> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__RouteOpe__360414DF36386A03");

        entity.ToTable("RouteOperation");

        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.SetupHours).HasColumnType("numeric(10, 2)");
        entity.Property(e => e.StandardHours).HasColumnType("numeric(10, 2)");

        entity.HasOne(d => d.WorkCenter).WithMany(p => p.RouteOperations)
        .HasForeignKey(d => d.WorkCenterId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_RouteOperation_WorkCenterGroup");
    }
}

internal sealed class SalesAgreementLineConfiguration : IEntityTypeConfiguration<SalesAgreementLine>
{
    public void Configure(EntityTypeBuilder<SalesAgreementLine> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesAgreementLine");

        entity.HasIndex(e => e.AgreementId, "IX_SalesAgreementLine_AgreementId");

        entity.HasIndex(e => e.ItemId, "IX_SalesAgreementLine_ItemId");

        entity.HasIndex(e => e.UnitId, "IX_SalesAgreementLine_UnitId");

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.DiscountAmount)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(18, 6)");
        entity.Property(e => e.DiscountPercent)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(5, 2)");
        entity.Property(e => e.EndDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.LineAmount).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.MaxOrderQty).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.MinOrderQty).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Quantity).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.StartDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.UnitPrice).HasColumnType("numeric(18, 6)");

        entity.HasOne(d => d.Agreement).WithMany(p => p.SalesAgreementLines)
        .HasForeignKey(d => d.AgreementId)
        .HasConstraintName("FK_SalesAgreementLine_SalesAgreement");

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesAgreementLineCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

        entity.HasOne(d => d.Item).WithMany(p => p.SalesAgreementLines)
        .HasForeignKey(d => d.ItemId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesAgreementLine_InventTable");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesAgreementLineModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);

        entity.HasOne(d => d.Unit).WithMany(p => p.SalesAgreementLines)
        .HasForeignKey(d => d.UnitId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesAgreementLine_UnitTable");
    }
}

internal sealed class SalesAgreementStatusConfiguration : IEntityTypeConfiguration<SalesAgreementStatus>
{
    public void Configure(EntityTypeBuilder<SalesAgreementStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesAgreementStatus");

        entity.HasIndex(e => e.IsActive, "IX_SalesAgreementStatus_IsActive");

        entity.HasIndex(e => e.StatusCode, "IX_SalesAgreementStatus_StatusCode");

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.StatusCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.StatusName).HasMaxLength(50);

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesAgreementStatusCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesAgreementStatusModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);
    }
}

internal sealed class SalesAgreementTableConfiguration : IEntityTypeConfiguration<SalesAgreementTable>
{
    public void Configure(EntityTypeBuilder<SalesAgreementTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesAgreementTable");

        entity.HasIndex(e => e.AgreementId, "IX_SalesAgreementTable_AgreementId");

        entity.HasIndex(e => e.AgreementStatus, "IX_SalesAgreementTable_AgreementStatus");

        entity.HasIndex(e => e.CustId, "IX_SalesAgreementTable_CustId");

        entity.HasIndex(e => new { e.ValidFromDate, e.ValidToDate }, "IX_SalesAgreementTable_ValidDates");

        entity.Property(e => e.AgreementDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.AgreementId)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ValidFromDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ValidToDate).HasColumnType("timestamp with time zone");

        entity.HasOne(d => d.AgreementStatusNavigation).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.AgreementStatus)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesAgreementTable_AgreementStatus");

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesAgreementTableCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.CurrencyCode)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesAgreementTable_CurrencyTable");

        entity.HasOne(d => d.Cust).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.CustId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesAgreementTable_CustTable");

        entity.HasOne(d => d.DeliveryTerms).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.DeliveryTermsId)
        .HasConstraintName("FK_SalesAgreementTable_DeliveryTerms");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesAgreementTableModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);

        entity.HasOne(d => d.PaymentTermsNavigation).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.PaymentTerms)
        .HasConstraintName("FK_SalesAgreementTable_PaymentTermsTable");

        entity.HasOne(d => d.Project).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.ProjectId)
        .HasConstraintName("FK_SalesAgreementTable_ProjTable");

        entity.HasOne(d => d.SalesOrder).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.SalesOrderId)
        .HasConstraintName("FK_SalesAgreementTable_SalesOrder");

        entity.HasOne(d => d.SalesQuotation).WithMany(p => p.SalesAgreementTables)
        .HasForeignKey(d => d.SalesQuotationId)
        .HasConstraintName("FK_SalesAgreementTable_SalesQuotation");
    }
}

internal sealed class SalesCategoryConfiguration : IEntityTypeConfiguration<SalesCategory>
{
    public void Configure(EntityTypeBuilder<SalesCategory> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesCategory");

        entity.Property(e => e.Description).HasMaxLength(50);
        entity.Property(e => e.SalesCategoryId).HasMaxLength(50);
        entity.Property(e => e.SalesCategoryName).HasMaxLength(50);
    }
}

internal sealed class SalesGroupConfiguration : IEntityTypeConfiguration<SalesGroup>
{
    public void Configure(EntityTypeBuilder<SalesGroup> entity)
    {
        entity
        .HasNoKey()
        .ToTable("SalesGroup");

        entity.Property(e => e.SalesGroupDescription).HasMaxLength(100);
        entity.Property(e => e.SalesGroupId).HasMaxLength(20);
        entity.Property(e => e.SalesGroupName).HasMaxLength(50);
    }
}

internal sealed class SalesInvoiceLineConfiguration : IEntityTypeConfiguration<SalesInvoiceLine>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceLine> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesInvoiceLine", tb =>
        {
            tb.HasTrigger("tr_SalesInvoiceLine_CalculateAmounts");
            // Pozycja ze źródłem w zamówieniu musi nieść zamówienie: inaczej złożone FK (MATCH SIMPLE) nie byłyby sprawdzane.
            tb.HasCheckConstraint("CK_SalesInvoiceLine_OrderLineHasOrder", "\"SalesOrderLineId\" IS NULL OR \"SalesOrderId\" IS NOT NULL");
        });

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesInvoiceLine_Company");

        entity.HasIndex(e => e.InvoiceId, "IX_SalesInvoiceLine_Invoice");

        entity.HasIndex(e => e.ItemId, "IX_SalesInvoiceLine_Item").HasFilter("(\"ItemId\" IS NOT NULL)");

        entity.HasIndex(e => e.ProjectId, "IX_SalesInvoiceLine_Project").HasFilter("(\"ProjectId\" IS NOT NULL)");

        entity.HasIndex(e => e.LineStatusId, "IX_SalesInvoiceLine_Status");

        entity.HasIndex(e => new { e.InvoiceId, e.LineNumber }, "UQ_SalesInvoiceLine_InvoiceLine").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(500);
        entity.Property(e => e.DiscountAmount)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(18, 6)");
        entity.Property(e => e.DiscountPercent)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(5, 2)");
        entity.Property(e => e.ExchangeRate)
        .HasDefaultValue(1m)
        .HasColumnType("numeric(18, 6)");
        entity.Property(e => e.Glaccount)
        .HasMaxLength(20)
        .IsUnicode(false)
        .HasColumnName("GLAccount");
        entity.Property(e => e.GrossAmount).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.IsManualEntry).HasDefaultValue(false);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.NetAmount).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.Quantity).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.TaxAmount).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.UnitPrice).HasColumnType("numeric(18, 6)");

        entity.HasOne(d => d.Currency).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => d.CurrencyId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesInvoiceLine_Currency");

        entity.HasOne(d => d.Invoice).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => new { d.DataAreaId, d.InvoiceId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .HasConstraintName("FK_SalesInvoiceLine_SalesInvoice");

        entity.HasOne(d => d.Item).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => new { d.DataAreaId, d.ItemId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .HasConstraintName("FK_SalesInvoiceLine_InventTable");

        entity.HasOne(d => d.LineStatus).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => d.LineStatusId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesInvoiceLine_LineStatus");

        entity.HasOne(d => d.LineType).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => d.LineTypeId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesInvoiceLine_InvoiceLineType");

        entity.HasOne(d => d.Project).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => new { d.DataAreaId, d.ProjectId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesInvoiceLine_Project");

        // Pozycja zamówienia należy do zamówienia pozycji faktury; zgodność tego zamówienia z zamówieniem nagłówka
        // (a przez nie ze spółką) egzekwuje FK_SalesInvoiceLine_InvoiceOrder z migracji InvoiceLineSourceAndDraftForm.
        entity.HasOne(d => d.SalesOrderLine).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => new { d.SalesOrderId, d.SalesOrderLineId })
        .HasPrincipalKey(p => new { p.SalesOrderId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesInvoiceLine_SalesOrderLine");

        entity.HasOne(d => d.TaxGroup).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => d.TaxGroupId)
        .HasConstraintName("FK_SalesInvoiceLine_TaxGroup");

        entity.HasOne(d => d.Unit).WithMany(p => p.SalesInvoiceLines)
        .HasForeignKey(d => d.UnitId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesInvoiceLine_Unit");
    }
}

internal sealed class SalesInvoiceTableConfiguration : IEntityTypeConfiguration<SalesInvoiceTable>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesInvoiceTable");

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesInvoiceTable_Company");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_SalesInvoiceTable_DataAreaId_RecId");

        entity.HasIndex(e => e.CustId, "IX_SalesInvoiceTable_CustId");

        entity.HasIndex(e => e.InvoiceDate, "IX_SalesInvoiceTable_InvoiceDate");

        entity.HasIndex(e => e.InvoiceStatus, "IX_SalesInvoiceTable_InvoiceStatus");

        entity.HasIndex(e => e.InvoiceType, "IX_SalesInvoiceTable_InvoiceType");

        entity.HasIndex(e => e.PaymentStatus, "IX_SalesInvoiceTable_PaymentStatus");

        entity.HasIndex(e => e.ProjectId, "IX_SalesInvoiceTable_Project");

        entity.HasIndex(e => new { e.InvoiceStatus, e.PaymentStatus }, "IX_SalesInvoiceTable_Status");

        entity.HasIndex(e => e.TaxCompliance, "IX_SalesInvoiceTable_TaxCompliance");

        entity.HasIndex(e => new { e.DataAreaId, e.InvoiceId }, "UQ_SalesInvoiceTable_Company_InvoiceId").IsUnique();

        entity.Property(e => e.AttachmentsCount).HasDefaultValue(0);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.DiscountTotal)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(18, 2)");
        entity.Property(e => e.EinvoiceGuid).HasColumnName("EInvoiceGuid");
        entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.FiscalizationId)
        .HasMaxLength(50)
        .IsUnicode(false);
        entity.Property(e => e.GrossAmount).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.InvoiceId)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.IsElectronic).HasDefaultValue(false);
        entity.Property(e => e.IsExported).HasDefaultValue(false);
        entity.Property(e => e.IsPosted).HasDefaultValue(false);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.NetAmount).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.OutstandingAmount).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.PaidAmount)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(18, 2)");
        entity.Property(e => e.PostedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TaxAmount).HasColumnType("numeric(18, 2)");

        entity.HasOne(d => d.Cust).WithMany(p => p.SalesInvoiceTables)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesInvoiceTable_CustTable");

        entity.HasOne(d => d.InvoiceStatusNavigation).WithMany(p => p.SalesInvoiceTables)
        .HasForeignKey(d => d.InvoiceStatus)
        .HasConstraintName("FK_SalesInvoiceTable_InvoiceStatus");

        entity.HasOne(d => d.InvoiceTypeNavigation).WithMany(p => p.SalesInvoiceTables)
        .HasForeignKey(d => d.InvoiceType)
        .HasConstraintName("FK_SalesInvoiceTable_InvoiceType");

        entity.HasOne(d => d.PaymentStatusNavigation).WithMany(p => p.SalesInvoiceTables)
        .HasForeignKey(d => d.PaymentStatus)
        .HasConstraintName("FK_SalesInvoiceTable_PaymentStatus");

        entity.HasOne(d => d.Project).WithMany(p => p.SalesInvoiceTables)
        .HasForeignKey(d => new { d.DataAreaId, d.ProjectId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesInvoiceTable_ProjTable");

        entity.HasOne(d => d.SalesOrder).WithMany(p => p.SalesInvoiceTables)
        .HasForeignKey(d => new { d.DataAreaId, d.SalesOrderId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesInvoiceTable_SalesOrder");

        entity.HasOne<SalesQuotationTable>().WithMany()
        .HasForeignKey(d => new { d.DataAreaId, d.SalesQuotationId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesInvoiceTable_SalesQuotation");

        entity.HasOne(d => d.TaxComplianceNavigation).WithMany(p => p.SalesInvoiceTables)
        .HasForeignKey(d => d.TaxCompliance)
        .HasConstraintName("FK_SalesInvoiceTable_TaxCompliance");
    }
}

internal sealed class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesOrder", tb => tb.HasComment("Zamówienia produktów"));

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrder_Company");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasIndex(e => new { e.DataAreaId, e.SalesOrderId }, "UQ_SalesOrder_Company_SalesOrderId").IsUnique();
        // TSK-023/024: jedna oferta -> jedno zamówienie (także po zmianie wersji); źródła w tej samej spółce.
        entity.HasIndex(e => e.SourceQuotationRecId, "UQ_SalesOrder_SourceQuotation").IsUnique().HasFilter("\"SourceQuotationRecId\" IS NOT NULL");
        entity.HasOne<SalesQuotationTable>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SourceQuotationRecId })
            .HasPrincipalKey(q => new { q.DataAreaId, q.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrder_SourceQuotation");
        entity.HasOne<SalesQuotationVersion>().WithMany()
            .HasForeignKey(e => new { e.DataAreaId, e.SourceQuotationVersionRecId })
            .HasPrincipalKey(v => new { v.DataAreaId, v.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrder_SourceQuotationVersion");
        entity.ToTable(t => t.HasCheckConstraint("CK_SalesOrder_QuotationSource",
            "(\"SourceQuotationRecId\" IS NULL) = (\"SourceQuotationVersionRecId\" IS NULL)"));
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_SalesOrder_DataAreaId_RecId");

        entity.HasIndex(e => e.ExpectedShipDate, "IDX_SalesOrder_ExpectedShipDate");

        entity.Property(e => e.RecId).HasComment("Autonumer");
        entity.Property(e => e.CreatedDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasComment("Data utworzenia")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.CustId).HasComment("Id odbiorcy z optimy");
        entity.Property(e => e.Description)
        .HasMaxLength(50)
        .HasComment("Opis do zamówienia");
        entity.Property(e => e.ExpectedShipDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ExtSalesOrderId).HasMaxLength(50);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.SalesOrderId)
        .HasMaxLength(20)
        .HasComment("Identyfikator");
        entity.Property(e => e.TotalAmount)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(19, 4)");

        entity.HasOne(d => d.CreatedUserNavigation).WithMany(p => p.SalesOrderCreatedUserNavigations)
        .HasForeignKey(d => d.CreatedUser)
        .HasConstraintName("FK_SalesOrder_CreatedUser");

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.SalesOrders)
        .HasForeignKey(d => d.CurrencyCode)
        .HasConstraintName("FK_SalesOrder_Currency");

        entity.HasOne(d => d.Cust).WithMany(p => p.SalesOrders)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesOrder_Customer");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesOrderModifiedByNavigations)
        .HasForeignKey(d => d.ModifiedBy)
        .HasConstraintName("FK_SalesOrder_ModifiedBy");

        entity.HasOne(d => d.OrderType).WithMany(p => p.SalesOrders)
        .HasForeignKey(d => d.OrderTypeId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesOrder_OrderType");

        entity.HasOne(d => d.Proj).WithMany(p => p.SalesOrders)
        .HasForeignKey(d => new { d.DataAreaId, d.ProjId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesOrder_ProjTable");

        entity.HasOne(d => d.SalesOrderStatusNavigation).WithMany(p => p.SalesOrders)
        .HasForeignKey(d => d.SalesOrderStatus)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesOrder_Status");

        entity.HasOne(d => d.SalesRep).WithMany(p => p.SalesOrderSalesReps)
        .HasForeignKey(d => d.SalesRepId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesOrder_SalesRep");
        entity.Ignore(e => e.CreatedUserNavigation);
        entity.Ignore(e => e.ModifiedByNavigation);
    }
}

internal sealed class SalesOrderLineConfiguration : IEntityTypeConfiguration<SalesOrderLine>
{
    public void Configure(EntityTypeBuilder<SalesOrderLine> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesOrderLine", t => t.HasCheckConstraint("CK_SalesOrderLine_QtyCancelled", "\"QtyCancelled\" >= 0 AND \"QtyCancelled\" <= \"Qty\""));
        entity.Property(e => e.QtyCancelled).HasColumnType("numeric(18, 4)").HasDefaultValue(0m);

        entity.HasIndex(e => e.ItemId, "IX_SalesOrderLine_ItemId");
        entity.HasOne<SalesQuotationVersionLine>().WithMany()
            .HasForeignKey(e => e.SourceQuotationVersionLineRecId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesOrderLine_SourceQuotationVersionLine");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        // Numer pozycji jest unikalny w zamówieniu: równoległe dodanie dwóch pozycji nie zduplikuje LP.
        entity.HasIndex(e => new { e.SalesOrderId, e.LineNumber }, "UQ_SalesOrderLine_Order_LineNumber").IsUnique();
        // Cel złożonego FK źródła pozycji faktury: pozycja razem z jej zamówieniem.
        entity.HasAlternateKey(e => new { e.SalesOrderId, e.RecId }).HasName("AK_SalesOrderLine_SalesOrderId_RecId");

        entity.Property(e => e.BatchNumber).HasMaxLength(50);
        entity.Property(e => e.ClosedDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CompletionDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CompletionPercent).HasColumnType("numeric(5, 2)");
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.CustItemId).HasMaxLength(50);
        entity.Property(e => e.Description).HasMaxLength(250);
        entity.Property(e => e.DiscountAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.DiscountPercentage).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.OrderedDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Qty).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.QtyOrdered).HasColumnType("numeric(18, 4)");
        entity.Property(e => e.SalesPrice).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.SerialNumber).HasMaxLength(50);
        entity.Property(e => e.TaxAmount).HasColumnType("numeric(19, 4)");
        entity.Property(e => e.TaxRate).HasColumnType("numeric(5, 2)");
        entity.Property(e => e.TotalLineAmount)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(19, 4)");

        entity.HasOne(d => d.ClosedByNavigation).WithMany(p => p.SalesOrderLineClosedByNavigations)
        .HasForeignKey(d => d.ClosedBy)
        .HasConstraintName("FK_SalesOrderLine_User_ClosedBy");

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesOrderLineCreatedByNavigations)
        .HasForeignKey(d => d.CreatedBy)
        .HasConstraintName("FK_SalesOrderLine_User_CreatedBy");

        entity.HasOne(d => d.InventGroup).WithMany(p => p.SalesOrderLines)
        .HasForeignKey(d => d.InventGroupId)
        .HasConstraintName("FK_SalesOrderLine_InventGroup");

        entity.HasOne(d => d.Item).WithMany(p => p.SalesOrderLines)
        .HasForeignKey(d => d.ItemId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesOrderLine_InventTable");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesOrderLineModifiedByNavigations)
        .HasForeignKey(d => d.ModifiedBy)
        .HasConstraintName("FK_SalesOrderLine_User_ModifiedBy");

        entity.HasOne(d => d.QuotationLine).WithMany(p => p.SalesOrderLines)
        .HasForeignKey(d => d.QuotationLineId)
        .HasConstraintName("FK_SalesOrderLine_SalesQuotationLine");

        entity.HasOne(d => d.SalesCategory).WithMany(p => p.SalesOrderLines)
        .HasForeignKey(d => d.SalesCategoryId)
        .HasConstraintName("FK_SalesOrderLine_SalesCategory");

        entity.HasOne(d => d.SalesOrder).WithMany(p => p.SalesOrderLines)
        .HasForeignKey(d => d.SalesOrderId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesOrderLine_SalesOrder");

        entity.HasOne(d => d.Unit).WithMany(p => p.SalesOrderLines)
        .HasForeignKey(d => d.UnitId)
        .HasConstraintName("FK_SalesOrderLine_Unit");
    }
}

internal sealed class SalesOrderLineStatusConfiguration : IEntityTypeConfiguration<SalesOrderLineStatus>
{
    public void Configure(EntityTypeBuilder<SalesOrderLineStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesOrderLineStatus");

        entity.HasIndex(e => e.StatusId, "UC_SalesOrderLineStatus_StatusId").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Name).HasMaxLength(50);
        entity.Property(e => e.StatusId)
        .HasMaxLength(10)
        .IsUnicode(false);

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesOrderLineStatusCreatedByNavigations)
        .HasForeignKey(d => d.CreatedBy)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesOrderLineStatus_CreatedBy");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesOrderLineStatusModifiedByNavigations)
        .HasForeignKey(d => d.ModifiedBy)
        .HasConstraintName("FK_SalesOrderLineStatus_ModifiedBy");
    }
}

internal sealed class SalesOrderStatusConfiguration : IEntityTypeConfiguration<SalesOrderStatus>
{
    public void Configure(EntityTypeBuilder<SalesOrderStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesOrderStatus");

        entity.HasIndex(e => e.StatusCode, "UQ_SalesOrderStatus_StatusCode").IsUnique();

        entity.HasIndex(e => e.StatusId, "UQ_SalesOrderStatus_StatusId").IsUnique();

        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.StatusCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.StatusName).HasMaxLength(50);
    }
}

internal sealed class SalesQuotationLineConfiguration : IEntityTypeConfiguration<SalesQuotationLine>
{
    public void Configure(EntityTypeBuilder<SalesQuotationLine> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesQuotationLine");

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationLine_Company");

        entity.HasIndex(e => e.ItemId, "IX_SalesQuotationLine_ItemId");

        entity.HasIndex(e => e.QuotationId, "IX_SalesQuotationLine_QuotationId");

        entity.HasIndex(e => e.UnitId, "IX_SalesQuotationLine_UnitId");

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.LineAmount).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.LineDiscountAmount)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(5, 2)");
        entity.Property(e => e.LineDiscountPercent)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(5, 2)");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.RequestedDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.SalesPrice).HasColumnType("numeric(18, 6)");
        entity.Property(e => e.SalesQty).HasColumnType("numeric(18, 6)");

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesQuotationLineCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

        entity.HasOne(d => d.Item).WithMany(p => p.SalesQuotationLines)
        .HasForeignKey(d => new { d.DataAreaId, d.ItemId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesQuotationLine_InventTable");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesQuotationLineModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);

        entity.HasOne(d => d.Quotation).WithMany(p => p.SalesQuotationLines)
        .HasForeignKey(d => new { d.DataAreaId, d.QuotationId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .HasConstraintName("FK_SalesQuotationLine_SalesQuotation");

        entity.HasOne(d => d.Unit).WithMany(p => p.SalesQuotationLines)
        .HasForeignKey(d => d.UnitId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesQuotationLine_UnitTable");
    }
}

internal sealed class SalesQuotationStatusConfiguration : IEntityTypeConfiguration<SalesQuotationStatus>
{
    public void Configure(EntityTypeBuilder<SalesQuotationStatus> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesQuotationStatus");

        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.StatusCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.StatusName).HasMaxLength(50);
    }
}

internal sealed class SalesQuotationTableConfiguration : IEntityTypeConfiguration<SalesQuotationTable>
{
    public void Configure(EntityTypeBuilder<SalesQuotationTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("SalesQuotationTable");

        entity.Property(e => e.DataAreaId).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.DataAreaId).HasPrincipalKey(c => c.DataAreaId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationTable_Company");
        entity.Property(e => e.Version).IsRowVersion(); // PostgreSQL xmin
        entity.HasAlternateKey(e => new { e.DataAreaId, e.RecId }).HasName("AK_SalesQuotationTable_DataAreaId_RecId");
        // US-012: kopia do nowej oferty wskazuje źródło w tej samej spółce; źródło nie może zostać usunięte.
        entity.HasIndex(e => new { e.DataAreaId, e.CopiedFromQuotationRecId }, "IX_SalesQuotationTable_CopiedFrom");
        entity.HasOne<SalesQuotationTable>().WithMany().HasForeignKey(e => new { e.DataAreaId, e.CopiedFromQuotationRecId })
            .HasPrincipalKey(e => new { e.DataAreaId, e.RecId }).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationTable_CopiedFrom");

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.QuotationDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.QuotationId)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.ValidUntilDate).HasColumnType("timestamp with time zone");

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesQuotationTableCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.SalesQuotationTables)
        .HasForeignKey(d => d.CurrencyCode)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesQuotationTable_CurrencyTable");

        entity.HasOne(d => d.Cust).WithMany(p => p.SalesQuotationTables)
        .HasForeignKey(d => new { d.DataAreaId, d.CustId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesQuotationTable_CustTable");

        entity.HasOne(d => d.DeliveryTerms).WithMany(p => p.SalesQuotationTables)
        .HasForeignKey(d => d.DeliveryTermsId)
        .HasConstraintName("FK_SalesQuotationTable_DeliveryTerms");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesQuotationTableModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);

        entity.HasOne(d => d.PaymentTermsNavigation).WithMany(p => p.SalesQuotationTables)
        .HasForeignKey(d => d.PaymentTerms)
        .HasConstraintName("FK_SalesQuotationTable_PaymentTermsTable");

        // Szansa oferty jest z tej samej spółki (TSK-017); zgodność klienta sprawdza serwer przy powiązaniu i zmianie klienta.
        entity.HasOne<CrmOpportunityTable>().WithMany()
            .HasForeignKey(d => new { d.DataAreaId, d.OpportunityId })
            .HasPrincipalKey(o => new { o.DataAreaId, o.RecId })
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesQuotationTable_Opportunity");

        entity.HasOne(d => d.Project).WithMany(p => p.SalesQuotationTables)
        .HasForeignKey(d => new { d.DataAreaId, d.ProjectId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .HasConstraintName("FK_SalesQuotationTable_ProjTable");

        // US-006: zamówienie oferty z tej samej spółki (złożony FK do AK_SalesOrder_DataAreaId_RecId).
        entity.HasOne(d => d.SalesOrder).WithMany(p => p.SalesQuotationTables)
        .HasForeignKey(d => new { d.DataAreaId, d.SalesOrderId })
        .HasPrincipalKey(p => new { p.DataAreaId, p.RecId })
        .OnDelete(DeleteBehavior.Restrict)
        .HasConstraintName("FK_SalesQuotationTable_SalesOrder");

        entity.HasOne(d => d.SalesQuotationStatusNavigation).WithMany(p => p.SalesQuotationTables)
        .HasForeignKey(d => d.SalesQuotationStatus)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_SalesQuotationTable_SalesQuotationStatus");
        /*
        modelBuilder.Entity<SalesQuotationTable>()
        .HasOne(s => s.CreatedByNavigation)
        .WithMany()
        .HasForeignKey(s => s.CreatedBy)
        .OnDelete(DeleteBehavior.ClientSetNull);

        modelBuilder.Entity<SalesQuotationTable>()
        .HasOne(s => s.ModifiedByNavigation)
        .WithMany()
        .HasForeignKey(s => s.ModifiedBy)
        .OnDelete(DeleteBehavior.ClientSetNull);
        */
        entity
        .HasOne(s => s.CreatedByNavigation)
        .WithMany()
        .HasForeignKey(s => s.CreatedBy)
        .OnDelete(DeleteBehavior.ClientSetNull);
        entity
        .HasOne(s => s.ModifiedByNavigation)
        .WithMany()
        .HasForeignKey(s => s.ModifiedBy)
        .OnDelete(DeleteBehavior.ClientSetNull);
        entity.Ignore(e => e.CreatedByNavigation);
        entity.Ignore(e => e.ModifiedByNavigation);
    }
}

internal sealed class ShippingMethodTableConfiguration : IEntityTypeConfiguration<ShippingMethodTable>
{
    public void Configure(EntityTypeBuilder<ShippingMethodTable> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__Shipping__360414DFF21CD04D");

        entity.ToTable("ShippingMethodTable");

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Name).HasMaxLength(100);

        entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.ShippingMethodTableCreatedByNavigations)
        .HasForeignKey(d => d.CreatedBy)
        .HasConstraintName("FK_ShippingMethodTable_CreatedBy");

        entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.ShippingMethodTableModifiedByNavigations)
        .HasForeignKey(d => d.ModifiedBy)
        .HasConstraintName("FK_ShippingMethodTable_ModifiedBy");
    }
}

internal sealed class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.Property(e => e.Category).HasMaxLength(50);
        entity.Property(e => e.Description).HasMaxLength(255);
        entity.Property(e => e.SkillCode).HasMaxLength(20);
        entity.Property(e => e.SkillName).HasMaxLength(100);
    }
}

internal sealed class TaxComplianceConfiguration : IEntityTypeConfiguration<TaxCompliance>
{
    public void Configure(EntityTypeBuilder<TaxCompliance> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("TaxCompliance");

        entity.HasIndex(e => e.ComplianceCode, "UQ_TaxCompliance_Code").IsUnique();

        entity.Property(e => e.ComplianceCode)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.ComplianceName).HasMaxLength(100);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(500);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.IsEu).HasColumnName("IsEU");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TaxRate).HasColumnType("numeric(5, 2)");
    }
}

internal sealed class TaxGroupConfiguration : IEntityTypeConfiguration<TaxGroup>
{
    public void Configure(EntityTypeBuilder<TaxGroup> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("TaxGroup");

        entity.HasIndex(e => e.IsActive, "IX_TaxGroup_Active");

        entity.HasIndex(e => e.TaxGroupCode, "IX_TaxGroup_Code");

        entity.HasIndex(e => e.TaxGroupCode, "UQ_TaxGroup_Code").IsUnique();

        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(500);
        entity.Property(e => e.Glaccount)
        .HasMaxLength(20)
        .IsUnicode(false)
        .HasColumnName("GLAccount");
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.IsEu).HasColumnName("IsEU");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.TaxGroupCode)
        .HasMaxLength(20)
        .IsUnicode(false);
        entity.Property(e => e.TaxGroupName).HasMaxLength(100);
        entity.Property(e => e.TaxRate).HasColumnType("numeric(5, 2)");
        entity.Property(e => e.TaxType)
        .HasMaxLength(30)
        .IsUnicode(false);
    }
}

internal sealed class TaxGroupDetailConfiguration : IEntityTypeConfiguration<TaxGroupDetail>
{
    public void Configure(EntityTypeBuilder<TaxGroupDetail> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("TaxGroupDetail");

        entity.HasIndex(e => e.TaxGroupId, "IX_TaxGroupDetail_TaxGroup");

        entity.HasIndex(e => new { e.ValidFrom, e.ValidTo }, "IX_TaxGroupDetail_Validity");

        entity.Property(e => e.CountryCode)
        .HasMaxLength(3)
        .IsUnicode(false);
        entity.Property(e => e.CreatedDateTime)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.ItemCategory)
        .HasMaxLength(30)
        .IsUnicode(false);
        entity.Property(e => e.RegionCode)
        .HasMaxLength(10)
        .IsUnicode(false);
        entity.Property(e => e.TaxRate).HasColumnType("numeric(5, 2)");

        entity.HasOne(d => d.TaxGroup).WithMany(p => p.TaxGroupDetails)
        .HasForeignKey(d => d.TaxGroupId)
        .HasConstraintName("FK_TaxGroupDetail_TaxGroup");
    }
}

internal sealed class UnitTableConfiguration : IEntityTypeConfiguration<UnitTable>
{
    public void Configure(EntityTypeBuilder<UnitTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("UnitTable");

        entity.Property(e => e.CreatedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ModifiedDateTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.UnitId).HasMaxLength(50);
        entity.Property(e => e.UnitName).HasMaxLength(50);
    }
}

internal sealed class VendTableConfiguration : IEntityTypeConfiguration<VendTable>
{
    public void Configure(EntityTypeBuilder<VendTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("VendTable");

        entity.Property(e => e.City).HasMaxLength(50);
        entity.Property(e => e.Nip)
        .HasMaxLength(20)
        .HasColumnName("NIP");
        entity.Property(e => e.Street).HasMaxLength(50);
        entity.Property(e => e.VendAlias).HasMaxLength(20);
        entity.Property(e => e.VendName).HasMaxLength(100);
        entity.Property(e => e.Zip)
        .HasMaxLength(10)
        .HasColumnName("ZIP");
    }
}

internal sealed class WmsInventLocationTableConfiguration : IEntityTypeConfiguration<WmsInventLocationTable>
{
    public void Configure(EntityTypeBuilder<WmsInventLocationTable> entity)
    {
        entity.HasKey(e => e.RecId);

        entity.ToTable("wmsInventLocationTable");

        entity.Property(e => e.Description).HasMaxLength(50);
        entity.Property(e => e.WmsLocationId)
        .HasMaxLength(50)
        .HasColumnName("wmsLocationId");
        entity.Property(e => e.WmsLocationName)
        .HasMaxLength(50)
        .HasColumnName("wmsLocationName");
    }
}

internal sealed class WorkCardConfiguration : IEntityTypeConfiguration<WorkCard>
{
    public void Configure(EntityTypeBuilder<WorkCard> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCard__B00EF5F5DDB07368");

        entity.ToTable("WorkCard");

        entity.Property(e => e.ActualEnd).HasColumnType("timestamp with time zone");
        entity.Property(e => e.ActualStart).HasColumnType("timestamp with time zone");
        entity.Property(e => e.CreatedDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.LastUpdated).HasColumnType("timestamp with time zone");
        entity.Property(e => e.PlannedEnd).HasColumnType("timestamp with time zone");
        entity.Property(e => e.PlannedStart).HasColumnType("timestamp with time zone");
        entity.Property(e => e.QtyCompleted)
        .HasDefaultValue(0m)
        .HasColumnType("numeric(18, 3)");
        entity.Property(e => e.QtyPlanned).HasColumnType("numeric(18, 3)");
        entity.Property(e => e.Status).HasDefaultValue(1);
        entity.Property(e => e.WorkCardId).HasMaxLength(20);

        entity.HasOne(d => d.ProdOrder).WithMany(p => p.WorkCards)
        .HasForeignKey(d => d.ProdOrderId)
        .HasConstraintName("FK_WorkCard_ProdOrder");

        entity.HasOne(d => d.ProdOrderLine).WithMany(p => p.WorkCards)
        .HasForeignKey(d => d.ProdOrderLineId)
        .HasConstraintName("FK_WorkCard_ProdOrderLine");

        entity.HasOne(d => d.WorkCenter).WithMany(p => p.WorkCards)
        .HasForeignKey(d => d.WorkCenterId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCard_WorkCenter");
    }
}

internal sealed class WorkCardDowntimeConfiguration : IEntityTypeConfiguration<WorkCardDowntime>
{
    public void Configure(EntityTypeBuilder<WorkCardDowntime> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCard__1887C0146C4F1789");

        entity.ToTable("WorkCardDowntime");

        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.EndTime).HasColumnType("timestamp with time zone");
        entity.Property(e => e.IsPlanned).HasDefaultValue(false);
        entity.Property(e => e.StartTime).HasColumnType("timestamp with time zone");

        entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardDowntimes)
        .HasForeignKey(d => d.WorkCardId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCardDowntime_WorkCard");
    }
}

internal sealed class WorkCardMaterialUsageConfiguration : IEntityTypeConfiguration<WorkCardMaterialUsage>
{
    public void Configure(EntityTypeBuilder<WorkCardMaterialUsage> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF90875746");

        entity.ToTable("WorkCardMaterialUsage");

        entity.Property(e => e.BatchNumber).HasMaxLength(50);
        entity.Property(e => e.Confirmed).HasDefaultValue(false);
        entity.Property(e => e.QtyUsed).HasColumnType("numeric(18, 3)");

        entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardMaterialUsages)
        .HasForeignKey(d => d.WorkCardId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCardMaterialUsage_WorkCard");
    }
}

internal sealed class WorkCardOperationConfiguration : IEntityTypeConfiguration<WorkCardOperation>
{
    public void Configure(EntityTypeBuilder<WorkCardOperation> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF78266E14");

        entity.ToTable("WorkCardOperation");

        entity.Property(e => e.ActualTime).HasColumnType("numeric(10, 2)");
        entity.Property(e => e.CompletionDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.Description).HasMaxLength(200);
        entity.Property(e => e.StandardTime).HasColumnType("numeric(10, 2)");

        entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardOperations)
        .HasForeignKey(d => d.WorkCardId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCardOperation_WorkCard");
    }
}

internal sealed class WorkCardQualityCheckConfiguration : IEntityTypeConfiguration<WorkCardQualityCheck>
{
    public void Configure(EntityTypeBuilder<WorkCardQualityCheck> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF00904AEB");

        entity.ToTable("WorkCardQualityCheck");

        entity.Property(e => e.CheckDate).HasColumnType("timestamp with time zone");
        entity.Property(e => e.DocumentReference).HasMaxLength(50);

        entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardQualityChecks)
        .HasForeignKey(d => d.WorkCardId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCardQualityCheck_WorkCard");
    }
}

internal sealed class WorkCardStatusHistoryConfiguration : IEntityTypeConfiguration<WorkCardStatusHistory>
{
    public void Configure(EntityTypeBuilder<WorkCardStatusHistory> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF0650E3B8");

        entity.ToTable("WorkCardStatusHistory");

        entity.Property(e => e.ChangeDate)
        .HasDefaultValueSql("CURRENT_TIMESTAMP")
        .HasColumnType("timestamp with time zone");
        entity.Property(e => e.Comments).HasMaxLength(200);

        entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardStatusHistories)
        .HasForeignKey(d => d.WorkCardId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCardStatusHistory_WorkCard");
    }
}

internal sealed class WorkCenterConfiguration : IEntityTypeConfiguration<WorkCenter>
{
    public void Configure(EntityTypeBuilder<WorkCenter> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF560D5F76");

        entity.ToTable("WorkCenter", tb => tb.HasComment("Główne centra robocze"));

        entity.HasIndex(e => e.Code, "UQ__WorkCent__A25C5AA76DBBABF4").IsUnique();

        entity.Property(e => e.CapacityPerHour).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.Code).HasMaxLength(20);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Name).HasMaxLength(100);
    }
}

internal sealed class WorkCenterCalendarConfiguration : IEntityTypeConfiguration<WorkCenterCalendar>
{
    public void Configure(EntityTypeBuilder<WorkCenterCalendar> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF182CE222");

        entity.ToTable("WorkCenterCalendar");

        entity.Property(e => e.IsWorkingDay).HasDefaultValue(true);

        entity.HasOne(d => d.WorkCenter).WithMany(p => p.WorkCenterCalendars)
        .HasForeignKey(d => d.WorkCenterId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCenterCalendar_WorkCenter");
    }
}

internal sealed class WorkCenterCapabilityConfiguration : IEntityTypeConfiguration<WorkCenterCapability>
{
    public void Configure(EntityTypeBuilder<WorkCenterCapability> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF222E58E8");

        entity.ToTable("WorkCenterCapability");

        entity.Property(e => e.EfficiencyFactor)
        .HasDefaultValueSql("1.00")
        .HasColumnType("numeric(5, 2)");
        entity.Property(e => e.SetupTime).HasColumnType("numeric(10, 2)");

        entity.HasOne(d => d.WorkCenter).WithMany(p => p.WorkCenterCapabilities)
        .HasForeignKey(d => d.WorkCenterId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCenterCapability_WorkCenter");
    }
}

internal sealed class WorkCenterGroupConfiguration : IEntityTypeConfiguration<WorkCenterGroup>
{
    public void Configure(EntityTypeBuilder<WorkCenterGroup> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF9D352EC7");

        entity.ToTable("WorkCenterGroup");

        entity.Property(e => e.Name).HasMaxLength(50);
    }
}

internal sealed class WorkCenterResourceConfiguration : IEntityTypeConfiguration<WorkCenterResource>
{
    public void Configure(EntityTypeBuilder<WorkCenterResource> entity)
    {
        entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414FF6F40A875");

        entity.ToTable("WorkCenterResource");

        entity.Property(e => e.Capacity).HasColumnType("numeric(18, 2)");
        entity.Property(e => e.Description).HasMaxLength(100);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.ResourceCode).HasMaxLength(30);

        entity.HasOne(d => d.WorkCenter).WithMany(p => p.WorkCenterResources)
        .HasForeignKey(d => d.WorkCenterId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_WorkCenterResource_WorkCenter");
    }
}

