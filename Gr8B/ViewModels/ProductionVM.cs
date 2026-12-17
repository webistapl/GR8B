using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.ViewModels;

public class ProductionOperationForm
{
    public int? OperationNo { get; set; }
    public string? Name { get; set; }
    public decimal? PlannedHours { get; set; }
}

public class ProductionComponentForm
{
    public long? ItemId { get; set; }
    public decimal? Qty { get; set; }
}

public class ProductionOrderInput
{
    public Guid RequestKey { get; set; }
    public long? ProjectId { get; set; }
    public long? ItemId { get; set; }
    public decimal? Qty { get; set; }
    public long? SalesOrderLineId { get; set; }
    public long? TemplateId { get; set; }
    public DateOnly? PlannedStart { get; set; }
    public DateOnly? PlannedEnd { get; set; }
    public long? ResponsibleEmployeeId { get; set; }
    public List<ProductionOperationForm> Operations { get; set; } = new();
    public List<ProductionComponentForm> Components { get; set; } = new();
}

public class ProductionOrderFormVM
{
    public ProductionOrderInput Input { get; set; } = new();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public IReadOnlyList<SelectListItem> Projects { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Items { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> SalesLines { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Templates { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<SelectListItem> Employees { get; set; } = Array.Empty<SelectListItem>();
}

public class ProductionOrderRowVM
{
    public long Id { get; set; }
    public string No { get; set; } = "";
    public string Status { get; set; } = "";
    public string Item { get; set; } = "";
    public decimal Qty { get; set; }
    public string Project { get; set; } = "";
    public DateOnly PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }
}

public class ProductionOrderDetailsVM
{
    public long Id { get; set; }
    public uint Version { get; set; }
    public string StatusCode { get; set; } = "";
    public string No { get; set; } = "";
    public string Status { get; set; } = "";
    public string? StatusReason { get; set; }
    public string Project { get; set; } = "";
    public string Item { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Qty { get; set; }
    public string Source { get; set; } = "";
    public string Template { get; set; } = "";
    public DateOnly PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }
    public string Responsible { get; set; } = "";
    public IReadOnlyList<(int No, string Name, decimal Hours)> Operations { get; set; } = Array.Empty<(int, string, decimal)>();
    public IReadOnlyList<(int No, string Item, string Unit, decimal Qty)> Components { get; set; } = Array.Empty<(int, string, string, decimal)>();
    public IReadOnlyList<string> History { get; set; } = Array.Empty<string>();
    public Gr8B.Engine.ProductionSummary? Summary { get; set; }
    public IReadOnlyList<ProductionReportRowVM> Reports { get; set; } = Array.Empty<ProductionReportRowVM>();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}

public class ProductionReportRowVM
{
    public long Id { get; set; }
    public bool IsOutput { get; set; }
    public DateOnly Date { get; set; }
    public DateTime Moment { get; set; }
    public string Account { get; set; } = "";
    public string Text { get; set; } = "";
    public string Status { get; set; } = "";
    public bool Pending { get; set; }
    public bool Approved { get; set; }
    public string? ReversalReason { get; set; }
}

public class ProductionTemplateInput
{
    public long? ItemId { get; set; }
    public string? Name { get; set; }
    public decimal? BaseQty { get; set; } = 1m;
    public List<ProductionOperationForm> Operations { get; set; } = new();
    public List<ProductionComponentForm> Components { get; set; } = new();
}

public class ProductionTemplateFormVM
{
    public ProductionTemplateInput Input { get; set; } = new();
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
    public IReadOnlyList<SelectListItem> Items { get; set; } = Array.Empty<SelectListItem>();
}

public class ProductionTemplateRowVM
{
    public long Id { get; set; }
    public string Item { get; set; } = "";
    public int VersionNo { get; set; }
    public string Name { get; set; } = "";
    public decimal BaseQty { get; set; }
    public bool IsActive { get; set; }
    public int Operations { get; set; }
    public int Components { get; set; }
}
