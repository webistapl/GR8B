using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

/// <summary>
/// Tabela główna projektów - zawiera wszystkie podstawowe informacje o projektach
/// </summary>
public partial class ProjTable
{
    [Key]
    public long RecId { get; set; }

    public string ProjId { get; set; } = null!;

    public string ProjName { get; set; } = null!;

    public string? Description { get; set; }

    public long? ProjStatus { get; set; }

    public long? ProjType { get; set; }

    public long? ProjGroupId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Identyfikator menedżera projektu - powiązany z tabelą Employees
    /// </summary>
    public long? ManagerId { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? CreatedBy { get; set; }

    public string? ModifiedBy { get; set; }

    public bool IsActive { get; set; }

    public long? ProjPriority { get; set; }

    public decimal? BudgetAmount { get; set; }

    public decimal? ActualAmount { get; set; }

    public string? Notes { get; set; }

    /// <summary>
    /// Identyfikator klienta - powiązany z tabelą CustTable
    /// </summary>
    public long? CustId { get; set; }

    /// <summary>
    /// Identyfikator dostawcy/wykonawcy - powiązany z tabelą VendTable
    /// </summary>
    public long? VendId { get; set; }

    public long? PhaseId { get; set; }

    /// <summary>Faza procesu projektu (stabilny kod z <see cref="Gr8B.Engine.ProjectPhaseCodes"/>); zmieniana wyłącznie operacją zmiany fazy.</summary>
    public string PhaseCode { get; set; } = Gr8B.Engine.ProjectPhaseCodes.Created;

    /// <summary>Faza sprzed wstrzymania; wznowienie wraca do niej. Puste poza fazą wstrzymania.</summary>
    public string? PhaseBeforeHold { get; set; }

    /// <summary>
    /// Identyfikator poziomu ryzyka projektu - powiązany z tabelą RiskLevel
    /// </summary>
    public long? RiskLevelId { get; set; }

    public int? ProgressPercent { get; set; }

    public long? ParentProjId { get; set; }

    public long? CurrencyCode { get; set; }

    public virtual CurrencyTable? CurrencyCodeNavigation { get; set; }

    public virtual CustTable? Cust { get; set; }

    public virtual ICollection<ProjTable> InverseParentProj { get; set; } = new List<ProjTable>();

    public virtual Employee? Manager { get; set; }

    public virtual ProjTable? ParentProj { get; set; }

    public virtual ProjectPhase? Phase { get; set; }

    public virtual ICollection<ProjActivity> ProjActivities { get; set; } = new List<ProjActivity>();

    public virtual ProjGroup? ProjGroup { get; set; }

    public virtual ProjectPrioryty? ProjPriorityNavigation { get; set; }

    public virtual ProjectStatus? ProjStatusNavigation { get; set; }

    public virtual ProjType? ProjTypeNavigation { get; set; }

    public virtual ICollection<ProjectAttachment> ProjectAttachments { get; set; } = new List<ProjectAttachment>();

    public virtual ICollection<ProjectDocumentRelation> ProjectDocumentRelations { get; set; } = new List<ProjectDocumentRelation>();

    public virtual ICollection<ProjectTagLink> ProjectTagLinks { get; set; } = new List<ProjectTagLink>();

    public virtual RiskLevel? RiskLevel { get; set; }

    public virtual ICollection<SalesAgreementTable> SalesAgreementTables { get; set; } = new List<SalesAgreementTable>();

    public virtual ICollection<SalesInvoiceLine> SalesInvoiceLines { get; set; } = new List<SalesInvoiceLine>();

    public virtual ICollection<SalesInvoiceTable> SalesInvoiceTables { get; set; } = new List<SalesInvoiceTable>();

    public virtual ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();

    public virtual ICollection<SalesQuotationTable> SalesQuotationTables { get; set; } = new List<SalesQuotationTable>();

    public virtual VendTable? Vend { get; set; }
}
