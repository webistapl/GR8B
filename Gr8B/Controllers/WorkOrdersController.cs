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

/// <summary>Zlecenia pracy projektu (US-026 / OP-11) w aktywnej spółce.</summary>
[Authorize(Roles = "Sprzedaż,Admin")]
[RequireCompany]
public class WorkOrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWorkOrderService _service;
    private readonly IUserContextService _userContext;
    private readonly ICompanyContext _company;

    public WorkOrdersController(AppDbContext db, IWorkOrderService service, IUserContextService userContext, ICompanyContext company)
    {
        _db = db;
        _service = service;
        _userContext = userContext;
        _company = company;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long? projectId)
    {
        var code = await _company.CodeAsync();
        var query = _db.WorkOrders.AsNoTracking().InCompany(code);
        if (projectId != null) query = query.Where(w => w.ProjectRecId == projectId);
        var rows = await query.OrderByDescending(w => w.RecId).Select(w => new WorkOrderRowVM
        {
            Id = w.RecId, No = w.WorkOrderNo, Name = w.Name, Status = w.Status, PlannedStart = w.PlannedStart, PlannedEnd = w.PlannedEnd,
            Project = _db.ProjTables.Where(p => p.RecId == w.ProjectRecId).Select(p => p.ProjName).FirstOrDefault() ?? "",
            Responsible = _db.Employees.Where(e => e.RecId == w.ResponsibleEmployeeId).Select(e => e.FirstName + " " + e.LastName).FirstOrDefault() ?? ""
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
    [RequireOperationRight(OperationRights.ProjectMaintain)]
    public async Task<IActionResult> Create(long? projectId)
        => View("Form", await FormAsync(new WorkOrderInput { RequestKey = Guid.NewGuid(), ProjectId = projectId, PlannedStart = DateOnly.FromDateTime(DateTime.UtcNow), PlannedEnd = DateOnly.FromDateTime(DateTime.UtcNow) }, null, Array.Empty<string>()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.ProjectMaintain)]
    public async Task<IActionResult> Create(WorkOrderInput input)
    {
        if (!ModelState.IsValid)
            return await FormErrorAsync(input, null, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList(), StatusCodes.Status400BadRequest);
        var result = await _service.CreateAsync(new CreateWorkOrderCommand(await _company.CodeAsync(), input.RequestKey, ToDraft(input),
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        return result.Success ? RedirectToAction(nameof(Details), new { id = result.WorkOrderId }) : await FormErrorAsync(input, null, result.Errors, StatusFor(result.Outcome));
    }

    [HttpGet]
    [RequireOperationRight(OperationRights.ProjectMaintain)]
    public async Task<IActionResult> Edit(long id)
    {
        var w = await _db.WorkOrders.AsNoTracking().InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(x => x.RecId == id);
        if (w == null) return NotFound();
        if (!WorkOrderRules.IsEditable(w.Status)) return RedirectToAction(nameof(Details), new { id });
        return View("Form", await FormAsync(new WorkOrderInput
        {
            Id = w.RecId, Version = w.Version, ProjectId = w.ProjectRecId, Name = w.Name, Scope = w.Scope, ResponsibleEmployeeId = w.ResponsibleEmployeeId,
            PlannedStart = w.PlannedStart, PlannedEnd = w.PlannedEnd, PlannedHours = w.PlannedHours, SalesOrderLineId = w.SalesOrderLineRecId,
            ProductionOperationId = w.ProductionOperationRecId
        }, w.WorkOrderNo, Array.Empty<string>()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.ProjectMaintain)]
    public async Task<IActionResult> Edit(WorkOrderInput input)
    {
        if (input.Id == null) return NotFound();
        if (!ModelState.IsValid)
            return await FormErrorAsync(input, null, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList(), StatusCodes.Status400BadRequest);
        var result = await _service.UpdateAsync(new UpdateWorkOrderCommand(await _company.CodeAsync(), input.Id.Value, input.Version, ToDraft(input),
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        if (result.Success) return RedirectToAction(nameof(Details), new { id = input.Id });
        if (result.Outcome == WorkOrderOutcome.NotFound) return NotFound();
        return await FormErrorAsync(input, null, result.Errors, StatusFor(result.Outcome));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.WorkOrderRelease)]
    public async Task<IActionResult> Transition(long id, uint version, WorkOrderAction? action, string? reason)
    {
        if (!ModelState.IsValid || action == null || !Enum.IsDefined(action.Value))
            return BadRequest("Nieznana operacja zlecenia pracy.");

        var result = await _service.TransitionAsync(new WorkOrderTransition(await _company.CodeAsync(), id, version, action.Value, reason,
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

    private static WorkOrderDraft ToDraft(WorkOrderInput i) => new(i.ProjectId!.Value, i.Name, i.Scope, i.ResponsibleEmployeeId!.Value,
        i.PlannedStart!.Value, i.PlannedEnd!.Value, i.PlannedHours, i.SalesOrderLineId, i.ProductionOperationId);

    private async Task<IActionResult> FormErrorAsync(WorkOrderInput input, string? no, IReadOnlyList<string> errors, int status)
    {
        _db.ChangeTracker.Clear();
        Response.StatusCode = status;
        return View("Form", await FormAsync(input, no, errors));
    }

    private async Task<WorkOrderFormVM> FormAsync(WorkOrderInput input, string? no, IReadOnlyList<string> errors)
    {
        var code = await _company.CodeAsync();
        var projects = await _db.ProjTables.AsNoTracking().InCompany(code).Where(p => p.IsActive).OrderBy(p => p.ProjName)
            .Select(p => new SelectListItem(p.ProjId + " - " + p.ProjName, p.RecId.ToString())).ToListAsync();
        var employees = await _db.Employees.AsNoTracking().Where(e => e.IsActive).OrderBy(e => e.LastName)
            .Select(e => new SelectListItem(e.FirstName + " " + e.LastName, e.RecId.ToString())).ToListAsync();
        var lines = await _db.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrder.DataAreaId == code && l.SalesOrder.ProjId != null)
            .OrderBy(l => l.SalesOrder.SalesOrderId).ThenBy(l => l.LineNumber)
            .Select(l => new SelectListItem(l.SalesOrder.SalesOrderId + " / poz. " + l.LineNumber + " (projekt " + l.SalesOrder.ProjId + ")", l.RecId.ToString())).ToListAsync();
        var operations = await _db.ProductionOrderOperations.AsNoTracking()
            .Join(_db.ProductionOrders.AsNoTracking().Where(p => p.DataAreaId == code && p.Status != ProductionStatuses.Cancelled && p.Status != ProductionStatuses.Closed),
                o => o.ProductionOrderRecId, p => p.RecId, (o, p) => new { o.RecId, o.OperationNo, o.Name, p.OrderNo, p.ProjectRecId })
            .Join(_db.ProjTables.AsNoTracking(), x => x.ProjectRecId, p => p.RecId, (x, p) => new { x.RecId, x.OperationNo, x.Name, x.OrderNo, p.ProjId })
            .OrderBy(x => x.OrderNo).ThenBy(x => x.OperationNo)
            .Select(x => new SelectListItem(x.OrderNo + " / op. " + x.OperationNo + " " + x.Name + " (projekt " + x.ProjId + ")", x.RecId.ToString())).ToListAsync();
        return new WorkOrderFormVM { Input = input, WorkOrderNo = no, Projects = projects, Employees = employees, SourceLines = lines, ProductionOperations = operations, Errors = errors };
    }

    private async Task<WorkOrderDetailsVM?> DetailsAsync(long id, IReadOnlyList<string> errors)
    {
        var code = await _company.CodeAsync();
        var w = await _db.WorkOrders.AsNoTracking().InCompany(code).FirstOrDefaultAsync(x => x.RecId == id);
        if (w == null) return null;
        var project = await _db.ProjTables.AsNoTracking().Where(p => p.RecId == w.ProjectRecId).Select(p => p.ProjId + " - " + p.ProjName).FirstOrDefaultAsync();
        var responsible = await _db.Employees.AsNoTracking().Where(e => e.RecId == w.ResponsibleEmployeeId).Select(e => e.FirstName + " " + e.LastName).FirstOrDefaultAsync();
        string source = "brak (zadanie samodzielne)";
        if (w.SalesOrderLineRecId != null)
            source = await _db.SalesOrderLines.AsNoTracking().Where(l => l.RecId == w.SalesOrderLineRecId)
                .Select(l => "zamówienie " + l.SalesOrder.SalesOrderId + ", poz. " + l.LineNumber).FirstOrDefaultAsync() ?? source;
        else if (w.ProductionOperationRecId != null)
            source = await _db.ProductionOrderOperations.AsNoTracking().Where(o => o.RecId == w.ProductionOperationRecId)
                .Join(_db.ProductionOrders.AsNoTracking(), o => o.ProductionOrderRecId, p => p.RecId, (o, p) => "zlecenie produkcyjne " + p.OrderNo + ", operacja " + o.OperationNo + " " + o.Name)
                .FirstOrDefaultAsync() ?? source;
        var history = (await _db.WorkOrderStatusChanges.AsNoTracking().Where(h => h.WorkOrderRecId == id).OrderBy(h => h.RecId).ToListAsync())
            .Select(h => $"{h.ChangedDateTime:yyyy-MM-dd HH:mm} UTC, {h.ChangedByAccount}: {h.Action} → {h.ToStatus}{(string.IsNullOrEmpty(h.Reason) ? "" : " (" + h.Reason + ")")}").ToList();
        return new WorkOrderDetailsVM
        {
            Id = w.RecId, Version = w.Version, No = w.WorkOrderNo, Name = w.Name, Scope = w.Scope, Project = project ?? "", Source = source, Responsible = responsible ?? "",
            Status = w.Status, StatusReason = w.StatusReason, PlannedStart = w.PlannedStart, PlannedEnd = w.PlannedEnd, PlannedHours = w.PlannedHours,
            CanExecute = WorkOrderRules.AcceptsExecution(w.Status), History = history, Errors = errors
        };
    }
}
