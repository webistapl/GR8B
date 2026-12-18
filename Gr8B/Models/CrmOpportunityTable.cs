using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CrmOpportunityTable
{
    [Key]
    public long RecId { get; set; }

    public string Title { get; set; } = null!;

    /// <summary>Klient lub potencjalny klient tej samej spółki (złożony FK DataAreaId + CustId).</summary>
    public long CustId { get; set; }

    public long? LeadId { get; set; }

    /// <summary>Kwota szansy (netto) w walucie <see cref="CurrencyId"/>; prognoza, nie suma zamówień.</summary>
    public decimal? EstRevenue { get; set; }

    /// <summary>Przewidywana data zamknięcia (data biznesowa).</summary>
    public DateOnly? ExpectedCloseDate { get; set; }

    public long StageId { get; set; }

    /// <summary>Osoba odpowiedzialna (pracownik); wymagana dla szansy.</summary>
    public long ResponsibleId { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    /// <summary>Kontakt klienta szansy; baza wymaga, by należał do tego samego klienta i spółki.</summary>
    public long? ContactPersonRecId { get; set; }

    public virtual CrmContactPerson? ContactPersonRec { get; set; }

    public virtual CustTable Cust { get; set; } = null!;

    public virtual CrmLeadTable? Lead { get; set; }

    public virtual Employee Responsible { get; set; } = null!;

    public virtual CrmOpportunityStageTable Stage { get; set; } = null!;

    public virtual CurrencyTable? Currency { get; set; }

    public virtual ICollection<CrmActivityTable> Activities { get; set; } = new List<CrmActivityTable>();

    public virtual ICollection<CrmOpportunityStageHistory> StageHistory { get; set; } = new List<CrmOpportunityStageHistory>();
}
