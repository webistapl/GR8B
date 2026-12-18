using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.ViewModels;

/// <summary>Wejście formularza potwierdzenia zamówienia (OP-02). Wynik, numery i stany ustala serwer.</summary>
public class OrderConfirmInput
{
    public long OrderId { get; set; }

    /// <summary>Token wersji zamówienia z chwili otwarcia formularza.</summary>
    public uint Version { get; set; }

    /// <summary>Klucz idempotencji generowany przy otwarciu formularza.</summary>
    public Guid RequestKey { get; set; }

    [Required(ErrorMessage = "Podaj datę potwierdzenia.")]
    public DateOnly? ConfirmationDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>„existing” albo „new”.</summary>
    public string? ProjectMode { get; set; }

    public long? ExistingProjectId { get; set; }

    [StringLength(100)]
    public string? NewProjectName { get; set; }
    public long? NewProjectManagerId { get; set; }
    public long? NewProjectPriorityId { get; set; }
    public DateOnly? NewProjectStart { get; set; }
    public DateOnly? NewProjectEnd { get; set; }
}

public class OrderConfirmVM
{
    public OrderConfirmInput Input { get; set; } = new();
    public string OrderNumber { get; set; } = "";

    /// <summary>Ponowne potwierdzenie zmienionych warunków: projekt i klient pozostają z poprzedniej wersji.</summary>
    public bool IsRevision { get; set; }
    public string CustomerName { get; set; } = "";
    public string CurrencyCode { get; set; } = "";
    public decimal Total { get; set; }
    public IReadOnlyList<OrderConfirmLineVM> Lines { get; set; } = Array.Empty<OrderConfirmLineVM>();
    public IReadOnlyList<SelectListItem> Projects { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Managers { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Priorities { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class OrderConfirmLineVM
{
    public int LineNumber { get; set; }
    public string Item { get; set; } = "";
    public decimal Qty { get; set; }
    public string Unit { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

public class RemainderLineVM
{
    public long LineId { get; set; }
    public int LineNumber { get; set; }
    public decimal Ordered { get; set; }
    public decimal Accepted { get; set; }
    public decimal Cancelled { get; set; }
    public uint Version { get; set; }
    public decimal Open => Ordered - Accepted - Cancelled;
}
