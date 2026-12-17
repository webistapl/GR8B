using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels;

/// <summary>Wejście formularza potwierdzenia realizacji (OP-03). Numer wpisu, autor i czas ustala serwer.</summary>
public class FulfillmentInput
{
    public long OrderId { get; set; }
    public Guid RequestKey { get; set; }

    [Required(ErrorMessage = "Podaj datę dostawy lub wykonania.")]
    public DateOnly? ActualDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public List<FulfillmentLineForm> Lines { get; set; } = new();
}

public class FulfillmentLineForm
{
    public long OrderLineId { get; set; }
    public bool Selected { get; set; }
    public decimal? Qty { get; set; }
    public string? Kind { get; set; }
    public string? DeliveryPlace { get; set; }
    public string? ProofReference { get; set; }
    public string? ServiceDescription { get; set; }
    public string? AcceptedByPerson { get; set; }
}

public class FulfillmentLineRowVM
{
    public long OrderLineId { get; set; }
    public int LineNumber { get; set; }
    public string Item { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Ordered { get; set; }
    public decimal Cancelled { get; set; }
    public decimal Accepted { get; set; }
    public decimal Open => Math.Max(0m, Ordered - Cancelled - Accepted);
}

public class FulfillmentFormVM
{
    public FulfillmentInput Input { get; set; } = new();
    public string OrderNumber { get; set; } = "";
    public IReadOnlyList<FulfillmentLineRowVM> Rows { get; set; } = Array.Empty<FulfillmentLineRowVM>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class FulfillmentListVM
{
    public long OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public IReadOnlyList<FulfillmentEntryVM> Entries { get; set; } = Array.Empty<FulfillmentEntryVM>();
}

public class FulfillmentEntryVM
{
    public int No { get; set; }
    public DateOnly ActualDate { get; set; }
    public string By { get; set; } = "";
    public string? Notes { get; set; }
    public IReadOnlyList<FulfillmentEntryLineVM> Lines { get; set; } = Array.Empty<FulfillmentEntryLineVM>();
}

public class FulfillmentEntryLineVM
{
    public long Id { get; set; }
    public string Text { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal Reversed { get; set; }
    public decimal Reversible => Qty - Reversed;
    public IReadOnlyList<string> Reversals { get; set; } = Array.Empty<string>();
}

public class ReverseInput
{
    public long OrderId { get; set; }
    public long FulfillmentLineId { get; set; }
    public Guid RequestKey { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Podaj ilość do odwrócenia.")]
    public decimal? Qty { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Podaj powód odwrócenia."), System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Reason { get; set; }
}

public class ReverseFormVM
{
    public ReverseInput Input { get; set; } = new();
    public string OrderNumber { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Reversible { get; set; }
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}
