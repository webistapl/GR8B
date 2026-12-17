using Gr8B.Companies;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers;

/// <summary>Dziennik realizacji zamówienia (TSK-031 / OP-03): potwierdzenie dostawy towaru i akceptacji usługi w aktywnej spółce.</summary>
[Authorize(Roles = "Sprzedaż,Admin")]
[RequireCompany]
public class SalesFulfillmentsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ISalesFulfillmentService _service;
    private readonly IOrderExecutionReader _execution;
    private readonly IFulfillmentReversalService _reversals;
    private readonly IUserContextService _userContext;
    private readonly ICompanyContext _company;

    public SalesFulfillmentsController(AppDbContext db, ISalesFulfillmentService service, IOrderExecutionReader execution,
        IUserContextService userContext, ICompanyContext company, IFulfillmentReversalService reversals)
    {
        _db = db;
        _service = service;
        _execution = execution;
        _reversals = reversals;
        _userContext = userContext;
        _company = company;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long orderId)
    {
        var code = await _company.CodeAsync();
        var order = await _db.SalesOrders.AsNoTracking().InCompany(code).FirstOrDefaultAsync(o => o.RecId == orderId);
        if (order == null) return NotFound();
        var entries = await _db.SalesFulfillments.AsNoTracking().Include(f => f.Lines)
            .Where(f => f.SalesOrderRecId == orderId).OrderByDescending(f => f.FulfillmentNo).ToListAsync();
        var numbers = await _db.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == orderId).ToDictionaryAsync(l => l.RecId, l => l.LineNumber);
        var reversals = (await _db.SalesFulfillmentReversals.AsNoTracking().Where(r => r.SalesOrderRecId == orderId).OrderBy(r => r.RecId).ToListAsync())
            .ToLookup(r => r.FulfillmentLineRecId);
        return View(new FulfillmentListVM
        {
            OrderId = orderId, OrderNumber = order.SalesOrderId,
            Entries = entries.Select(f => new FulfillmentEntryVM
            {
                No = f.FulfillmentNo, ActualDate = f.ActualDate, By = f.ConfirmedByAccount, Notes = f.Notes,
                Lines = f.Lines.OrderBy(l => numbers.GetValueOrDefault(l.SalesOrderLineRecId)).Select(l => new FulfillmentEntryLineVM
                {
                    Id = l.RecId, Qty = l.Qty, Reversed = reversals[l.RecId].Sum(r => r.Qty),
                    Text = $"poz. {numbers.GetValueOrDefault(l.SalesOrderLineRecId)}: {l.Qty:0.####} ({(l.Kind == FulfillmentKinds.Goods ? "towar, " + l.DeliveryPlace : "usługa: " + l.ServiceDescription + ", akceptował(a) " + l.AcceptedByPerson)}{(string.IsNullOrEmpty(l.ProofReference) ? "" : ", dowód: " + l.ProofReference)})",
                    Reversals = reversals[l.RecId].Select(r => $"odwrócono {r.Qty:0.####} ({r.ReversedDateTime:yyyy-MM-dd HH:mm} UTC, {r.ReversedByAccount}): {r.Reason}").ToList()
                }).ToList()
            }).ToList()
        });
    }

    [HttpGet]
    [RequireOperationRight(OperationRights.SalesFulfillmentReverse)]
    public async Task<IActionResult> Reverse(long orderId, long lineId)
    {
        var vm = await BuildReverseAsync(orderId, new ReverseInput { OrderId = orderId, FulfillmentLineId = lineId, RequestKey = Guid.NewGuid() }, Array.Empty<string>());
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.SalesFulfillmentReverse)]
    public async Task<IActionResult> Reverse(ReverseInput input)
    {
        var code = await _company.CodeAsync();
        if (!ModelState.IsValid)
        {
            var invalid = await BuildReverseAsync(input.OrderId, input, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList());
            if (invalid == null) return NotFound();
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(invalid);
        }
        var employee = await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted);
        var result = await _reversals.ReverseAsync(new ReverseFulfillmentCommand(
            code, input.OrderId, input.FulfillmentLineId, input.Qty!.Value, input.Reason, input.RequestKey, employee, _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        if (result.Success)
            return RedirectToAction(nameof(Index), new { orderId = input.OrderId });

        _db.ChangeTracker.Clear();
        var vm = await BuildReverseAsync(input.OrderId, input, result.Errors);
        if (vm == null) return NotFound();
        Response.StatusCode = result.Outcome == FulfillmentOutcome.Conflict ? StatusCodes.Status409Conflict
            : result.Outcome == FulfillmentOutcome.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        return View(vm);
    }

    private async Task<ReverseFormVM?> BuildReverseAsync(long orderId, ReverseInput input, IReadOnlyList<string> errors)
    {
        var order = await _db.SalesOrders.AsNoTracking().InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(o => o.RecId == orderId);
        if (order == null) return null;
        var line = await _db.SalesFulfillmentLines.AsNoTracking().Include(l => l.Fulfillment)
            .FirstOrDefaultAsync(l => l.RecId == input.FulfillmentLineId && l.Fulfillment.SalesOrderRecId == orderId);
        if (line == null) return null;
        var reversed = await _db.SalesFulfillmentReversals.AsNoTracking().Where(r => r.FulfillmentLineRecId == line.RecId).SumAsync(r => (decimal?)r.Qty) ?? 0m;
        return new ReverseFormVM
        {
            Input = input, OrderNumber = order.SalesOrderId, Errors = errors, Reversible = line.Qty - reversed,
            Description = $"wpis #{line.Fulfillment.FulfillmentNo} z {line.Fulfillment.ActualDate:yyyy-MM-dd}, ilość {line.Qty:0.####}"
        };
    }

    [HttpGet]
    [RequireOperationRight(OperationRights.SalesFulfillmentConfirm)]
    public async Task<IActionResult> Create(long orderId)
    {
        var order = await _db.SalesOrders.AsNoTracking().InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(o => o.RecId == orderId);
        if (order == null) return NotFound();
        return View(await BuildAsync(order, new FulfillmentInput { OrderId = orderId, RequestKey = Guid.NewGuid(), ActualDate = DateOnly.FromDateTime(DateTime.UtcNow) }, Array.Empty<string>()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.SalesFulfillmentConfirm)]
    public async Task<IActionResult> Create(FulfillmentInput input)
    {
        var code = await _company.CodeAsync();
        var order = await _db.SalesOrders.AsNoTracking().InCompany(code).FirstOrDefaultAsync(o => o.RecId == input.OrderId);
        if (order == null) return NotFound();
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(await BuildAsync(order, input, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()));
        }
        var picked = input.Lines.Where(l => l.Selected).Select(l => new FulfillmentLineInput(
            l.OrderLineId, l.Qty ?? 0m, l.Kind, l.DeliveryPlace, l.ProofReference, l.ServiceDescription, l.AcceptedByPerson)).ToList();
        var employee = await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted);
        var result = await _service.ConfirmAsync(new ConfirmFulfillmentCommand(
            code, input.OrderId, input.RequestKey, input.ActualDate!.Value, input.Notes, picked, employee, _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        if (result.Success)
            return RedirectToAction(nameof(Index), new { orderId = input.OrderId });

        _db.ChangeTracker.Clear();
        Response.StatusCode = result.Outcome == FulfillmentOutcome.Conflict ? StatusCodes.Status409Conflict
            : result.Outcome == FulfillmentOutcome.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        return View(await BuildAsync(order, input, result.Errors));
    }

    private async Task<FulfillmentFormVM> BuildAsync(SalesOrder order, FulfillmentInput input, IReadOnlyList<string> errors)
    {
        var lines = await _db.SalesOrderLines.AsNoTracking()
            .Where(l => l.SalesOrderId == order.RecId && l.SalesLineStatus != SalesOrderConfirmationService.CancelledLineStatus)
            .OrderBy(l => l.LineNumber)
            .Select(l => new FulfillmentLineRowVM
            {
                OrderLineId = l.RecId, LineNumber = l.LineNumber, Item = l.Item.ItemId + " - " + l.Item.ItemName,
                Unit = l.Unit != null ? l.Unit.UnitId : "", Ordered = l.Qty, Cancelled = l.QtyCancelled
            }).ToListAsync();
        var accepted = await _execution.AcceptedQtyAsync(lines.Select(l => l.OrderLineId).ToList(), HttpContext.RequestAborted);
        foreach (var l in lines) l.Accepted = accepted.GetValueOrDefault(l.OrderLineId);
        return new FulfillmentFormVM { Input = input, OrderNumber = order.SalesOrderId, Rows = lines, Errors = errors };
    }
}
