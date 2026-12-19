using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.ViewModels;

/// <summary>Wejście formularza zlecenia pracy. Numer, stan, autor i czasy ustala serwer.</summary>
public class WorkOrderInput
{
    public long? Id { get; set; }
    public uint Version { get; set; }
    public Guid RequestKey { get; set; }

    [Required(ErrorMessage = "Wybierz projekt.")]
    public long? ProjectId { get; set; }

    [Required(ErrorMessage = "Podaj nazwę zadania."), StringLength(200)]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Podaj zakres zadania."), StringLength(2000)]
    public string? Scope { get; set; }

    [Required(ErrorMessage = "Wskaż odpowiedzialnego.")]
    public long? ResponsibleEmployeeId { get; set; }

    [Required(ErrorMessage = "Podaj termin rozpoczęcia.")]
    public DateOnly? PlannedStart { get; set; }

    [Required(ErrorMessage = "Podaj termin zakończenia.")]
    public DateOnly? PlannedEnd { get; set; }

    public decimal? PlannedHours { get; set; }
    public long? SalesOrderLineId { get; set; }

    /// <summary>Opcjonalna operacja zlecenia produkcyjnego tego samego projektu (OP11-B); wyklucza pozycję sprzedaży.</summary>
    public long? ProductionOperationId { get; set; }
}

public class WorkOrderFormVM
{
    public WorkOrderInput Input { get; set; } = new();
    public string? WorkOrderNo { get; set; }
    public IReadOnlyList<SelectListItem> Projects { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Employees { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> SourceLines { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> ProductionOperations { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class WorkOrderRowVM
{
    public long Id { get; set; }
    public string No { get; set; } = "";
    public string Name { get; set; } = "";
    public string Project { get; set; } = "";
    public string Status { get; set; } = "";
    public string Responsible { get; set; } = "";
    public DateOnly PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }
}

public class WorkOrderDetailsVM
{
    public long Id { get; set; }
    public uint Version { get; set; }
    public string No { get; set; } = "";
    public string Name { get; set; } = "";
    public string Scope { get; set; } = "";
    public string Project { get; set; } = "";
    public string Source { get; set; } = "";
    public string Responsible { get; set; } = "";
    public string Status { get; set; } = "";
    public string? StatusReason { get; set; }
    public DateOnly PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }
    public decimal? PlannedHours { get; set; }
    public bool CanExecute { get; set; }
    public IReadOnlyList<string> History { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}
