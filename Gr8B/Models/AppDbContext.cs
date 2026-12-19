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

public virtual DbSet<AspNetUser> AspNetUsers { get; set; }

public virtual DbSet<AspNetUserLogin> AspNetUserLogins { get; set; }

public virtual DbSet<AttachmentCategory> AttachmentCategories { get; set; }

    public virtual DbSet<AttachmentFileType> AttachmentFileTypes { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<BillOfMaterial> BillOfMaterials { get; set; }

    public virtual DbSet<Bomline> Bomlines { get; set; }

    public virtual DbSet<Company> Companies { get; set; }

    public virtual DbSet<CompanyConfiguration> CompanyConfigurations { get; set; }

    public virtual DbSet<CompanyInfo> CompanyInfos { get; set; }

    public virtual DbSet<CompanyMembership> CompanyMemberships { get; set; }

    public virtual DbSet<OperationRightAssignment> OperationRightAssignments { get; set; }

    public virtual DbSet<SalesOrderConfirmation> SalesOrderConfirmations { get; set; }

    public virtual DbSet<SalesOrderConfirmationLine> SalesOrderConfirmationLines { get; set; }

    public virtual DbSet<SalesOrderStatusChange> SalesOrderStatusChanges { get; set; }

    public virtual DbSet<SalesQuotationVersion> SalesQuotationVersions { get; set; }

    public virtual DbSet<SalesQuotationVersionLine> SalesQuotationVersionLines { get; set; }

    public virtual DbSet<SalesQuotationStatusChange> SalesQuotationStatusChanges { get; set; }

    public virtual DbSet<SalesFulfillment> SalesFulfillments { get; set; }

    public virtual DbSet<SalesFulfillmentLine> SalesFulfillmentLines { get; set; }
    public virtual DbSet<SalesFulfillmentReversal> SalesFulfillmentReversals { get; set; }
    public virtual DbSet<SettlementDraft> SettlementDrafts { get; set; }

    public virtual DbSet<ProjectPhaseChange> ProjectPhaseChanges { get; set; }

    public virtual DbSet<SettlementDraftLine> SettlementDraftLines { get; set; }

    public virtual DbSet<WorkOrder> WorkOrders { get; set; }

    public virtual DbSet<WorkOrderStatusChange> WorkOrderStatusChanges { get; set; }

    public virtual DbSet<WorkExecutionCard> WorkExecutionCards { get; set; }

    public virtual DbSet<WorkExecutionReview> WorkExecutionReviews { get; set; }

    public virtual DbSet<WorkExecutionReversal> WorkExecutionReversals { get; set; }

    public virtual DbSet<PurchOrderConfirmation> PurchOrderConfirmations { get; set; }

    public virtual DbSet<PurchOrderConfirmationLine> PurchOrderConfirmationLines { get; set; }

    public virtual DbSet<PurchOrderChange> PurchOrderChanges { get; set; }
    public virtual DbSet<PurchOrderReceipt> PurchOrderReceipts { get; set; }
    public virtual DbSet<PurchOrderReceiptReversal> PurchOrderReceiptReversals { get; set; }
    public virtual DbSet<ProductionTemplate> ProductionTemplates { get; set; }
    public virtual DbSet<ProductionTemplateOperation> ProductionTemplateOperations { get; set; }
    public virtual DbSet<ProductionTemplateComponent> ProductionTemplateComponents { get; set; }
    public virtual DbSet<ProductionOrder> ProductionOrders { get; set; }
    public virtual DbSet<ProductionOrderOperation> ProductionOrderOperations { get; set; }
    public virtual DbSet<ProductionOrderComponent> ProductionOrderComponents { get; set; }
    public virtual DbSet<ProductionOrderStatusChange> ProductionOrderStatusChanges { get; set; }
    public virtual DbSet<ProductionOperationReport> ProductionOperationReports { get; set; }
    public virtual DbSet<ProductionOutputReport> ProductionOutputReports { get; set; }
    public virtual DbSet<ProductionReportReversal> ProductionReportReversals { get; set; }

    public virtual DbSet<SalesOrderRemainderCancellation> SalesOrderRemainderCancellations { get; set; }

    public virtual DbSet<RoleOperationRight> RoleOperationRights { get; set; }

    public virtual DbSet<OperationRightChangeLog> OperationRightChangeLogs { get; set; }

    public virtual DbSet<DocumentCreateOperation> DocumentCreateOperations { get; set; }

    public virtual DbSet<ContractTypeDictionary> ContractTypeDictionaries { get; set; }

    public virtual DbSet<CountryTable> CountryTables { get; set; }

    public virtual DbSet<CrmActivityTable> CrmActivityTables { get; set; }

    public virtual DbSet<CrmActivityTypeTable> CrmActivityTypeTables { get; set; }

    public virtual DbSet<CrmContactPerson> CrmContactPeople { get; set; }

    public virtual DbSet<CrmDepartmentTable> CrmDepartmentTables { get; set; }

    public virtual DbSet<CrmLeadStatusTable> CrmLeadStatusTables { get; set; }

    public virtual DbSet<CrmLeadTable> CrmLeadTables { get; set; }

    public virtual DbSet<CrmOpportunityStageTable> CrmOpportunityStageTables { get; set; }

    public virtual DbSet<CrmOpportunityStageHistory> CrmOpportunityStageHistories { get; set; }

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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("erp");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly,
            type => type.Namespace == "Gr8B.Data.Configurations");
        modelBuilder.HasSequence<int>("AttachmentSequence", "erp")
            .HasMin(1L).HasMax(999999L).IsCyclic();
        modelBuilder.ApplyDefaultRecIdKey();
        OnModelCreatingPartial(modelBuilder);
        Gr8B.Data.PostgreSqlModelPolicy.ConfigureBusinessModel(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
