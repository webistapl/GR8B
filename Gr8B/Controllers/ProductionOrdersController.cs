using Gr8B.Companies;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers;

/// <summary>Zlecenia produkcyjne projektu (US-024 / OP-11) w aktywnej spółce. Prawa: Production.Plan (tworzenie, plan, anulowanie) i Production.Release.</summary>
[Authorize]
[RequireCompany]
public class ProductionOrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly IProductionService _service;
    private readonly IProductionExecutionService _execution;
    private readonly IOperationRightService _rights;
    private readonly IUserContextService _userContext;
    private readonly ICompanyContext _company;

    public ProductionOrdersController(AppDbContext db, IProductionService service, IProductionExecutionService execution, IOperationRightService rights, IUserContextService userContext, ICompanyContext company)
    {
        _db = db;
        _service = service;
        _execution = execution;
        _rights = rights;
        _userContext = userContext;
        _company = company;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long? projectId)
    {
        var code = await _company.CodeAsync();
        var query = _db.ProductionOrders.AsNoTracking().InCompany(code);
        if (projectId != null) query = query.Where(o => o.ProjectRecId == projectId);
        var rows = await query.OrderByDescending(o => o.RecId).Select(o => new ProductionOrderRowVM
        {
            Id = o.RecId, No = o.OrderNo, Status = ProductionStatuses.Label(o.Status), Qty = o.Qty, PlannedStart = o.PlannedStart, PlannedEnd = o.PlannedEnd,
            Item = _db.InventTables.InCompany(code).Where(i => i.RecId == o.ItemId).Select(i => i.ItemId).FirstOrDefault() ?? "",
            Project = _db.ProjTables.Where(p => p.RecId == o.ProjectRecId).Select(p => p.ProjName).FirstOrDefault() ?? ""
        }).ToListAsync();
        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        var vm = await DetailsAsync(id, Array.Empty<string>());
        return vm == null ? NotFound() : View(vm);
    }

    [HttpGet]
    [RequireOperationRight(OperationRights.ProductionPlan)]
    public async Task<IActionResult> Create(long? projectId)
        => View("Form", await FormAsync(new ProductionOrderInput
        {
            RequestKey = Guid.NewGuid(), ProjectId = projectId, PlannedStart = DateOnly.FromDateTime(DateTime.UtcNow), PlannedEnd = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7),
            Operations = Enumerable.Range(0, 3).Select(_ => new ProductionOperationForm()).ToList(), Components = Enumerable.Range(0, 3).Select(_ => new ProductionComponentForm()).ToList()
        }, Array.Empty<string>()));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionPlan)]
    public async Task<IActionResult> Create(ProductionOrderInput input)
    {
        if (!ModelState.IsValid || input.ProjectId == null || input.ItemId == null || input.Qty == null || input.PlannedStart == null || input.PlannedEnd == null || input.ResponsibleEmployeeId == null)
            return await FormErrorAsync(input, new[] { "Wypełnij projekt, wyrób, ilość, terminy i odpowiedzialnego." }, StatusCodes.Status400BadRequest);
        var ops = input.Operations.Where(o => o.OperationNo != null || !string.IsNullOrWhiteSpace(o.Name) || o.PlannedHours != null).ToList();
        if (ops.Any(o => o.OperationNo == null || string.IsNullOrWhiteSpace(o.Name)))
            return await FormErrorAsync(input, new[] { "Każda wypełniona operacja wymaga numeru i nazwy." }, StatusCodes.Status400BadRequest);
        var comps = input.Components.Where(c => c.ItemId != null || c.Qty != null).ToList();
        if (comps.Any(c => c.ItemId == null || c.Qty == null))
            return await FormErrorAsync(input, new[] { "Każdy wypełniony komponent wymaga kartoteki i ilości." }, StatusCodes.Status400BadRequest);
        var result = await _service.CreateAsync(new CreateProductionCommand(await _company.CodeAsync(), input.RequestKey, input.ProjectId.Value, input.ItemId.Value, input.Qty.Value,
            input.SalesOrderLineId, input.TemplateId, input.PlannedStart.Value, input.PlannedEnd.Value, input.ResponsibleEmployeeId.Value,
            ops.Select(o => new TemplateOperationInput(o.OperationNo!.Value, o.Name!, o.PlannedHours ?? 0m)).ToList(),
            comps.Select(c => new TemplateComponentInput(c.ItemId!.Value, c.Qty!.Value)).ToList(),
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        if (result.Success) return RedirectToAction(nameof(Details), new { id = result.Id });
        return await FormErrorAsync(input, result.Errors, StatusFor(result.Outcome));
    }

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionPlan)]
    public Task<IActionResult> Plan(long id, uint version) => ActAsync(id, ProductionAction.Plan, version, null);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionRelease)]
    public Task<IActionResult> Release(long id, uint version) => ActAsync(id, ProductionAction.Release, version, null);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionPlan)]
    public Task<IActionResult> Cancel(long id, uint version, string? reason) => ActAsync(id, ProductionAction.Cancel, version, reason);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionApprove)]
    public Task<IActionResult> Complete(long id, uint version, string? reason) => ActAsync(id, ProductionAction.Complete, version, reason);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionApprove)]
    public Task<IActionResult> Close(long id, uint version) => ActAsync(id, ProductionAction.Close, version, null);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionReport)]
    public async Task<IActionResult> ReportOperation(long id, long operationId, decimal? hours, DateOnly? reportDate, bool isFinal, string? notes, Guid requestKey)
        => await ExecAsync(id, hours == null
            ? new ProductionResult(WorkOrderOutcome.Invalid, null, null, new[] { "Podaj godziny." })
            : await _execution.ReportOperationAsync(new ReportOperationCommand(await _company.CodeAsync(), id, operationId, reportDate ?? Today(), hours.Value, isFinal, notes, requestKey,
                await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionReport)]
    public async Task<IActionResult> ReportOutput(long id, decimal? goodQty, decimal? scrapQty, string? scrapReason, DateOnly? reportDate, string? notes, Guid requestKey)
        => await ExecAsync(id, await _execution.ReportOutputAsync(new ReportOutputCommand(await _company.CodeAsync(), id, reportDate ?? Today(), goodQty ?? 0m, scrapQty ?? 0m, scrapReason, notes, requestKey,
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted));

    /// <summary>Decyzja kierownika o wyniku. Przyjęcie nadwyżki ponad zlecenie wymaga dodatkowo prawa Production.Surplus.</summary>
    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionApprove)]
    public async Task<IActionResult> DecideOutput(long id, long reportId, bool approve, bool acceptSurplus, string? reason)
    {
        var code = await _company.CodeAsync();
        var actor = _userContext.RequireActor();
        if (acceptSurplus && !await _rights.HasAsync(actor.AccountId, code, OperationRights.ProductionSurplus, HttpContext.RequestAborted))
            return StatusCode(StatusCodes.Status403Forbidden);
        return await ExecAsync(id, await _execution.DecideOutputAsync(new DecideOutputCommand(code, reportId, approve, acceptSurplus, reason,
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), actor.AccountId), HttpContext.RequestAborted));
    }

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionReverse)]
    public async Task<IActionResult> ReverseReport(long id, long reportId, bool isOutput, string? reason)
        => await ExecAsync(id, await _execution.ReverseAsync(new ReverseProductionReportCommand(await _company.CodeAsync(), reportId, isOutput, reason,
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted));

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);

    private async Task<IActionResult> ExecAsync(long id, ProductionResult result)
    {
        if (result.Success) return RedirectToAction(nameof(Details), new { id });
        if (result.Outcome == WorkOrderOutcome.NotFound) return NotFound();
        _db.ChangeTracker.Clear();
        var vm = await DetailsAsync(id, result.Errors);
        if (vm == null) return NotFound();
        Response.StatusCode = StatusFor(result.Outcome);
        return View("Details", vm);
    }

    private async Task<IActionResult> ActAsync(long id, ProductionAction action, uint version, string? reason)
    {
        var result = await _service.TransitionAsync(action, new ProductionActionCommand(await _company.CodeAsync(), id, version, reason,
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        if (result.Success) return RedirectToAction(nameof(Details), new { id });
        if (result.Outcome == WorkOrderOutcome.NotFound) return NotFound();
        _db.ChangeTracker.Clear();
        var vm = await DetailsAsync(id, result.Errors);
        if (vm == null) return NotFound();
        Response.StatusCode = StatusFor(result.Outcome);
        return View("Details", vm);
    }

    private static int StatusFor(WorkOrderOutcome outcome) => outcome switch
    {
        WorkOrderOutcome.Conflict => StatusCodes.Status409Conflict,
        WorkOrderOutcome.NotFound => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status400BadRequest
    };

    private async Task<IActionResult> FormErrorAsync(ProductionOrderInput input, IReadOnlyList<string> errors, int status)
    {
        _db.ChangeTracker.Clear();
        Response.StatusCode = status;
        return View("Form", await FormAsync(input, errors));
    }

    private async Task<ProductionOrderFormVM> FormAsync(ProductionOrderInput input, IReadOnlyList<string> errors)
    {
        var code = await _company.CodeAsync();
        var confirmed = await _db.SalesOrderStatuses.AsNoTracking().Where(s => s.StatusCode == OrderStatusCodes.Confirmed).Select(s => (long?)s.RecId).FirstOrDefaultAsync();
        var salesLines = new List<SelectListItem>();
        if (input.ProjectId != null)
            salesLines = (await _db.SalesOrderLines.AsNoTracking()
                .Where(l => l.SalesOrder.DataAreaId == code && l.SalesOrder.ProjId == input.ProjectId && l.SalesOrder.SalesOrderStatus == confirmed && l.SalesLineStatus != SalesOrderConfirmationService.CancelledLineStatus)
                .OrderBy(l => l.SalesOrder.SalesOrderId).ThenBy(l => l.LineNumber)
                .Select(l => new { l.RecId, Label = l.SalesOrder.SalesOrderId + " / poz. " + l.LineNumber + " (" + l.Item.ItemId + ", " + (l.Qty - l.QtyCancelled) + ")" }).ToListAsync())
                .Select(l => new SelectListItem(l.Label, l.RecId.ToString())).ToList();
        return new ProductionOrderFormVM
        {
            Input = input, Errors = errors, SalesLines = salesLines,
            Projects = await _db.ProjTables.AsNoTracking().InCompany(code).Where(p => p.IsActive).OrderBy(p => p.ProjName).Select(p => new SelectListItem(p.ProjId + " - " + p.ProjName, p.RecId.ToString())).ToListAsync(),
            Items = await _db.InventTables.AsNoTracking().InCompany(code).Where(i => i.IsActive).OrderBy(i => i.ItemId).Select(i => new SelectListItem(i.ItemId + " - " + i.ItemName, i.RecId.ToString())).ToListAsync(),
            Templates = await _db.ProductionTemplates.AsNoTracking().InCompany(code).Where(t => t.IsActive).OrderBy(t => t.ItemId).ThenBy(t => t.VersionNo)
                .Select(t => new SelectListItem(_db.InventTables.InCompany(code).Where(i => i.RecId == t.ItemId).Select(i => i.ItemId).FirstOrDefault() + " v" + t.VersionNo + " - " + t.Name, t.RecId.ToString())).ToListAsync(),
            Employees = await _db.Employees.AsNoTracking().OrderBy(e => e.LastName).ThenBy(e => e.FirstName).Select(e => new SelectListItem(e.FirstName + " " + e.LastName, e.RecId.ToString())).ToListAsync()
        };
    }

    private async Task<ProductionOrderDetailsVM?> DetailsAsync(long id, IReadOnlyList<string> errors)
    {
        var code = await _company.CodeAsync();
        var o = await _db.ProductionOrders.AsNoTracking().InCompany(code).Include(x => x.Operations).Include(x => x.Components).FirstOrDefaultAsync(x => x.RecId == id);
        if (o == null) return null;
        var itemIds = o.Components.Select(c => c.ItemId).Append(o.ItemId).Distinct().ToList();
        var items = await _db.InventTables.AsNoTracking().InCompany(code).Where(i => itemIds.Contains(i.RecId)).ToDictionaryAsync(i => i.RecId, i => i.ItemId + " - " + i.ItemName);
        var units = await _db.UnitTables.AsNoTracking().ToDictionaryAsync(u => u.RecId, u => u.UnitId);
        string source = "bez zapotrzebowania sprzedaży";
        if (o.SalesOrderLineRecId != null)
            source = await _db.SalesOrderLines.AsNoTracking().Where(l => l.RecId == o.SalesOrderLineRecId).Select(l => l.SalesOrder.SalesOrderId + " / poz. " + l.LineNumber).FirstOrDefaultAsync() ?? "";
        var template = o.TemplateRecId == null ? "plan ręczny"
            : await _db.ProductionTemplates.AsNoTracking().Where(t => t.RecId == o.TemplateRecId).Select(t => t.Name + " v" + t.VersionNo).FirstOrDefaultAsync() ?? "";
        var history = (await _db.ProductionOrderStatusChanges.AsNoTracking().Where(c => c.ProductionOrderRecId == id).OrderBy(c => c.RecId).ToListAsync())
            .Select(c => $"{c.ChangedDateTime:yyyy-MM-dd HH:mm} UTC, {c.Action}: {c.FromStatus ?? "-"} → {c.ToStatus}{(c.Reason != null ? " (" + c.Reason + ")" : "")} — {c.ChangedByAccount}").ToList();
        return new ProductionOrderDetailsVM
        {
            Id = o.RecId, Version = o.Version, StatusCode = o.Status, No = o.OrderNo, Status = ProductionStatuses.Label(o.Status), StatusReason = o.StatusReason,
            Project = await _db.ProjTables.AsNoTracking().Where(p => p.RecId == o.ProjectRecId).Select(p => p.ProjId + " - " + p.ProjName).FirstOrDefaultAsync() ?? "",
            Item = items.GetValueOrDefault(o.ItemId, ""), Unit = units.GetValueOrDefault(o.UnitId, ""), Qty = o.Qty, Source = source, Template = template,
            PlannedStart = o.PlannedStart, PlannedEnd = o.PlannedEnd,
            Responsible = await _db.Employees.AsNoTracking().Where(e => e.RecId == o.ResponsibleEmployeeId).Select(e => e.FirstName + " " + e.LastName).FirstOrDefaultAsync() ?? "",
            Operations = o.Operations.OrderBy(x => x.OperationNo).Select(x => (x.OperationNo, x.Name, x.PlannedHours)).ToList(),
            Components = o.Components.OrderBy(x => x.LineNo).Select(x => (x.LineNo, items.GetValueOrDefault(x.ItemId, ""), units.GetValueOrDefault(x.UnitId, ""), x.QtyRequired)).ToList(),
            History = history, Errors = errors, Summary = await _execution.SummaryAsync(code, id), Reports = await ReportRowsAsync(id)
        };
    }

    private async Task<IReadOnlyList<ProductionReportRowVM>> ReportRowsAsync(long id)
    {
        var ops = await _db.ProductionOperationReports.AsNoTracking().Where(r => r.ProductionOrderRecId == id).ToListAsync();
        var opNames = await _db.ProductionOrderOperations.AsNoTracking().Where(o => o.ProductionOrderRecId == id).ToDictionaryAsync(o => o.RecId, o => o.OperationNo + " " + o.Name);
        var outs = await _db.ProductionOutputReports.AsNoTracking().Where(r => r.ProductionOrderRecId == id).ToListAsync();
        var reversed = await _db.ProductionReportReversals.AsNoTracking().Where(v => v.OperationReportRecId != null || v.OutputReportRecId != null).Select(v => new { v.OperationReportRecId, v.OutputReportRecId, v.Reason }).ToListAsync();
        var rows = ops.Select(r => new ProductionReportRowVM
        {
            Id = r.RecId, IsOutput = false, Date = r.ReportDate, Account = r.ReportedByAccount, Moment = r.ReportedDateTime,
            Text = $"operacja {opNames.GetValueOrDefault(r.OperationRecId, "")}: {r.Hours:0.##} godz.{(r.IsFinal ? ", zakończona" : "")}", Status = "Zgłoszone",
            ReversalReason = reversed.FirstOrDefault(v => v.OperationReportRecId == r.RecId)?.Reason
        }).Concat(outs.Select(r => new ProductionReportRowVM
        {
            Id = r.RecId, IsOutput = true, Date = r.ReportDate, Account = r.ReportedByAccount, Moment = r.ReportedDateTime,
            Text = $"wynik: dobre {r.GoodQty:0.####}, braki {r.ScrapQty:0.####}{(r.ScrapReason != null ? " (" + r.ScrapReason + ")" : "")}{(r.SurplusQty > 0 ? ", nadwyżka " + r.SurplusQty.ToString("0.####") : "")}",
            Status = ProductionReportStatuses.Label(r.Status) + (r.DecidedByAccount != null ? $" ({r.DecidedByAccount})" : ""), Pending = r.Status == ProductionReportStatuses.Reported, Approved = r.Status == ProductionReportStatuses.Approved,
            ReversalReason = reversed.FirstOrDefault(v => v.OutputReportRecId == r.RecId)?.Reason
        }));
        return rows.OrderBy(r => r.Moment).ToList();
    }
}
