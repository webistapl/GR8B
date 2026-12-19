using Gr8B.Companies;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers;

/// <summary>Dokumenty robocze rozliczenia zamówienia (TSK-033 / OP-06) w aktywnej spółce. Szkic nie jest fakturą i nie zajmuje ilości.</summary>
[Authorize(Roles = "Sprzedaż,Admin")]
[RequireCompany]
public class SettlementDraftsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ISettlementDraftService _service;
    private readonly IUserContextService _userContext;
    private readonly ICompanyContext _company;

    public SettlementDraftsController(AppDbContext db, ISettlementDraftService service, IUserContextService userContext, ICompanyContext company)
    {
        _db = db;
        _service = service;
        _userContext = userContext;
        _company = company;
    }

    [HttpGet]
    public async Task<IActionResult> Index(long orderId)
    {
        var order = await _db.SalesOrders.AsNoTracking().InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(o => o.RecId == orderId);
        if (order == null) return NotFound();
        var drafts = await _db.SettlementDrafts.AsNoTracking().Include(d => d.Lines).Where(d => d.SalesOrderRecId == orderId).OrderByDescending(d => d.RecId).ToListAsync();
        var currencyIds = drafts.Select(d => d.CurrencyCode).Distinct().ToArray();
        var currencies = await _db.CurrencyTables.AsNoTracking().Where(c => currencyIds.Contains(c.RecId))
            .ToDictionaryAsync(c => c.RecId, c => c.CurrencyCode);
        var numbers = await _db.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == orderId).ToDictionaryAsync(l => l.RecId, l => l.LineNumber);
        var checks = new Dictionary<long, IReadOnlyList<DraftIssue>>();
        foreach (var d in drafts)
            checks[d.RecId] = (await _service.VerifyAsync(order.DataAreaId, d.RecId, HttpContext.RequestAborted))?.Issues ?? Array.Empty<DraftIssue>();
        return View(new SettlementDraftListVM
        {
            OrderId = orderId, OrderNumber = order.SalesOrderId,
            Drafts = drafts.Select(d => new SettlementDraftRowVM
            {
                Id = d.RecId, Number = d.DraftNumber, Issues = checks[d.RecId].Select(i => i.Message).ToList(), Status = d.Status, ProposedDate = d.ProposedDate, NetAmount = d.NetAmount, By = d.CreatedByAccount,
                Currency = currencies.GetValueOrDefault(d.CurrencyCode) ?? "",
                Lines = d.Lines.OrderBy(l => numbers.GetValueOrDefault(l.SalesOrderLineRecId)).Select(l =>
                    $"poz. {numbers.GetValueOrDefault(l.SalesOrderLineRecId)}: {l.Qty:0.####} × {l.SalesPrice:0.##} (rabat {l.DiscountPercentage:0.##}%) = {l.NetAmount:0.00} netto").ToList()
            }).ToList()
        });
    }

    [HttpGet]
    [RequireOperationRight(OperationRights.SalesProposalPrepare)]
    public async Task<IActionResult> Create(long orderId)
    {
        var vm = await BuildAsync(orderId, new SettlementDraftInput { OrderId = orderId, RequestKey = Guid.NewGuid(), ProposedDate = DateOnly.FromDateTime(DateTime.UtcNow) }, Array.Empty<string>());
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.SalesProposalPrepare)]
    public async Task<IActionResult> Create(SettlementDraftInput input)
    {
        var code = await _company.CodeAsync();
        if (!ModelState.IsValid)
        {
            var invalid = await BuildAsync(input.OrderId, input, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList());
            if (invalid == null) return NotFound();
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(invalid);
        }
        var picked = input.Lines.Where(l => l.Selected).Select(l => new DraftLineInput(l.FulfillmentLineId, l.Qty ?? 0m)).ToList();
        var employee = await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted);
        var result = await _service.CreateAsync(new CreateDraftCommand(
            code, input.OrderId, input.RequestKey, input.ProposedDate!.Value, input.Notes, picked, employee, _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        if (result.Success)
            return RedirectToAction(nameof(Index), new { orderId = input.OrderId });

        _db.ChangeTracker.Clear();
        var vm = await BuildAsync(input.OrderId, input, result.Errors);
        if (vm == null) return NotFound();
        Response.StatusCode = result.Outcome == FulfillmentOutcome.Conflict ? StatusCodes.Status409Conflict
            : result.Outcome == FulfillmentOutcome.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
        return View(vm);
    }

    private async Task<SettlementDraftFormVM?> BuildAsync(long orderId, SettlementDraftInput input, IReadOnlyList<string> errors)
    {
        var code = await _company.CodeAsync();
        var order = await _db.SalesOrders.AsNoTracking().InCompany(code).FirstOrDefaultAsync(o => o.RecId == orderId);
        if (order == null) return null;
        var rows = await _service.SettleableAsync(code, orderId, HttpContext.RequestAborted);
        return new SettlementDraftFormVM { Input = input, OrderNumber = order.SalesOrderId, Rows = rows, Errors = errors };
    }
}
