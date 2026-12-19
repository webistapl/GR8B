using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.ViewModels;

/// <summary>Wejście formularza zamówienia zakupu. Numer, stan, autor, jednostki i kwoty pozycji ustala serwer.</summary>
public class PurchaseOrderInput
{
    public long? Id { get; set; }
    public uint Version { get; set; }
    public Guid RequestKey { get; set; }

    [Required(ErrorMessage = "Wybierz dostawcę.")]
    public long? VendorId { get; set; }

    [Required(ErrorMessage = "Wybierz projekt.")]
    public long? ProjectId { get; set; }

    [Required(ErrorMessage = "Wybierz walutę.")]
    public long? CurrencyId { get; set; }

    public DateOnly? DeliveryDate { get; set; }

    [StringLength(50)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? Memo { get; set; }

    public List<PurchaseLineForm> Lines { get; set; } = new();
}

public class PurchaseLineForm
{
    public long? LineId { get; set; }
    public long? ItemId { get; set; }
    public decimal? Qty { get; set; }
    public decimal? Price { get; set; }
    public decimal? DiscountPercent { get; set; }
    public decimal? DiscountAmount { get; set; }
    public long? SourceSalesLineId { get; set; }
    public DateOnly? DeliveryDate { get; set; }
}

public class PurchaseOrderFormVM
{
    public PurchaseOrderInput Input { get; set; } = new();
    public string? Number { get; set; }
    public IReadOnlyList<SelectListItem> Vendors { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Projects { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Currencies { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Items { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Demands { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class PurchaseOrderRowVM
{
    public long Id { get; set; }
    public string Number { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string Project { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
}

public class PurchaseLineRowVM
{
    public long Id { get; set; }
    public int No { get; set; }
    public string Item { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal Cancelled { get; set; }
    public decimal Received { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
    public string Source { get; set; } = "";
}

public class PurchaseOrderDetailsVM
{
    public long Id { get; set; }
    public uint Version { get; set; }
    public int StatusCode { get; set; }
    public string Number { get; set; } = "";
    public string Status { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string Project { get; set; } = "";
    public string Currency { get; set; } = "";
    public string? Description { get; set; }
    public string? Memo { get; set; }
    public decimal Total { get; set; }
    public int ConfirmedVersions { get; set; }
    public IReadOnlyList<PurchaseLineRowVM> Lines { get; set; } = Array.Empty<PurchaseLineRowVM>();
    public IReadOnlyList<string> History { get; set; } = Array.Empty<string>();
    public IReadOnlyList<PurchaseReceiptRowVM> Receipts { get; set; } = Array.Empty<PurchaseReceiptRowVM>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class PurchaseReceiptRowVM
{
    public long Id { get; set; }
    public int LineNo { get; set; }
    public decimal Qty { get; set; }
    public DateOnly Date { get; set; }
    public string? DocumentRef { get; set; }
    public string Account { get; set; } = "";
    public bool Reversed { get; set; }
}

public class PurchaseMeasuresVM
{
    public string Project { get; set; } = "";
    public IReadOnlyList<Gr8B.Engine.PurchaseMeasureRow> Rows { get; set; } = Array.Empty<Gr8B.Engine.PurchaseMeasureRow>();
}
