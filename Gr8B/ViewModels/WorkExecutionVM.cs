using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.ViewModels;

/// <summary>Wejście formularza karty wykonania. Numer, stan, autor wpisu i czasy ustala serwer.</summary>
public class WorkExecutionInput
{
    public long WorkOrderId { get; set; }
    public long? CardId { get; set; }
    public uint Version { get; set; }
    public Guid RequestKey { get; set; }

    [Required(ErrorMessage = "Wskaż wykonawcę.")]
    public long? ExecutorEmployeeId { get; set; }

    [Required(ErrorMessage = "Podaj datę pracy.")]
    public DateOnly? WorkDate { get; set; }

    [Required(ErrorMessage = "Podaj czas pracy w godzinach.")]
    public decimal? Hours { get; set; }

    public decimal? Qty { get; set; }

    [StringLength(20)]
    public string? UnitCode { get; set; }

    [Required(ErrorMessage = "Podaj wynik pracy."), StringLength(1000)]
    public string? Result { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }
}

public class WorkExecutionFormVM
{
    public WorkExecutionInput Input { get; set; } = new();
    public string WorkOrderNo { get; set; } = "";
    public IReadOnlyList<SelectListItem> Employees { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class WorkExecutionRowVM
{
    public long Id { get; set; }
    public uint Version { get; set; }
    public int No { get; set; }
    public string Status { get; set; } = "";
    public string? StatusReason { get; set; }
    public string Executor { get; set; } = "";
    public string Author { get; set; } = "";
    public DateOnly WorkDate { get; set; }
    public decimal Hours { get; set; }
    public string Quantity { get; set; } = "";
    public string Result { get; set; } = "";
    public string? ReversalReason { get; set; }
    public IReadOnlyList<string> History { get; set; } = Array.Empty<string>();
}

public class WorkExecutionListVM
{
    public long WorkOrderId { get; set; }
    public string WorkOrderNo { get; set; } = "";
    public string WorkOrderStatus { get; set; } = "";
    public decimal ApprovedHours { get; set; }
    public decimal? PlannedHours { get; set; }
    public int UnresolvedCards { get; set; }
    public bool CanAdd { get; set; }
    public IReadOnlyList<WorkExecutionRowVM> Cards { get; set; } = Array.Empty<WorkExecutionRowVM>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}
