using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Gr8B.Infrastructure.Extensions;

namespace Gr8B.Models;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AspNetRole> AspNetRoles { get; set; }

    public virtual DbSet<AspNetRoleClaim> AspNetRoleClaims { get; set; }

    public virtual DbSet<AspNetUser> AspNetUsers { get; set; }

    public virtual DbSet<AspNetUserClaim> AspNetUserClaims { get; set; }

    public virtual DbSet<AspNetUserLogin> AspNetUserLogins { get; set; }

    public virtual DbSet<AspNetUserToken> AspNetUserTokens { get; set; }

    public virtual DbSet<AttachmentCategory> AttachmentCategories { get; set; }

    public virtual DbSet<AttachmentFileType> AttachmentFileTypes { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<BillOfMaterial> BillOfMaterials { get; set; }

    public virtual DbSet<Bomline> Bomlines { get; set; }

    public virtual DbSet<CompanyConfiguration> CompanyConfigurations { get; set; }

    public virtual DbSet<CompanyInfo> CompanyInfos { get; set; }

    public virtual DbSet<ContractTypeDictionary> ContractTypeDictionaries { get; set; }

    public virtual DbSet<CountryTable> CountryTables { get; set; }

    public virtual DbSet<CrmActivityTable> CrmActivityTables { get; set; }

    public virtual DbSet<CrmActivityTypeTable> CrmActivityTypeTables { get; set; }

    public virtual DbSet<CrmContactPerson> CrmContactPeople { get; set; }

    public virtual DbSet<CrmDepartmentTable> CrmDepartmentTables { get; set; }

    public virtual DbSet<CrmLeadStatusTable> CrmLeadStatusTables { get; set; }

    public virtual DbSet<CrmLeadTable> CrmLeadTables { get; set; }

    public virtual DbSet<CrmOpportunityStageTable> CrmOpportunityStageTables { get; set; }

    public virtual DbSet<CrmOpportunityStatusTable> CrmOpportunityStatusTables { get; set; }

    public virtual DbSet<CrmOpportunityTable> CrmOpportunityTables { get; set; }

    public virtual DbSet<CrmPositionTable> CrmPositionTables { get; set; }

    public virtual DbSet<CurrencyTable> CurrencyTables { get; set; }

    public virtual DbSet<CustTable> CustTables { get; set; }

    public virtual DbSet<CustomerTypeTable> CustomerTypeTables { get; set; }

    public virtual DbSet<DeliveryTerm> DeliveryTerms { get; set; }

    public virtual DbSet<DocumentType> DocumentTypes { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<EmployeeContract> EmployeeContracts { get; set; }

    public virtual DbSet<EmployeeSkill> EmployeeSkills { get; set; }

    public virtual DbSet<InventBatchTable> InventBatchTables { get; set; }

    public virtual DbSet<InventDimTable> InventDimTables { get; set; }

    public virtual DbSet<InventGroupTable> InventGroupTables { get; set; }

    public virtual DbSet<InventLocationTable> InventLocationTables { get; set; }

    public virtual DbSet<InventPalletTable> InventPalletTables { get; set; }

    public virtual DbSet<InventSerialTable> InventSerialTables { get; set; }

    public virtual DbSet<InventSiteTable> InventSiteTables { get; set; }

    public virtual DbSet<InventTable> InventTables { get; set; }


    public virtual DbSet<InventTypeTable> InventTypeTables { get; set; }

    public virtual DbSet<InvoiceAttachment> InvoiceAttachments { get; set; }

    public virtual DbSet<InvoiceLineStatus> InvoiceLineStatuses { get; set; }

    public virtual DbSet<InvoiceLineType> InvoiceLineTypes { get; set; }

    public virtual DbSet<InvoicePaymentSchedule> InvoicePaymentSchedules { get; set; }

    public virtual DbSet<InvoiceStatus> InvoiceStatuses { get; set; }

    public virtual DbSet<InvoiceType> InvoiceTypes { get; set; }

    public virtual DbSet<Location> Locations { get; set; }

    public virtual DbSet<Log> Logs { get; set; }

    public virtual DbSet<MenuItem> MenuItems { get; set; }

    public virtual DbSet<NumberSequence> NumberSequences { get; set; }

    public virtual DbSet<NumberSequnce> NumberSequnces { get; set; }

    public virtual DbSet<OrderTypeTable> OrderTypeTables { get; set; }

    public virtual DbSet<PaymentMethod> PaymentMethods { get; set; }

    public virtual DbSet<PaymentScheduleStatus> PaymentScheduleStatuses { get; set; }

    public virtual DbSet<PaymentStatus> PaymentStatuses { get; set; }

    public virtual DbSet<PaymentTermsTable> PaymentTermsTables { get; set; }

    public virtual DbSet<PriorityLevel> PriorityLevels { get; set; }

    public virtual DbSet<ProdIssue> ProdIssues { get; set; }

    public virtual DbSet<ProdIssueLine> ProdIssueLines { get; set; }

    public virtual DbSet<ProdOrder> ProdOrders { get; set; }

    public virtual DbSet<ProdOrderComponent> ProdOrderComponents { get; set; }

    public virtual DbSet<ProdOrderLine> ProdOrderLines { get; set; }

    public virtual DbSet<ProdOrderView> ProdOrderViews { get; set; }

    public virtual DbSet<ProjActivity> ProjActivities { get; set; }

    public virtual DbSet<ProjGroup> ProjGroups { get; set; }

    public virtual DbSet<ProjTable> ProjTables { get; set; }

    public virtual DbSet<ProjType> ProjTypes { get; set; }

    public virtual DbSet<ProjectAttachment> ProjectAttachments { get; set; }

    public virtual DbSet<ProjectDocumentRelation> ProjectDocumentRelations { get; set; }

    public virtual DbSet<ProjectPhase> ProjectPhases { get; set; }

    public virtual DbSet<ProjectPrioryty> ProjectPrioryties { get; set; }

    public virtual DbSet<ProjectStatus> ProjectStatuses { get; set; }

    public virtual DbSet<ProjectTag> ProjectTags { get; set; }

    public virtual DbSet<ProjectTagLink> ProjectTagLinks { get; set; }

    public virtual DbSet<PurchOrder> PurchOrders { get; set; }

    public virtual DbSet<PurchOrderLine> PurchOrderLines { get; set; }

    public virtual DbSet<RiskLevel> RiskLevels { get; set; }

    public virtual DbSet<Route> Routes { get; set; }

    public virtual DbSet<RouteOperation> RouteOperations { get; set; }

    public virtual DbSet<SalesAgreementLine> SalesAgreementLines { get; set; }

    public virtual DbSet<SalesAgreementStatus> SalesAgreementStatuses { get; set; }

    public virtual DbSet<SalesAgreementTable> SalesAgreementTables { get; set; }

    public virtual DbSet<SalesCategory> SalesCategories { get; set; }

    public virtual DbSet<SalesGroup> SalesGroups { get; set; }

    public virtual DbSet<SalesInvoiceLine> SalesInvoiceLines { get; set; }

    public virtual DbSet<SalesInvoiceTable> SalesInvoiceTables { get; set; }

    public virtual DbSet<SalesOpportunity> SalesOpportunities { get; set; }

    public virtual DbSet<SalesOrder> SalesOrders { get; set; }

    public virtual DbSet<SalesOrderLine> SalesOrderLines { get; set; }

    public virtual DbSet<SalesOrderLineStatus> SalesOrderLineStatuses { get; set; }

    public virtual DbSet<SalesOrderStatus> SalesOrderStatuses { get; set; }

    public virtual DbSet<SalesQuotationLine> SalesQuotationLines { get; set; }

    public virtual DbSet<SalesQuotationStatus> SalesQuotationStatuses { get; set; }

    public virtual DbSet<SalesQuotationTable> SalesQuotationTables { get; set; }

    public virtual DbSet<ShippingMethodTable> ShippingMethodTables { get; set; }

    public virtual DbSet<Skill> Skills { get; set; }


    public virtual DbSet<TaxCompliance> TaxCompliances { get; set; }

    public virtual DbSet<TaxGroup> TaxGroups { get; set; }

    public virtual DbSet<TaxGroupDetail> TaxGroupDetails { get; set; }

    public virtual DbSet<UnitTable> UnitTables { get; set; }

    public virtual DbSet<VActiveTaxGroup> VActiveTaxGroups { get; set; }

    public virtual DbSet<VendTable> VendTables { get; set; }


    public virtual DbSet<WmsInventLocationTable> WmsInventLocationTables { get; set; }

    public virtual DbSet<WorkCard> WorkCards { get; set; }

    public virtual DbSet<WorkCardDowntime> WorkCardDowntimes { get; set; }

    public virtual DbSet<WorkCardMaterialUsage> WorkCardMaterialUsages { get; set; }

    public virtual DbSet<WorkCardOperation> WorkCardOperations { get; set; }

    public virtual DbSet<WorkCardQualityCheck> WorkCardQualityChecks { get; set; }

    public virtual DbSet<WorkCardStatusHistory> WorkCardStatusHistories { get; set; }

    public virtual DbSet<WorkCenter> WorkCenters { get; set; }

    public virtual DbSet<WorkCenterCalendar> WorkCenterCalendars { get; set; }

    public virtual DbSet<WorkCenterCapability> WorkCenterCapabilities { get; set; }

    public virtual DbSet<WorkCenterGroup> WorkCenterGroups { get; set; }

    public virtual DbSet<WorkCenterResource> WorkCenterResources { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=MPONE\\TOMGRAF;Database=gr8b;User Id=webista;Password=Mickiewicza25!#;Encrypt=False;TrustServerCertificate=True");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AspNetRole>(entity =>
        {
            entity.HasIndex(e => e.NormalizedName, "RoleNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedName] IS NOT NULL)");

            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.NormalizedName).HasMaxLength(256);
        });

        modelBuilder.Entity<AspNetRoleClaim>(entity =>
        {
            entity.Property(e => e.RoleId).HasMaxLength(450);

            entity.HasOne(d => d.Role).WithMany(p => p.AspNetRoleClaims).HasForeignKey(d => d.RoleId);
        });

        modelBuilder.Entity<AspNetUser>(entity =>
        {
            entity.HasIndex(e => e.NormalizedEmail, "EmailIndex");

            entity.HasIndex(e => e.NormalizedUserName, "UserNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedUserName] IS NOT NULL)");

            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRole",
                    r => r.HasOne<AspNetRole>().WithMany().HasForeignKey("RoleId"),
                    l => l.HasOne<AspNetUser>().WithMany().HasForeignKey("UserId"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("AspNetUserRoles");
                    });
        });

        modelBuilder.Entity<AspNetUserClaim>(entity =>
        {
            entity.Property(e => e.UserId).HasMaxLength(450);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserClaims).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserLogin>(entity =>
        {
            entity.HasKey(e => new { e.LoginProvider, e.ProviderKey });

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.ProviderKey).HasMaxLength(128);
            entity.Property(e => e.UserId).HasMaxLength(450);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserLogins).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserToken>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.LoginProvider, e.Name });

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.Name).HasMaxLength(128);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserTokens).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AttachmentCategory>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("AttachmentCategory");

            entity.HasIndex(e => e.CategoryCode, "UQ_AttachmentCategory_Code").IsUnique();

            entity.Property(e => e.CategoryCode)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CategoryName).HasMaxLength(100);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
        });

        modelBuilder.Entity<AttachmentFileType>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("AttachmentFileType");

            entity.HasIndex(e => e.TypeCode, "UQ_AttachmentFileType_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.FileExtension)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MaxAllowedSizeKb).HasColumnName("MaxAllowedSizeKB");
            entity.Property(e => e.MimeType)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TypeCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TypeName).HasMaxLength(50);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.HasIndex(e => e.ChangeDate, "IX_AuditLogs_ChangeDate").IsDescending();

            entity.HasIndex(e => e.ChangedBy, "IX_AuditLogs_ChangedBy");

            entity.HasIndex(e => new { e.EntityType, e.EntityId }, "IX_AuditLogs_Entity");

            entity.Property(e => e.ChangeDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ChangeDescription).HasMaxLength(500);
            entity.Property(e => e.ChangeType).HasMaxLength(20);
            entity.Property(e => e.ChangedByName).HasMaxLength(100);
            entity.Property(e => e.EntityType).HasMaxLength(50);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.UserAgent).HasMaxLength(255);
        });

        modelBuilder.Entity<BillOfMaterial>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__BillOfMa__360414DFEDF8F0C8");

            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Version).HasMaxLength(20);
        });

        modelBuilder.Entity<Bomline>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__BOMLine__360414DF69887798");

            entity.ToTable("BOMLine");

            entity.Property(e => e.Bomid).HasColumnName("BOMId");
            entity.Property(e => e.Qty).HasColumnType("decimal(18, 3)");
        });

        modelBuilder.Entity<CompanyConfiguration>(entity =>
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
        });

        modelBuilder.Entity<CompanyInfo>(entity =>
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
        });

        modelBuilder.Entity<ContractTypeDictionary>(entity =>
        {
            entity.HasKey(e => e.ContractTypeId).HasName("PK__Contract__68A61565CD7FCE4A");

            entity.ToTable("ContractTypeDictionary");

            entity.Property(e => e.ContractTypeId).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<CountryTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("CountryTable");

            entity.Property(e => e.CountryAlias).HasMaxLength(50);
            entity.Property(e => e.CountryName).HasMaxLength(50);
        });

        modelBuilder.Entity<CrmActivityTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmActiv__360414DFDE62AD2B");

            entity.ToTable("CrmActivityTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Subject).HasMaxLength(200);

            entity.HasOne(d => d.ActivityType).WithMany(p => p.CrmActivityTables)
                .HasForeignKey(d => d.ActivityTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CrmActivi__Activ__0CC5D56F");

            entity.HasOne(d => d.ContactPersonRec).WithMany(p => p.CrmActivityTables)
                .HasForeignKey(d => d.ContactPersonRecId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_CrmActivity_ContactPerson");

            entity.HasOne(d => d.Cust).WithMany(p => p.CrmActivityTables)
                .HasForeignKey(d => d.CustId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__CrmActivi__CustI__0BD1B136");

            entity.HasOne(d => d.Owner).WithMany(p => p.CrmActivityTables)
                .HasForeignKey(d => d.OwnerId)
                .HasConstraintName("FK__CrmActivi__Owner__0DB9F9A8");
        });
        //modelBuilder.Entity<CrmActivityTable>().Ignore(e => e.Owner);
        modelBuilder.Entity<CrmActivityTable>(entity =>
        {
            entity.HasKey(e => e.RecId); // 👈 to musi być jawnie ustawione
        });


        modelBuilder.Entity<CrmActivityTypeTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmActiv__360414DF83503487");

            entity.ToTable("CrmActivityTypeTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<CrmActivityTypeTable>(entity =>
        {
            entity.HasKey(e => e.RecId); // 👈 to musi być jawnie ustawione
        });

        modelBuilder.Entity<CrmContactPerson>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmConta__360414DF60657B69");

            entity.ToTable("CrmContactPerson");

            entity.HasIndex(e => e.CustAccount, "IX_CrmContactPerson_CustAccount");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.FirstName).HasMaxLength(100);
            entity.Property(e => e.FullName)
                .HasMaxLength(201)
                .HasComputedColumnSql("(([FirstName]+' ')+[LastName])", true);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LastName).HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(50);

            entity.HasOne(d => d.CustAccountNavigation).WithMany(p => p.CrmContactPeople)
                .HasForeignKey(d => d.CustAccount)
                .HasConstraintName("FK_CrmContactPerson_CustTable");

            entity.HasOne(d => d.DepartmentNavigation).WithMany(p => p.CrmContactPeople)
                .HasForeignKey(d => d.Department)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_CrmContactPerson_Department");

            entity.HasOne(d => d.PositionNavigation).WithMany(p => p.CrmContactPeople)
                .HasForeignKey(d => d.Position)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_CrmContactPerson_Position");
        });

        modelBuilder.Entity<CrmContactPerson>(entity =>
        {
            entity.HasKey(e => e.RecId); // 👈 to musi być jawnie ustawione
        });

        modelBuilder.Entity<CrmDepartmentTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmDepar__360414DF9F917AF8");

            entity.ToTable("CrmDepartmentTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DepartmentName).HasMaxLength(150);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<CrmLeadStatusTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmLeadS__360414DF83715132");

            entity.ToTable("CrmLeadStatusTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<CrmLeadTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmLeadT__360414DF2566486B");

            entity.ToTable("CrmLeadTable");

            entity.Property(e => e.ContactPerson).HasMaxLength(100);
            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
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
        });

        modelBuilder.Entity<CrmOpportunityStageTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmOppor__360414DF557E756D");

            entity.ToTable("CrmOpportunityStageTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<CrmOpportunityStatusTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmOppor__360414DF04FBE795");

            entity.ToTable("CrmOpportunityStatusTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<CrmOpportunityTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmOppor__360414DF9A0B288E");

            entity.ToTable("CrmOpportunityTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.EstRevenue).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.ContactPersonRec).WithMany(p => p.CrmOpportunityTables)
                .HasForeignKey(d => d.ContactPersonRecId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_CrmOpportunity_ContactPerson");

            entity.HasOne(d => d.Cust).WithMany(p => p.CrmOpportunityTables)
                .HasForeignKey(d => d.CustId)
                .HasConstraintName("FK__CrmOpport__CustI__249D5F00");

            entity.HasOne(d => d.Lead).WithMany(p => p.CrmOpportunityTables)
                .HasForeignKey(d => d.LeadId)
                .HasConstraintName("FK__CrmOpport__LeadI__25918339");

            entity.HasOne(d => d.Responsible).WithMany(p => p.CrmOpportunityTables)
                .HasForeignKey(d => d.ResponsibleId)
                .HasConstraintName("FK__CrmOpport__Respo__286DEFE4");

            entity.HasOne(d => d.Stage).WithMany(p => p.CrmOpportunityTables)
                .HasForeignKey(d => d.StageId)
                .HasConstraintName("FK__CrmOpport__Stage__2685A772");

            entity.HasOne(d => d.Status).WithMany(p => p.CrmOpportunityTables)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("FK__CrmOpport__Statu__2779CBAB");
        });

        modelBuilder.Entity<CrmPositionTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__CrmPosit__360414DF7224CFDA");

            entity.ToTable("CrmPositionTable");

            entity.Property(e => e.CreatedDateTime).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PositionName).HasMaxLength(150);
        });

        modelBuilder.Entity<CurrencyTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("CurrencyTable", tb => tb.HasTrigger("trg_UpdateModifiedDateTime"));

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.CurrencyCode).HasMaxLength(10);
            entity.Property(e => e.CurrencyName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
        });

        modelBuilder.Entity<CustTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("CustTable");

            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.CustAlias).HasMaxLength(20);
            entity.Property(e => e.CustName).HasMaxLength(100);
            entity.Property(e => e.CustomerTypeId).HasDefaultValue(1L);
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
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
        });



        modelBuilder.Entity<CustomerTypeTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__Customer__360414DFE7776BF8");

            entity.ToTable("CustomerTypeTable");

            entity.HasIndex(e => e.TypeCode, "UQ__Customer__3E1CDC7C10EA81A3").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TypeCode).HasMaxLength(50);
            entity.Property(e => e.TypeName).HasMaxLength(100);
        });

        modelBuilder.Entity<DeliveryTerm>(entity =>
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
        });

        modelBuilder.Entity<DocumentType>(entity =>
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
        });

        modelBuilder.Entity<Employee>(entity =>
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
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.EmployeeCode).HasMaxLength(20);
            entity.Property(e => e.FirstName).HasMaxLength(50);
            entity.Property(e => e.FullName)
                .HasMaxLength(102)
                .HasComputedColumnSql("((ltrim(rtrim([LastName]))+', ')+ltrim(rtrim([FirstName])))", false);
            entity.Property(e => e.Gender)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LastName).HasMaxLength(50);
            entity.Property(e => e.Mobile).HasMaxLength(20);
            entity.Property(e => e.ModifiedBy).HasMaxLength(50);
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime");
            entity.Property(e => e.Phone).HasMaxLength(20);

            entity.HasOne(d => d.Location).WithMany(p => p.Employees)
                .HasForeignKey(d => d.LocationId)
                .HasConstraintName("FK_Employees_Locations");


        });

        modelBuilder.Entity<Employee>().HasKey(e => e.RecId);


        modelBuilder.Entity<Employee>().Ignore(e => e.InvoiceAttachmentSignatureUsers);
        modelBuilder.Entity<Employee>().Ignore(e => e.InvoiceAttachmentUploadedByNavigations);
        modelBuilder.Entity<Employee>().Ignore(e => e.NumberSequenceCreatedByNavigations);
        modelBuilder.Entity<Employee>().Ignore(e => e.NumberSequenceModifiedByNavigations);
        modelBuilder.Entity<Employee>().Ignore(e => e.PaymentTermsTableCreatedByNavigations);
        modelBuilder.Entity<Employee>().Ignore(e => e.PaymentTermsTableModifiedByNavigations);
        modelBuilder.Entity<Employee>().Ignore(e => e.SalesOrderCreatedUserNavigations);
        modelBuilder.Entity<Employee>().Ignore(e => e.SalesOrderModifiedByNavigations);
        modelBuilder.Entity<Employee>().Ignore(e => e.CreatedBy);
        modelBuilder.Entity<Employee>().Ignore(e => e.ModifiedBy);



        modelBuilder.Entity<EmployeeContract>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.Property(e => e.ContractNumber).HasMaxLength(50);
            entity.Property(e => e.Currency).HasMaxLength(3);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Salary).HasColumnType("decimal(19, 4)");
            entity.Property(e => e.WorkingHours).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Employee).WithMany(p => p.EmployeeContracts)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EmployeeContracts_Employees");
        });

        modelBuilder.Entity<EmployeeSkill>(entity =>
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
        });

        modelBuilder.Entity<InventBatchTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InventBatchTable");

            entity.Property(e => e.BatchId).HasMaxLength(50);
            entity.Property(e => e.BatchName).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(50);
        });

        modelBuilder.Entity<InventDimTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK_InventoryDim");

            entity.ToTable("InventDimTable");

            entity.Property(e => e.WmslocationId).HasColumnName("WMSLocationId");
        });

        modelBuilder.Entity<InventGroupTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InventGroupTable");

            entity.Property(e => e.CreatedDateTime).HasColumnType("datetime");
            entity.Property(e => e.InventGroupAlias).HasMaxLength(50);
            entity.Property(e => e.InventGroupName).HasMaxLength(50);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
        });

        modelBuilder.Entity<InventLocationTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InventLocationTable");

            entity.Property(e => e.Description).HasMaxLength(50);
            entity.Property(e => e.LocationId).HasMaxLength(50);
            entity.Property(e => e.LocationName).HasMaxLength(50);
        });

        modelBuilder.Entity<InventPalletTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InventPalletTable");

            entity.Property(e => e.Description).HasMaxLength(50);
            entity.Property(e => e.PalletId).HasMaxLength(50);
            entity.Property(e => e.PalletName).HasMaxLength(50);
        });

        modelBuilder.Entity<InventSerialTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InventSerialTable");

            entity.Property(e => e.Description).HasMaxLength(50);
            entity.Property(e => e.SerialId).HasMaxLength(50);
            entity.Property(e => e.SerialName).HasMaxLength(50);
        });

        modelBuilder.Entity<InventSiteTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InventSiteTable");

            entity.Property(e => e.Description).HasMaxLength(50);
            entity.Property(e => e.SiteId).HasMaxLength(50);
            entity.Property(e => e.SiteName).HasMaxLength(50);
        });

        modelBuilder.Entity<InventTable>(entity =>
        {
            entity.HasKey(e => e.RecId)
                .HasName("PK_ProductTable")
                .IsClustered(false);

            entity.ToTable("InventTable");

            entity.HasIndex(e => e.CurrencyId, "IDX_InventTable_Currency");

            entity.HasIndex(e => e.CurrencyId, "IDX_InventTable_CurrencyId");

            entity.HasIndex(e => e.InventGroupId, "IDX_InventTable_InventGroupId");

            entity.HasIndex(e => e.ItemId, "IDX_InventTable_ItemId");

            entity.HasIndex(e => e.VendorId, "IDX_InventTable_VendorId");

            entity.HasIndex(e => e.RecId, "PK_InventTable")
                .IsUnique()
                .IsClustered();

            entity.HasIndex(e => e.ItemId, "UQ_ItemId").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.CurrencyId).HasDefaultValue(11L);
            entity.Property(e => e.Ean)
                .HasMaxLength(50)
                .HasColumnName("EAN");
            entity.Property(e => e.InventTypeId).HasDefaultValue(1L);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ItemId).HasMaxLength(50);
            entity.Property(e => e.ItemName).HasMaxLength(255);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.Price).HasColumnType("money");

            entity.HasOne(d => d.InventType).WithMany(p => p.InventTables)
                .HasForeignKey(d => d.InventTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InventTable_InventType");
        });

        modelBuilder.Entity<InventTypeTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__InventTy__360414DF756882CE");

            entity.ToTable("InventTypeTable", tb => tb.HasTrigger("trg_UpdateInventTypeModifiedDateTime"));

            entity.HasIndex(e => e.TypeCode, "UQ__InventTy__3E1CDC7C5BF44B7F").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TypeCode).HasMaxLength(50);
            entity.Property(e => e.TypeName).HasMaxLength(100);
        });

        modelBuilder.Entity<InvoiceAttachment>(entity =>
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
            entity.Property(e => e.ModifiedOn).HasColumnType("datetime");
            entity.Property(e => e.SignatureDate).HasColumnType("datetime");
            entity.Property(e => e.StoragePath).HasMaxLength(500);
            entity.Property(e => e.StorageSystem)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UploadedOn)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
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
        });

        modelBuilder.Entity<InvoiceLineStatus>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InvoiceLineStatus");

            entity.HasIndex(e => e.StatusCode, "UQ_InvoiceLineStatus_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.StatusName).HasMaxLength(50);
        });

        modelBuilder.Entity<InvoiceLineType>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InvoiceLineType");

            entity.HasIndex(e => e.TypeCode, "UQ_InvoiceLineType_Code").IsUnique();

            entity.Property(e => e.AccountingCategory)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsDiscountAllowed).HasDefaultValue(true);
            entity.Property(e => e.IsTaxable).HasDefaultValue(true);
            entity.Property(e => e.TypeCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TypeName).HasMaxLength(50);
        });

        modelBuilder.Entity<InvoicePaymentSchedule>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InvoicePaymentSchedule", tb => tb.HasTrigger("tr_InvoicePaymentSchedule_SetDefaultStatus"));

            entity.HasIndex(e => e.DueDate, "IX_InvoicePaymentSchedule_DueDate");

            entity.HasIndex(e => e.InvoiceId, "IX_InvoicePaymentSchedule_InvoiceId");

            entity.HasIndex(e => e.StatusId, "IX_InvoicePaymentSchedule_Status");

            entity.Property(e => e.ActualAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.BankTransactionRef)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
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
        });

        modelBuilder.Entity<InvoiceStatus>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InvoiceStatus");

            entity.HasIndex(e => e.StatusCode, "UQ_InvoiceStatus_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.StatusName).HasMaxLength(50);
        });

        modelBuilder.Entity<InvoiceType>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("InvoiceType");

            entity.HasIndex(e => e.TypeCode, "UQ_InvoiceType_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TypeCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TypeName).HasMaxLength(50);
        });

        modelBuilder.Entity<Location>(entity =>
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
        });

        modelBuilder.Entity<Log>(entity =>
        {
            entity.HasKey(e => e.LogId).HasName("pk_logs");

            entity.Property(e => e.AdditionalInfo).IsUnicode(false);
            entity.Property(e => e.CallSite).IsUnicode(false);
            entity.Property(e => e.InnerException).IsUnicode(false);
            entity.Property(e => e.Level).IsUnicode(false);
            entity.Property(e => e.LoggedOnDate)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Message).IsUnicode(false);
            entity.Property(e => e.StackTrace).IsUnicode(false);
            entity.Property(e => e.Type).IsUnicode(false);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasIndex(e => e.IsActive, "IX_MenuItems_IsActive");

            entity.HasIndex(e => e.OrderPosition, "IX_MenuItems_Order");

            entity.HasIndex(e => e.ParentId, "IX_MenuItems_ParentId");

            entity.Property(e => e.CollapseTarget).HasMaxLength(50);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("(getdate())");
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
        });

        modelBuilder.Entity<NumberSequence>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__NumberSe__360414DF53227BF2");

            entity.ToTable("NumberSequence");

            entity.Property(e => e.Code).HasMaxLength(20);
            entity.Property(e => e.CompanyId).HasMaxLength(10);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Format).HasMaxLength(100);
            entity.Property(e => e.LastReset)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            /*
            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.NumberSequenceCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK_NumberSequence_CreatedBy");

            entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.NumberSequenceModifiedByNavigations)
                .HasForeignKey(d => d.ModifiedBy)
                .HasConstraintName("FK_NumberSequence_ModifiedBy");
            */
        });

        modelBuilder.Entity<NumberSequnce>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK_Numbers");

            entity.Property(e => e.FieldName).HasMaxLength(30);
            entity.Property(e => e.NumsCount).HasMaxLength(10);
            entity.Property(e => e.Pre).HasMaxLength(10);
            entity.Property(e => e.Suff).HasMaxLength(10);
            entity.Property(e => e.TableName).HasMaxLength(30);
        });

        modelBuilder.Entity<OrderTypeTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__OrderTyp__360414DF95D97C94");

            entity.ToTable("OrderTypeTable");

            entity.HasIndex(e => e.TypeCode, "UQ__OrderTyp__3E1CDC7C735BFDA7").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TypeCode).HasMaxLength(50);
            entity.Property(e => e.TypeName).HasMaxLength(100);
        });

        modelBuilder.Entity<PaymentMethod>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("PaymentMethod");

            entity.HasIndex(e => e.MethodCode, "UQ_PaymentMethod_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MethodCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.MethodName).HasMaxLength(50);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
        });

        modelBuilder.Entity<PaymentScheduleStatus>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("PaymentScheduleStatus");

            entity.HasIndex(e => e.StatusCode, "UQ_PaymentScheduleStatus_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.StatusName).HasMaxLength(50);
        });

        modelBuilder.Entity<PaymentStatus>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("PaymentStatus");

            entity.HasIndex(e => e.StatusCode, "UQ_PaymentStatus_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.StatusName).HasMaxLength(50);
        });

        modelBuilder.Entity<PaymentTermsTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__PaymentT__360414DF166FE4BC");

            entity.ToTable("PaymentTermsTable");

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(100);

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.PaymentTermsTableCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK_PaymentTermsTable_CreatedBy");

            entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.PaymentTermsTableModifiedByNavigations)
                .HasForeignKey(d => d.ModifiedBy)
                .HasConstraintName("FK_PaymentTermsTable_ModifiedBy");
        });

        modelBuilder.Entity<PriorityLevel>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__Priority__360414DF99C68520");

            entity.ToTable("PriorityLevel");

            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<ProdIssue>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProdIssu__360414DF313A3493");

            entity.ToTable("ProdIssue");

            entity.Property(e => e.IssueDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ProdOrderId).HasMaxLength(20);
            entity.Property(e => e.Status).HasDefaultValue(1);
        });

        modelBuilder.Entity<ProdIssueLine>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProdIssu__360414DFF3CC43F7");

            entity.ToTable("ProdIssueLine");

            entity.Property(e => e.Qty).HasColumnType("decimal(18, 3)");
        });

        modelBuilder.Entity<ProdOrder>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProdOrde__33C3ADBF63BBE0BF");

            entity.ToTable("ProdOrder");

            entity.Property(e => e.CompletionPercent).HasDefaultValue(0.0);
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(100);
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime");
            entity.Property(e => e.ProdOrderId).HasMaxLength(20);
            entity.Property(e => e.Qty).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.StartDate).HasColumnType("datetime");
        });

        modelBuilder.Entity<ProdOrderComponent>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProdOrde__360414DFD3E2D287");

            entity.ToTable("ProdOrderComponent");

            entity.Property(e => e.ProdOrderId).HasMaxLength(20);
            entity.Property(e => e.QtyIssued)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 3)");
            entity.Property(e => e.QtyRequired).HasColumnType("decimal(18, 3)");
        });

        modelBuilder.Entity<ProdOrderLine>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProdOrde__360414DFDA683EC7");

            entity.ToTable("ProdOrderLine");

            entity.Property(e => e.ActualHours).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.CompletedQty)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Description).HasMaxLength(100);
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.PlannedHours).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.ProdOrderId).HasMaxLength(20);
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValue(1);

            entity.HasOne(d => d.WorkCenterResource).WithMany(p => p.ProdOrderLines)
                .HasForeignKey(d => d.WorkCenterResourceId)
                .HasConstraintName("FK_ProdOrderLine_WorkCenterResource");
        });

        modelBuilder.Entity<ProdOrderView>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("ProdOrderView");

            entity.Property(e => e.CustName).HasMaxLength(100);
            entity.Property(e => e.ItemName).HasMaxLength(255);
            entity.Property(e => e.ProdOrderId).HasMaxLength(50);
            entity.Property(e => e.ProjName).HasMaxLength(50);
            entity.Property(e => e.UnitName).HasMaxLength(50);
        });

        modelBuilder.Entity<ProjActivity>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.Property(e => e.ActivityId).HasMaxLength(50);
            entity.Property(e => e.ActivityName).HasMaxLength(100);
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.StartDate).HasColumnType("datetime");

            entity.HasOne(d => d.Proj).WithMany(p => p.ProjActivities)
                .HasForeignKey(d => d.ProjId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProjActivities_ProjTable");
        });

        modelBuilder.Entity<ProjGroup>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("ProjGroup");

            entity.Property(e => e.BudgetAmount).HasColumnType("decimal(32, 16)");
            entity.Property(e => e.GroupId)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.GroupName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Notes).HasMaxLength(500);
        });

        modelBuilder.Entity<ProjTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("ProjTable", tb => tb.HasComment("Tabela główna projektów - zawiera wszystkie podstawowe informacje o projektach"));

            entity.HasIndex(e => e.CustId, "IX_ProjTable_CustId");

            entity.HasIndex(e => e.ManagerId, "IX_ProjTable_ManagerId");

            entity.HasIndex(e => e.ProjId, "IX_ProjTable_ProjId").IsUnique();

            entity.HasIndex(e => e.RiskLevelId, "IX_ProjTable_RiskLevelId");

            entity.HasIndex(e => e.VendId, "IX_ProjTable_VendId");

            entity.Property(e => e.ActualAmount).HasColumnType("decimal(19, 4)");
            entity.Property(e => e.BudgetAmount).HasColumnType("decimal(19, 4)");
            entity.Property(e => e.CreatedBy).HasMaxLength(50);
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.CustId).HasComment("Identyfikator klienta - powiązany z tabelą CustTable");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ManagerId).HasComment("Identyfikator menedżera projektu - powiązany z tabelą Employees");
            entity.Property(e => e.ModifiedBy).HasMaxLength(50);
            entity.Property(e => e.ModifiedDate).HasColumnType("datetime");
            entity.Property(e => e.ProjId).HasMaxLength(50);
            entity.Property(e => e.ProjName).HasMaxLength(100);
            entity.Property(e => e.ProjPriority).HasDefaultValue(0L);
            entity.Property(e => e.RiskLevelId).HasComment("Identyfikator poziomu ryzyka projektu - powiązany z tabelą RiskLevel");
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            entity.Property(e => e.VendId).HasComment("Identyfikator dostawcy/wykonawcy - powiązany z tabelą VendTable");

            entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.ProjTables)
                .HasForeignKey(d => d.CurrencyCode)
                .HasConstraintName("FK_ProjTable_Currency");

            entity.HasOne(d => d.Cust).WithMany(p => p.ProjTables)
                .HasForeignKey(d => d.CustId)
                .HasConstraintName("FK_ProjTable_CustTable");

            entity.HasOne(d => d.Manager).WithMany(p => p.ProjTables)
                .HasForeignKey(d => d.ManagerId)
                .HasConstraintName("FK_ProjTable_Employees_Manager");

            entity.HasOne(d => d.ParentProj).WithMany(p => p.InverseParentProj)
                .HasForeignKey(d => d.ParentProjId)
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
        });



        modelBuilder.Entity<ProjType>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("ProjType");

            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.TypeId).HasMaxLength(20);
            entity.Property(e => e.TypeName).HasMaxLength(100);
        });

        modelBuilder.Entity<ProjectAttachment>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProjectA__360414DF14A81328");

            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.FilePath).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UploadedBy).HasMaxLength(50);
            entity.Property(e => e.UploadedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Proj).WithMany(p => p.ProjectAttachments)
                .HasForeignKey(d => d.ProjId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ProjectAt__ProjI__1D114BD1");
        });

        modelBuilder.Entity<ProjectDocumentRelation>(entity =>
        {
            entity.HasKey(e => e.RelationId);

            entity.ToTable("ProjectDocumentRelation");

            entity.HasIndex(e => new { e.PlannedDate, e.ActualDate }, "IX_ProjectDocumentRelation_Dates");

            entity.HasIndex(e => new { e.DocumentType, e.DocumentId }, "IX_ProjectDocumentRelation_Document");

            entity.HasIndex(e => new { e.ProjectId, e.Status }, "IX_ProjectDocumentRelation_Project");

            entity.Property(e => e.RelationId).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedOn).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.DocumentType)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.FinancialWeight).HasColumnType("decimal(5, 2)");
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
        });

        modelBuilder.Entity<ProjectPhase>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProjectP__360414DFE2AAF2EF");

            entity.ToTable("ProjectPhase");

            entity.Property(e => e.Code).HasMaxLength(20);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<ProjectPrioryty>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProjectP__360414DF5518837A");

            entity.ToTable("ProjectPrioryty");

            entity.Property(e => e.Code).HasMaxLength(20);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<ProjectStatus>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProjectS__360414DFD7DB7EC8");

            entity.ToTable("ProjectStatus");

            entity.Property(e => e.Code).HasMaxLength(20);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<ProjectTag>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__ProjectT__360414DFA880D97E");

            entity.HasIndex(e => e.TagName, "UQ__ProjectT__BDE0FD1DD1D75F59").IsUnique();

            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.TagName).HasMaxLength(100);
        });

        modelBuilder.Entity<ProjectTagLink>(entity =>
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
        });

        modelBuilder.Entity<PurchOrder>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("PurchOrder");

            entity.Property(e => e.ConfirmedDeliveryDate).HasColumnType("datetime");
            entity.Property(e => e.CreatedDate).HasColumnType("datetime");
            entity.Property(e => e.DeliveryDate).HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(50);
            entity.Property(e => e.PurchOrderId).HasMaxLength(20);
        });

        modelBuilder.Entity<PurchOrderLine>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("PurchOrderLine");

            entity.Property(e => e.ConfirmDate).HasColumnType("datetime");
            entity.Property(e => e.DeliveryDate).HasColumnType("datetime");
            entity.Property(e => e.DiscountAmount).HasColumnType("money");
            entity.Property(e => e.DiscountPercentage).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Price).HasColumnType("money");
            entity.Property(e => e.TotalAmount).HasColumnType("money");
        });




        modelBuilder.Entity<RiskLevel>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__RiskLeve__360414DFEF137CE9");

            entity.ToTable("RiskLevel");

            entity.Property(e => e.Code).HasMaxLength(20);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Route>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__Route__360414DFFD91694D");

            entity.ToTable("Route");

            entity.Property(e => e.Description).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Version).HasMaxLength(20);
        });

        modelBuilder.Entity<RouteOperation>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__RouteOpe__360414DF36386A03");

            entity.ToTable("RouteOperation");

            entity.Property(e => e.Description).HasMaxLength(100);
            entity.Property(e => e.SetupHours).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.StandardHours).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.WorkCenter).WithMany(p => p.RouteOperations)
                .HasForeignKey(d => d.WorkCenterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RouteOperation_WorkCenterGroup");
        });

        modelBuilder.Entity<SalesAgreementLine>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesAgreementLine");

            entity.HasIndex(e => e.AgreementId, "IX_SalesAgreementLine_AgreementId");

            entity.HasIndex(e => e.ItemId, "IX_SalesAgreementLine_ItemId");

            entity.HasIndex(e => e.UnitId, "IX_SalesAgreementLine_UnitId");

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(100);
            entity.Property(e => e.DiscountAmount)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 6)");
            entity.Property(e => e.DiscountPercent)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(5, 2)");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.LineAmount).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.MaxOrderQty).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.MinOrderQty).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 6)");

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
        });

        modelBuilder.Entity<SalesAgreementStatus>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesAgreementStatus");

            entity.HasIndex(e => e.IsActive, "IX_SalesAgreementStatus_IsActive");

            entity.HasIndex(e => e.StatusCode, "IX_SalesAgreementStatus_StatusCode");

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.StatusName).HasMaxLength(50);

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesAgreementStatusCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

            entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesAgreementStatusModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);
        });

        modelBuilder.Entity<SalesAgreementTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesAgreementTable");

            entity.HasIndex(e => e.AgreementId, "IX_SalesAgreementTable_AgreementId");

            entity.HasIndex(e => e.AgreementStatus, "IX_SalesAgreementTable_AgreementStatus");

            entity.HasIndex(e => e.CustId, "IX_SalesAgreementTable_CustId");

            entity.HasIndex(e => new { e.ValidFromDate, e.ValidToDate }, "IX_SalesAgreementTable_ValidDates");

            entity.Property(e => e.AgreementDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.AgreementId)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.ValidFromDate).HasColumnType("datetime");
            entity.Property(e => e.ValidToDate).HasColumnType("datetime");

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
        });

        modelBuilder.Entity<SalesCategory>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesCategory");

            entity.Property(e => e.Description).HasMaxLength(50);
            entity.Property(e => e.SalesCategoryId).HasMaxLength(50);
            entity.Property(e => e.SalesCategoryName).HasMaxLength(50);
        });

        modelBuilder.Entity<SalesGroup>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("SalesGroup");

            entity.Property(e => e.SalesGroupDescription).HasMaxLength(100);
            entity.Property(e => e.SalesGroupId).HasMaxLength(20);
            entity.Property(e => e.SalesGroupName).HasMaxLength(50);
        });

        modelBuilder.Entity<SalesInvoiceLine>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesInvoiceLine", tb => tb.HasTrigger("tr_SalesInvoiceLine_CalculateAmounts"));

            entity.HasIndex(e => e.InvoiceId, "IX_SalesInvoiceLine_Invoice");

            entity.HasIndex(e => e.ItemId, "IX_SalesInvoiceLine_Item").HasFilter("([ItemId] IS NOT NULL)");

            entity.HasIndex(e => e.ProjectId, "IX_SalesInvoiceLine_Project").HasFilter("([ProjectId] IS NOT NULL)");

            entity.HasIndex(e => e.LineStatusId, "IX_SalesInvoiceLine_Status");

            entity.HasIndex(e => new { e.InvoiceId, e.LineNumber }, "UQ_SalesInvoiceLine_InvoiceLine").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.DiscountAmount)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 6)");
            entity.Property(e => e.DiscountPercent)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(5, 2)");
            entity.Property(e => e.ExchangeRate)
                .HasDefaultValue(1m)
                .HasColumnType("decimal(18, 6)");
            entity.Property(e => e.Glaccount)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("GLAccount");
            entity.Property(e => e.GrossAmount).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.IsManualEntry).HasDefaultValue(false);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.NetAmount).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 6)");

            entity.HasOne(d => d.Currency).WithMany(p => p.SalesInvoiceLines)
                .HasForeignKey(d => d.CurrencyId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesInvoiceLine_Currency");

            entity.HasOne(d => d.Invoice).WithMany(p => p.SalesInvoiceLines)
                .HasForeignKey(d => d.InvoiceId)
                .HasConstraintName("FK_SalesInvoiceLine_SalesInvoice");

            entity.HasOne(d => d.Item).WithMany(p => p.SalesInvoiceLines)
                .HasForeignKey(d => d.ItemId)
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
                .HasForeignKey(d => d.ProjectId)
                .HasConstraintName("FK_SalesInvoiceLine_Project");

            entity.HasOne(d => d.SalesOrderLine).WithMany(p => p.SalesInvoiceLines)
                .HasForeignKey(d => d.SalesOrderLineId)
                .HasConstraintName("FK_SalesInvoiceLine_SalesOrderLine");

            entity.HasOne(d => d.TaxGroup).WithMany(p => p.SalesInvoiceLines)
                .HasForeignKey(d => d.TaxGroupId)
                .HasConstraintName("FK_SalesInvoiceLine_TaxGroup");

            entity.HasOne(d => d.Unit).WithMany(p => p.SalesInvoiceLines)
                .HasForeignKey(d => d.UnitId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesInvoiceLine_Unit");
        });

        modelBuilder.Entity<SalesInvoiceTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesInvoiceTable");

            entity.HasIndex(e => e.CustId, "IX_SalesInvoiceTable_CustId");

            entity.HasIndex(e => e.InvoiceDate, "IX_SalesInvoiceTable_InvoiceDate");

            entity.HasIndex(e => e.InvoiceStatus, "IX_SalesInvoiceTable_InvoiceStatus");

            entity.HasIndex(e => e.InvoiceType, "IX_SalesInvoiceTable_InvoiceType");

            entity.HasIndex(e => e.PaymentStatus, "IX_SalesInvoiceTable_PaymentStatus");

            entity.HasIndex(e => e.ProjectId, "IX_SalesInvoiceTable_Project");

            entity.HasIndex(e => new { e.InvoiceStatus, e.PaymentStatus }, "IX_SalesInvoiceTable_Status");

            entity.HasIndex(e => e.TaxCompliance, "IX_SalesInvoiceTable_TaxCompliance");

            entity.HasIndex(e => e.InvoiceId, "UQ_SalesInvoiceTable_InvoiceId").IsUnique();

            entity.Property(e => e.AttachmentsCount).HasDefaultValue(0);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.DiscountTotal)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.EinvoiceGuid).HasColumnName("EInvoiceGuid");
            entity.Property(e => e.ExchangeRate).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.FiscalizationId)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.GrossAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.InvoiceId)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.IsElectronic).HasDefaultValue(false);
            entity.Property(e => e.IsExported).HasDefaultValue(false);
            entity.Property(e => e.IsPosted).HasDefaultValue(false);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.NetAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.OutstandingAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PaidAmount)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PostedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Cust).WithMany(p => p.SalesInvoiceTables)
                .HasForeignKey(d => d.CustId)
                .OnDelete(DeleteBehavior.ClientSetNull)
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
                .HasForeignKey(d => d.ProjectId)
                .HasConstraintName("FK_SalesInvoiceTable_ProjTable");

            entity.HasOne(d => d.SalesOrder).WithMany(p => p.SalesInvoiceTables)
                .HasForeignKey(d => d.SalesOrderId)
                .HasConstraintName("FK_SalesInvoiceTable_SalesOrder");

            entity.HasOne(d => d.TaxComplianceNavigation).WithMany(p => p.SalesInvoiceTables)
                .HasForeignKey(d => d.TaxCompliance)
                .HasConstraintName("FK_SalesInvoiceTable_TaxCompliance");
        });

        modelBuilder.Entity<SalesOpportunity>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__Opportun__360414DF15B044C7");

            entity.HasIndex(e => e.RecId, "IX_Opportunities_CustRecId");

            entity.Property(e => e.Amount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.OwnerUserId).HasColumnName("OwnerUserID");
            entity.Property(e => e.Stage).HasMaxLength(50);
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.Cust).WithMany(p => p.SalesOpportunities)
                .HasForeignKey(d => d.CustId)
                .HasConstraintName("FK__Opportuni__CustI__69FBBC1F");

        });

        modelBuilder.Entity<SalesOrder>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesOrder", tb => tb.HasComment("Zamówienia produktów"));

            entity.HasIndex(e => e.ExpectedShipDate, "IDX_SalesOrder_ExpectedShipDate");

            entity.Property(e => e.RecId).HasComment("Autonumer");
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasComment("Data utworzenia")
                .HasColumnType("datetime");
            entity.Property(e => e.CustId).HasComment("Id odbiorcy z optimy");
            entity.Property(e => e.Description)
                .HasMaxLength(50)
                .HasComment("Opis do zamówienia");
            entity.Property(e => e.ExpectedShipDate).HasColumnType("datetime");
            entity.Property(e => e.ExtSalesOrderId).HasMaxLength(50);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.OrderTypeId).HasDefaultValue(1L);
            entity.Property(e => e.SalesOrderId)
                .HasMaxLength(20)
                .HasComment("Identyfikator");
            entity.Property(e => e.TotalAmount)
                .HasDefaultValue(0m)
                .HasColumnType("money");

            entity.HasOne(d => d.CreatedUserNavigation).WithMany(p => p.SalesOrderCreatedUserNavigations)
                .HasForeignKey(d => d.CreatedUser)
                .HasConstraintName("FK_SalesOrder_CreatedUser");

            entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.SalesOrders)
                .HasForeignKey(d => d.CurrencyCode)
                .HasConstraintName("FK_SalesOrder_Currency");

            entity.HasOne(d => d.Cust).WithMany(p => p.SalesOrders)
                .HasForeignKey(d => d.CustId)
                .HasConstraintName("FK_SalesOrder_Customer");

            entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesOrderModifiedByNavigations)
                .HasForeignKey(d => d.ModifiedBy)
                .HasConstraintName("FK_SalesOrder_ModifiedBy");

            entity.HasOne(d => d.OrderType).WithMany(p => p.SalesOrders)
                .HasForeignKey(d => d.OrderTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesOrder_OrderType");

            entity.HasOne(d => d.Proj).WithMany(p => p.SalesOrders)
                .HasForeignKey(d => d.ProjId)
                .HasConstraintName("FK_SalesOrder_ProjTable");

            entity.HasOne(d => d.SalesOrderStatusNavigation).WithMany(p => p.SalesOrders)
                .HasForeignKey(d => d.SalesOrderStatus)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesOrder_Status");

            entity.HasOne(d => d.SalesRep).WithMany(p => p.SalesOrderSalesReps)
                .HasForeignKey(d => d.SalesRepId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesOrder_SalesRep");
        });

        modelBuilder.Entity<SalesOrder>().Ignore(e => e.CreatedUserNavigation);
        modelBuilder.Entity<SalesOrder>().Ignore(e => e.ModifiedByNavigation);

        modelBuilder.Entity<SalesOrderLine>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesOrderLine");

            entity.HasIndex(e => e.ItemId, "IX_SalesOrderLine_ItemId");

            entity.Property(e => e.BatchNumber).HasMaxLength(50);
            entity.Property(e => e.ClosedDate).HasColumnType("datetime");
            entity.Property(e => e.CompletionDate).HasColumnType("datetime");
            entity.Property(e => e.CompletionPercent).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.CustItemId).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(250);
            entity.Property(e => e.DiscountAmount).HasColumnType("money");
            entity.Property(e => e.DiscountPercentage).HasColumnType("money");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.OrderedDate).HasColumnType("datetime");
            entity.Property(e => e.Qty).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.QtyOrdered).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.SalesPrice).HasColumnType("money");
            entity.Property(e => e.SerialNumber).HasMaxLength(50);
            entity.Property(e => e.TaxAmount).HasColumnType("money");
            entity.Property(e => e.TaxRate).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.TotalLineAmount)
                .HasDefaultValue(0m)
                .HasColumnType("money");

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
        });

        modelBuilder.Entity<SalesOrderLineStatus>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesOrderLineStatus");

            entity.HasIndex(e => e.StatusId, "UC_SalesOrderLineStatus_StatusId").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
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
        });


        modelBuilder.Entity<SalesOrderStatus>(entity =>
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
        });

        modelBuilder.Entity<SalesQuotationLine>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesQuotationLine");

            entity.HasIndex(e => e.ItemId, "IX_SalesQuotationLine_ItemId");

            entity.HasIndex(e => e.QuotationId, "IX_SalesQuotationLine_QuotationId");

            entity.HasIndex(e => e.UnitId, "IX_SalesQuotationLine_UnitId");

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(100);
            entity.Property(e => e.LineAmount).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.LineDiscountAmount)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(5, 2)");
            entity.Property(e => e.LineDiscountPercent)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(5, 2)");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.RequestedDate).HasColumnType("datetime");
            entity.Property(e => e.SalesPrice).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.SalesQty).HasColumnType("decimal(18, 6)");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesQuotationLineCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

            entity.HasOne(d => d.Item).WithMany(p => p.SalesQuotationLines)
                .HasForeignKey(d => d.ItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesQuotationLine_InventTable");

            entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesQuotationLineModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);

            entity.HasOne(d => d.Quotation).WithMany(p => p.SalesQuotationLines)
                .HasForeignKey(d => d.QuotationId)
                .HasConstraintName("FK_SalesQuotationLine_SalesQuotation");

            entity.HasOne(d => d.Unit).WithMany(p => p.SalesQuotationLines)
                .HasForeignKey(d => d.UnitId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesQuotationLine_UnitTable");
        });

        modelBuilder.Entity<SalesQuotationStatus>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesQuotationStatus");

            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.StatusName).HasMaxLength(50);
        });

        modelBuilder.Entity<SalesQuotationTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("SalesQuotationTable");

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.QuotationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.QuotationId)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.SalesQuotationStatus).HasDefaultValueSql("('0')");
            entity.Property(e => e.ValidUntilDate).HasColumnType("datetime");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SalesQuotationTableCreatedByNavigations).HasForeignKey(d => d.CreatedBy);

            entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.SalesQuotationTables)
                .HasForeignKey(d => d.CurrencyCode)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesQuotationTable_CurrencyTable");

            entity.HasOne(d => d.Cust).WithMany(p => p.SalesQuotationTables)
                .HasForeignKey(d => d.CustId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesQuotationTable_CustTable");

            entity.HasOne(d => d.DeliveryTerms).WithMany(p => p.SalesQuotationTables)
                .HasForeignKey(d => d.DeliveryTermsId)
                .HasConstraintName("FK_SalesQuotationTable_DeliveryTerms");

            entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SalesQuotationTableModifiedByNavigations).HasForeignKey(d => d.ModifiedBy);

            entity.HasOne(d => d.PaymentTermsNavigation).WithMany(p => p.SalesQuotationTables)
                .HasForeignKey(d => d.PaymentTerms)
                .HasConstraintName("FK_SalesQuotationTable_PaymentTermsTable");

            entity.HasOne(d => d.Project).WithMany(p => p.SalesQuotationTables)
                .HasForeignKey(d => d.ProjectId)
                .HasConstraintName("FK_SalesQuotationTable_ProjTable");

            entity.HasOne(d => d.SalesOrder).WithMany(p => p.SalesQuotationTables)
                .HasForeignKey(d => d.SalesOrderId)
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
                .OnDelete(DeleteBehavior.ClientSetNull); // lub inny typ zachowania

            modelBuilder.Entity<SalesQuotationTable>()
                .HasOne(s => s.ModifiedByNavigation)
                .WithMany()
                .HasForeignKey(s => s.ModifiedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);
            */
        });

        modelBuilder.Entity<SalesQuotationTable>().Ignore(e => e.CreatedByNavigation);
        modelBuilder.Entity<SalesQuotationTable>().Ignore(e => e.ModifiedByNavigation);

        modelBuilder.Entity<ShippingMethodTable>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__Shipping__360414DFF21CD04D");

            entity.ToTable("ShippingMethodTable");

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(100);

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.ShippingMethodTableCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .HasConstraintName("FK_ShippingMethodTable_CreatedBy");

            entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.ShippingMethodTableModifiedByNavigations)
                .HasForeignKey(d => d.ModifiedBy)
                .HasConstraintName("FK_ShippingMethodTable_ModifiedBy");
        });

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.SkillCode).HasMaxLength(20);
            entity.Property(e => e.SkillName).HasMaxLength(100);
        });

        modelBuilder.Entity<TaxCompliance>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("TaxCompliance");

            entity.HasIndex(e => e.ComplianceCode, "UQ_TaxCompliance_Code").IsUnique();

            entity.Property(e => e.ComplianceCode)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.ComplianceName).HasMaxLength(100);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsEu).HasColumnName("IsEU");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TaxRate).HasColumnType("decimal(5, 2)");
        });

        modelBuilder.Entity<TaxGroup>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("TaxGroup");

            entity.HasIndex(e => e.IsActive, "IX_TaxGroup_Active");

            entity.HasIndex(e => e.TaxGroupCode, "IX_TaxGroup_Code");

            entity.HasIndex(e => e.TaxGroupCode, "UQ_TaxGroup_Code").IsUnique();

            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Glaccount)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("GLAccount");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsEu).HasColumnName("IsEU");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.TaxGroupCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TaxGroupName).HasMaxLength(100);
            entity.Property(e => e.TaxRate).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.TaxType)
                .HasMaxLength(30)
                .IsUnicode(false);
        });

        modelBuilder.Entity<TaxGroupDetail>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("TaxGroupDetail");

            entity.HasIndex(e => e.TaxGroupId, "IX_TaxGroupDetail_TaxGroup");

            entity.HasIndex(e => new { e.ValidFrom, e.ValidTo }, "IX_TaxGroupDetail_Validity");

            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ItemCategory)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.RegionCode)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.TaxRate).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.TaxGroup).WithMany(p => p.TaxGroupDetails)
                .HasForeignKey(d => d.TaxGroupId)
                .HasConstraintName("FK_TaxGroupDetail_TaxGroup");
        });

        modelBuilder.Entity<UnitTable>(entity =>
        {
            entity.HasKey(e => e.RecId);

            entity.ToTable("UnitTable");

            entity.Property(e => e.CreatedDateTime).HasColumnType("datetime");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.UnitId).HasMaxLength(50);
            entity.Property(e => e.UnitName).HasMaxLength(50);
        });

        modelBuilder.Entity<VActiveTaxGroup>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vActiveTaxGroups");

            entity.Property(e => e.ActualTaxRate).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateTime).HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Glaccount)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("GLAccount");
            entity.Property(e => e.IsEu).HasColumnName("IsEU");
            entity.Property(e => e.ModifiedDateTime).HasColumnType("datetime");
            entity.Property(e => e.RegionCode)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.TaxGroupCode)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TaxGroupName).HasMaxLength(100);
            entity.Property(e => e.TaxRate).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.TaxType)
                .HasMaxLength(30)
                .IsUnicode(false);
        });

        modelBuilder.Entity<VendTable>(entity =>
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
        });

        modelBuilder.Entity<WmsInventLocationTable>(entity =>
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
        });

        modelBuilder.Entity<WorkCard>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCard__B00EF5F5DDB07368");

            entity.ToTable("WorkCard");

            entity.Property(e => e.ActualEnd).HasColumnType("datetime");
            entity.Property(e => e.ActualStart).HasColumnType("datetime");
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.LastUpdated).HasColumnType("datetime");
            entity.Property(e => e.PlannedEnd).HasColumnType("datetime");
            entity.Property(e => e.PlannedStart).HasColumnType("datetime");
            entity.Property(e => e.QtyCompleted)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 3)");
            entity.Property(e => e.QtyPlanned).HasColumnType("decimal(18, 3)");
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
        });

        modelBuilder.Entity<WorkCardDowntime>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCard__1887C0146C4F1789");

            entity.ToTable("WorkCardDowntime");

            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.EndTime).HasColumnType("datetime");
            entity.Property(e => e.IsPlanned).HasDefaultValue(false);
            entity.Property(e => e.StartTime).HasColumnType("datetime");

            entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardDowntimes)
                .HasForeignKey(d => d.WorkCardId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCardDowntime_WorkCard");
        });

        modelBuilder.Entity<WorkCardMaterialUsage>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF90875746");

            entity.ToTable("WorkCardMaterialUsage");

            entity.Property(e => e.BatchNumber).HasMaxLength(50);
            entity.Property(e => e.Confirmed).HasDefaultValue(false);
            entity.Property(e => e.QtyUsed).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardMaterialUsages)
                .HasForeignKey(d => d.WorkCardId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCardMaterialUsage_WorkCard");
        });

        modelBuilder.Entity<WorkCardOperation>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF78266E14");

            entity.ToTable("WorkCardOperation");

            entity.Property(e => e.ActualTime).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.CompletionDate).HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.StandardTime).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardOperations)
                .HasForeignKey(d => d.WorkCardId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCardOperation_WorkCard");
        });

        modelBuilder.Entity<WorkCardQualityCheck>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF00904AEB");

            entity.ToTable("WorkCardQualityCheck");

            entity.Property(e => e.CheckDate).HasColumnType("datetime");
            entity.Property(e => e.DocumentReference).HasMaxLength(50);

            entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardQualityChecks)
                .HasForeignKey(d => d.WorkCardId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCardQualityCheck_WorkCard");
        });

        modelBuilder.Entity<WorkCardStatusHistory>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCard__360414DF0650E3B8");

            entity.ToTable("WorkCardStatusHistory");

            entity.Property(e => e.ChangeDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Comments).HasMaxLength(200);

            entity.HasOne(d => d.WorkCard).WithMany(p => p.WorkCardStatusHistories)
                .HasForeignKey(d => d.WorkCardId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCardStatusHistory_WorkCard");
        });

        modelBuilder.Entity<WorkCenter>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF560D5F76");

            entity.ToTable("WorkCenter", tb => tb.HasComment("Główne centra robocze"));

            entity.HasIndex(e => e.Code, "UQ__WorkCent__A25C5AA76DBBABF4").IsUnique();

            entity.Property(e => e.CapacityPerHour).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Code).HasMaxLength(20);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<WorkCenterCalendar>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF182CE222");

            entity.ToTable("WorkCenterCalendar");

            entity.Property(e => e.IsWorkingDay).HasDefaultValue(true);

            entity.HasOne(d => d.WorkCenter).WithMany(p => p.WorkCenterCalendars)
                .HasForeignKey(d => d.WorkCenterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCenterCalendar_WorkCenter");
        });

        modelBuilder.Entity<WorkCenterCapability>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF222E58E8");

            entity.ToTable("WorkCenterCapability");

            entity.Property(e => e.EfficiencyFactor)
                .HasDefaultValueSql("((1.00))")
                .HasColumnType("decimal(5, 2)");
            entity.Property(e => e.SetupTime).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.WorkCenter).WithMany(p => p.WorkCenterCapabilities)
                .HasForeignKey(d => d.WorkCenterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCenterCapability_WorkCenter");
        });

        modelBuilder.Entity<WorkCenterGroup>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414DF9D352EC7");

            entity.ToTable("WorkCenterGroup");

            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<WorkCenterResource>(entity =>
        {
            entity.HasKey(e => e.RecId).HasName("PK__WorkCent__360414FF6F40A875");

            entity.ToTable("WorkCenterResource");

            entity.Property(e => e.Capacity).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Description).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ResourceCode).HasMaxLength(30);

            entity.HasOne(d => d.WorkCenter).WithMany(p => p.WorkCenterResources)
                .HasForeignKey(d => d.WorkCenterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WorkCenterResource_WorkCenter");
        });
        modelBuilder.HasSequence<int>("AttachmentSequence")
            .HasMin(1L)
            .HasMax(999999L)
            .IsCyclic();


        modelBuilder.ApplyDefaultRecIdKey();

        OnModelCreatingPartial(modelBuilder);

       
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
