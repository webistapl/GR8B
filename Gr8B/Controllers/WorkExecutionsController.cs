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

/// <summary>Karty wykonania pracy do zleceń pracy (US-027 / OP-11) w aktywnej spółce.</summary>
[Authorize(Roles = "Sprzedaż,Admin")]
[RequireCompany]
public class WorkExecutionsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWorkCardService _service;
    private readonly IWorkExecutionReader _reader;
    private readonly IOperationRightService _rights;
    private readonly IUserContextService _userContext;
    private readonly ICompanyContext _company;

    public WorkExecutionsController(AppDbContext db, IWorkCardService service, IWorkExecutionReader reader, IOperationRightService rights, IUserContextService userContext, ICompanyContext company)
    {
        _db = db;
        _service = service;
        _reader = reader;
        _rights = rights;
        _userContext = userContext;
        _company = company;
    }

    /// <summary>Czy zalogowany ma prawo działać w imieniu innego pracownika (zapis i zmiana cudzych kart).</summary>
    private async Task<bool> ActsForOthersAsync()
        => await _rights.HasAsync(_userContext.RequireActor().AccountId, await _company.CodeAsync(), OperationRights.WorkExecutionSubmitForOthers, HttpContext.RequestAborted);

    [HttpGet]
    public async Task<IActionResult> Index(long workOrderId)
    {
        var vm = await ListAsync(workOrderId, Array.Empty<string>());
        return vm == null ? NotFound() : View(vm);
    }

    [HttpGet]
    [RequireOperationRight(OperationRights.WorkExecutionSubmit)]
    public async Task<IActionResult> Create(long workOrderId)
    {
        var form = await FormAsync(new WorkExecutionInput
        {
            WorkOrderId = workOrderId, RequestKey = Guid.NewGuid(), WorkDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ExecutorEmployeeId = await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted)
        }, Array.Empty<string>());
        return form == null ? NotFound() : View("Form", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.WorkExecutionSubmit)]
    public async Task<IActionResult> Create(WorkExecutionInput input)
    {
        if (!ModelState.IsValid)
            return await FormErrorAsync(input, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList(), StatusCodes.Status400BadRequest);
        var result = await _service.CreateAsync(new CreateWorkCardCommand(await _company.CodeAsync(), input.WorkOrderId, input.RequestKey, ToDraft(input),
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId, await ActsForOthersAsync()), HttpContext.RequestAborted);
        return result.Success ? RedirectToAction(nameof(Index), new { workOrderId = input.WorkOrderId }) : await FormErrorAsync(input, result.Errors, StatusFor(result.Outcome));
    }

    [HttpGet]
    [RequireOperationRight(OperationRights.WorkExecutionSubmit)]
    public async Task<IActionResult> Edit(long id)
    {
        var c = await _db.WorkExecutionCards.AsNoTracking().InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(x => x.RecId == id);
        if (c == null) return NotFound();
        if (!WorkCardAccess.MayAct(await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), c.ExecutorEmployeeId, await ActsForOthersAsync()))
            return StatusCode(StatusCodes.Status403Forbidden);
        var form = await FormAsync(new WorkExecutionInput
        {
            WorkOrderId = c.WorkOrderRecId, CardId = c.RecId, Version = c.Version, ExecutorEmployeeId = c.ExecutorEmployeeId, WorkDate = c.WorkDate,
            Hours = c.Hours, Qty = c.Qty, UnitCode = c.UnitCode, Result = c.Result, Comment = c.Comment
        }, Array.Empty<string>());
        return form == null ? NotFound() : View("Form", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.WorkExecutionSubmit)]
    public async Task<IActionResult> Edit(WorkExecutionInput input)
    {
        if (input.CardId == null) return NotFound();
        if (!ModelState.IsValid)
            return await FormErrorAsync(input, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList(), StatusCodes.Status400BadRequest);
        var result = await _service.UpdateAsync(new UpdateWorkCardCommand(await _company.CodeAsync(), input.CardId.Value, input.Version, ToDraft(input),
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId, await ActsForOthersAsync()), HttpContext.RequestAborted);
        if (result.Success) return RedirectToAction(nameof(Index), new { workOrderId = input.WorkOrderId });
        if (result.Outcome == WorkOrderOutcome.NotFound) return NotFound();
        return await FormErrorAsync(input, result.Errors, StatusFor(result.Outcome));
    }

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.WorkExecutionSubmit)]
    public Task<IActionResult> Submit(long id, uint version) => TransitionAsync(id, version, WorkCardAction.Submit, null);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.WorkExecutionSubmit)]
    public Task<IActionResult> Withdraw(long id, uint version, string? reason) => TransitionAsync(id, version, WorkCardAction.Withdraw, reason);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.WorkExecutionApprove)]
    public Task<IActionResult> Approve(long id, uint version) => TransitionAsync(id, version, WorkCardAction.Approve, null);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.WorkExecutionApprove)]
    public Task<IActionResult> Reject(long id, uint version, string? reason) => TransitionAsync(id, version, WorkCardAction.Reject, reason);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.WorkExecutionApprove)]
    public Task<IActionResult> Reverse(long id, uint version, string? reason) => TransitionAsync(id, version, WorkCardAction.Reverse, reason);

    private async Task<IActionResult> TransitionAsync(long id, uint version, WorkCardAction action, string? reason)
    {
        var code = await _company.CodeAsync();
        var result = await _service.TransitionAsync(new WorkCardTransition(code, id, version, action, reason,
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId, await ActsForOthersAsync()), HttpContext.RequestAborted);
        var orderId = await _db.WorkExecutionCards.AsNoTracking().InCompany(code).Where(c => c.RecId == id).Select(c => (long?)c.WorkOrderRecId).FirstOrDefaultAsync();
        if (orderId == null) return NotFound();
        if (result.Success) return RedirectToAction(nameof(Index), new { workOrderId = orderId });
        _db.ChangeTracker.Clear();
        var vm = await ListAsync(orderId.Value, result.Errors);
        if (vm == null) return NotFound();
        Response.StatusCode = StatusFor(result.Outcome);
        return View("Index", vm);
    }

    private static int StatusFor(WorkOrderOutcome outcome) => outcome switch
    {
        WorkOrderOutcome.Conflict => StatusCodes.Status409Conflict,
        WorkOrderOutcome.NotFound => StatusCodes.Status404NotFound,
        WorkOrderOutcome.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status400BadRequest
    };

    private static WorkCardDraft ToDraft(WorkExecutionInput i) => new(i.ExecutorEmployeeId!.Value, i.WorkDate!.Value, i.Hours!.Value, i.Qty, i.UnitCode, i.Result, i.Comment);

    private async Task<IActionResult> FormErrorAsync(WorkExecutionInput input, IReadOnlyList<string> errors, int status)
    {
        _db.ChangeTracker.Clear();
        var form = await FormAsync(input, errors);
        if (form == null) return NotFound();
        Response.StatusCode = status;
        return View("Form", form);
    }

    private async Task<WorkExecutionFormVM?> FormAsync(WorkExecutionInput input, IReadOnlyList<string> errors)
    {
        var no = await _db.WorkOrders.AsNoTracking().InCompany(await _company.CodeAsync()).Where(w => w.RecId == input.WorkOrderId).Select(w => w.WorkOrderNo).FirstOrDefaultAsync();
        if (no == null) return null;
        var self = await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted);
        var others = await ActsForOthersAsync();
        var employees = await _db.Employees.AsNoTracking().Where(e => e.IsActive && (others || e.RecId == self)).OrderBy(e => e.LastName)
            .Select(e => new SelectListItem(e.FirstName + " " + e.LastName, e.RecId.ToString())).ToListAsync();
        return new WorkExecutionFormVM { Input = input, WorkOrderNo = no, Employees = employees, Errors = errors };
    }

    private async Task<WorkExecutionListVM?> ListAsync(long workOrderId, IReadOnlyList<string> errors)
    {
        var order = await _db.WorkOrders.AsNoTracking().InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(w => w.RecId == workOrderId);
        if (order == null) return null;
        var cards = await _db.WorkExecutionCards.AsNoTracking().Where(c => c.WorkOrderRecId == workOrderId).OrderBy(c => c.CardNo).ToListAsync();
        var ids = cards.Select(c => c.RecId).ToList();
        var people = await _db.Employees.AsNoTracking().Where(e => cards.Select(c => c.ExecutorEmployeeId).Union(cards.Select(c => c.CreatedByEmployeeId)).Contains(e.RecId))
            .ToDictionaryAsync(e => e.RecId, e => e.FirstName + " " + e.LastName);
        var reviews = (await _db.WorkExecutionReviews.AsNoTracking().Where(r => ids.Contains(r.CardRecId)).OrderBy(r => r.RecId).ToListAsync()).ToLookup(r => r.CardRecId);
        var reversals = await _db.WorkExecutionReversals.AsNoTracking().Where(r => ids.Contains(r.CardRecId)).ToDictionaryAsync(r => r.CardRecId, r => r.Reason);
        var progress = await _reader.ProgressAsync(workOrderId, HttpContext.RequestAborted);
        return new WorkExecutionListVM
        {
            WorkOrderId = workOrderId, WorkOrderNo = order.WorkOrderNo, WorkOrderStatus = order.Status, ApprovedHours = progress.ApprovedHours,
            PlannedHours = order.PlannedHours, UnresolvedCards = progress.UnresolvedCards, CanAdd = WorkOrderRules.AcceptsExecution(order.Status), Errors = errors,
            Cards = cards.Select(c => new WorkExecutionRowVM
            {
                Id = c.RecId, Version = c.Version, No = c.CardNo, Status = c.Status, StatusReason = c.StatusReason, WorkDate = c.WorkDate, Hours = c.Hours,
                Executor = people.GetValueOrDefault(c.ExecutorEmployeeId, ""), Author = people.GetValueOrDefault(c.CreatedByEmployeeId, c.CreatedByAccount),
                Quantity = c.Qty == null ? "" : $"{c.Qty:0.####} {c.UnitCode}", Result = c.Result, ReversalReason = reversals.GetValueOrDefault(c.RecId),
                History = reviews[c.RecId].Select(r => $"{r.ChangedDateTime:yyyy-MM-dd HH:mm} UTC, {r.ChangedByAccount}: {r.Action}{(string.IsNullOrEmpty(r.Reason) ? "" : " (" + r.Reason + ")")}").ToList()
            }).ToList()
        };
    }
}
