using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels;

/// <summary>Wejście formularza dokumentu roboczego rozliczenia (OP-06). Numer, kwoty, autor i waluta pochodzą z serwera.</summary>
public class SettlementDraftInput
{
    public long OrderId { get; set; }
    public Guid RequestKey { get; set; }

    [Required(ErrorMessage = "Podaj proponowaną datę dokumentu.")]
    public DateOnly? ProposedDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public List<SettlementDraftLineForm> Lines { get; set; } = new();
}

public class SettlementDraftLineForm
{
    public long FulfillmentLineId { get; set; }
    public bool Selected { get; set; }
    public decimal? Qty { get; set; }
}

public class SettlementDraftFormVM
{
    public SettlementDraftInput Input { get; set; } = new();
    public string OrderNumber { get; set; } = "";
    public IReadOnlyList<Gr8B.Engine.SettleableLine> Rows { get; set; } = Array.Empty<Gr8B.Engine.SettleableLine>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class SettlementDraftRowVM
{
    public long Id { get; set; }
    public string Number { get; set; } = "";
    public string Status { get; set; } = "";
    public DateOnly ProposedDate { get; set; }
    public decimal NetAmount { get; set; }
    public string By { get; set; } = "";
    public IReadOnlyList<string> Lines { get; set; } = Array.Empty<string>();

    /// <summary>Rozbieżności z bieżącym stanem źródeł (TSK-034); pusta lista oznacza szkic aktualny na czas odczytu.</summary>
    public IReadOnlyList<string> Issues { get; set; } = Array.Empty<string>();
}

public class SettlementDraftListVM
{
    public long OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string Currency { get; set; } = "";
    public IReadOnlyList<SettlementDraftRowVM> Drafts { get; set; } = Array.Empty<SettlementDraftRowVM>();
}
