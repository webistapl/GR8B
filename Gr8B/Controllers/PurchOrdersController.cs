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

/// <summary>Zamówienia zakupu projektu (US-022) w aktywnej spółce. Zapis przechodzi przez serwis; prawa: PurchaseOrder.Maintain / PurchaseOrder.Confirm.</summary>
[Authorize]
[RequireCompany]
public class PurchOrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPurchaseOrderService _service;
    private readonly IPurchaseReceiptService _receipts;
    private readonly IUserContextService _userContext;
    private readonly ICompanyContext _company;

    public PurchOrdersController(AppDbContext db, IPurchaseOrderService service, IPurchaseReceiptService receipts, IUserContextService userContext, ICompanyContext company)
    {
        _db = db;
        _service = service;
        _receipts = receipts;
        _userContext = userContext;
        _company = company;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var code = await _company.CodeAsync();
        var rows = await _db.PurchOrders.AsNoTracking().InCompany(code).OrderByDescending(o => o.RecId).Select(o => new PurchaseOrderRowVM
        {
            Id = o.RecId, Number = o.PurchOrderId, Status = PurchaseStatuses.Label(o.PurchOrderStatus), Total = o.Lines.Sum(l => l.TotalAmount),
            Vendor = _db.VendTables.Where(v => v.RecId == o.VendId).Select(v => v.VendName).FirstOrDefault() ?? "",
            Project = _db.ProjTables.Where(p => p.RecId == o.ProjId).Select(p => p.ProjName).FirstOrDefault() ?? ""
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
    [RequireOperationRight(OperationRights.PurchaseOrderMaintain)]
    public async Task<IActionResult> Create(long? projectId)
        => View("Form", await FormAsync(new PurchaseOrderInput { RequestKey = Guid.NewGuid(), ProjectId = projectId, Lines = BlankLines(3) }, null, Array.Empty<string>()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.PurchaseOrderMaintain)]
    public async Task<IActionResult> Create(PurchaseOrderInput input) => await SaveAsync(input);

    [HttpGet]
    [RequireOperationRight(OperationRights.PurchaseOrderMaintain)]
    public async Task<IActionResult> Edit(long id)
    {
        var o = await _db.PurchOrders.AsNoTracking().InCompany(await _company.CodeAsync()).Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id);
        if (o == null) return NotFound();
        if (o.PurchOrderStatus is not (PurchaseStatuses.Draft or PurchaseStatuses.Revision)) return RedirectToAction(nameof(Details), new { id });
        var lines = o.Lines.OrderBy(l => l.LineNumber).Select(l => new PurchaseLineForm
        {
            LineId = l.RecId, ItemId = l.ItemId, Qty = l.QtyOrdered, Price = l.Price, DiscountPercent = l.DiscountPercentage, DiscountAmount = l.DiscountAmount,
            SourceSalesLineId = l.RefSalesOrderLine, DeliveryDate = l.DeliveryDate == null ? null : DateOnly.FromDateTime(l.DeliveryDate.Value)
        }).ToList();
        lines.AddRange(BlankLines(2));
        return View("Form", await FormAsync(new PurchaseOrderInput
        {
            Id = o.RecId, Version = o.Version, VendorId = o.VendId, ProjectId = o.ProjId, CurrencyId = o.CurrencyCode, Description = o.Description, Memo = o.Memo,
            DeliveryDate = o.DeliveryDate == null ? null : DateOnly.FromDateTime(o.DeliveryDate.Value), Lines = lines
        }, o.PurchOrderId, Array.Empty<string>()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireOperationRight(OperationRights.PurchaseOrderMaintain)]
    public async Task<IActionResult> Edit(PurchaseOrderInput input) => await SaveAsync(input);

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.PurchaseOrderConfirm)]
    public async Task<IActionResult> Confirm(long id, uint version, Guid requestKey, DateOnly? confirmationDate, string? notes)
        => await ActAsync(id, await _service.ConfirmAsync(new ConfirmPurchaseCommand(await _company.CodeAsync(), id, version, requestKey,
            confirmationDate ?? DateOnly.FromDateTime(DateTime.UtcNow), notes, await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.PurchaseOrderConfirm)]
    public async Task<IActionResult> Reopen(long id, uint version, string? reason)
        => await ActAsync(id, await _service.ReopenAsync(await ActionAsync(id, version, reason), HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.PurchaseOrderConfirm)]
    public async Task<IActionResult> CancelRemainder(long id, uint version, long lineId, decimal? qty, string? reason)
        => await ActAsync(id, await _service.CancelRemainderAsync((await ActionAsync(id, version, reason)) with { LineId = lineId, Qty = qty }, HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.PurchaseOrderMaintain)]
    public async Task<IActionResult> CancelDraft(long id, uint version, string? reason)
        => await ActAsync(id, await _service.CancelDraftAsync(await ActionAsync(id, version, reason), HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.PurchaseReceiptRegister)]
    public async Task<IActionResult> Receive(long id, long lineId, decimal? qty, DateOnly? receiptDate, Guid requestKey, string? documentRef, string? notes)
        => await ActAsync(id, qty == null
            ? new PurchaseResult(WorkOrderOutcome.Invalid, null, null, new[] { "Podaj ilość przyjęcia." })
            : await _receipts.ReceiveAsync(new ReceivePurchaseCommand(await _company.CodeAsync(), id, lineId, qty.Value, receiptDate ?? DateOnly.FromDateTime(DateTime.UtcNow), requestKey,
                documentRef, notes, await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.PurchaseReceiptReverse)]
    public async Task<IActionResult> ReverseReceipt(long id, long receiptId, string? reason)
        => await ActAsync(id, await _receipts.ReverseAsync(new ReversePurchaseReceiptCommand(await _company.CodeAsync(), receiptId, reason,
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted));

    /// <summary>Miary zakupów projektu: zobowiązanie, przyjęcie i (jeszcze nieobecne) rozliczenie rozdzielone; bez kosztu i marży.</summary>
    [HttpGet]
    public async Task<IActionResult> ProjectMeasures(long projectId)
    {
        var code = await _company.CodeAsync();
        var project = await _db.ProjTables.AsNoTracking().InCompany(code).Where(p => p.RecId == projectId).Select(p => p.ProjId + " - " + p.ProjName).FirstOrDefaultAsync();
        if (project == null) return NotFound();
        return View(new PurchaseMeasuresVM { Project = project, Rows = await _receipts.MeasuresAsync(code, projectId, HttpContext.RequestAborted) });
    }

    private async Task<PurchaseActionCommand> ActionAsync(long id, uint version, string? reason)
        => new(await _company.CodeAsync(), id, version, reason, await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId);

    private async Task<IActionResult> ActAsync(long id, PurchaseResult result)
    {
        if (result.Success) return RedirectToAction(nameof(Details), new { id });
        if (result.Outcome == WorkOrderOutcome.NotFound) return NotFound();
        _db.ChangeTracker.Clear();
        var vm = await DetailsAsync(id, result.Errors);
        if (vm == null) return NotFound();
        Response.StatusCode = StatusFor(result.Outcome);
        return View("Details", vm);
    }

    private async Task<IActionResult> SaveAsync(PurchaseOrderInput input)
    {
        if (!ModelState.IsValid)
            return await FormErrorAsync(input, ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList(), StatusCodes.Status400BadRequest);
        var lines = input.Lines.Where(l => l.ItemId != null || l.Qty != null || l.Price != null || l.LineId != null).ToList();
        if (lines.Any(l => l.ItemId == null || l.Qty == null || l.Price == null))
            return await FormErrorAsync(input, new[] { "Każda wypełniona pozycja wymaga kartoteki, ilości i ceny." }, StatusCodes.Status400BadRequest);
        var result = await _service.SaveAsync(new SavePurchaseCommand(await _company.CodeAsync(), input.Id, input.Version, input.RequestKey,
            new PurchaseHeaderInput(input.VendorId!.Value, input.ProjectId!.Value, input.CurrencyId!.Value, input.DeliveryDate, input.Description, input.Memo),
            lines.Select(l => new PurchaseLineInput(l.LineId, l.ItemId!.Value, l.Qty!.Value, l.Price!.Value, l.DiscountPercent ?? 0m, l.DiscountAmount ?? 0m, l.SourceSalesLineId, l.DeliveryDate)).ToList(),
            await _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted), _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        if (result.Success) return RedirectToAction(nameof(Details), new { id = result.OrderId });
        if (result.Outcome == WorkOrderOutcome.NotFound) return NotFound();
        return await FormErrorAsync(input, result.Errors, StatusFor(result.Outcome));
    }

    private static int StatusFor(WorkOrderOutcome outcome) => outcome switch
    {
        WorkOrderOutcome.Conflict => StatusCodes.Status409Conflict,
        WorkOrderOutcome.NotFound => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status400BadRequest
    };

    private static List<PurchaseLineForm> BlankLines(int n) => Enumerable.Range(0, n).Select(_ => new PurchaseLineForm()).ToList();

    private async Task<IActionResult> FormErrorAsync(PurchaseOrderInput input, IReadOnlyList<string> errors, int status)
    {
        _db.ChangeTracker.Clear();
        Response.StatusCode = status;
        return View("Form", await FormAsync(input, null, errors));
    }

    private async Task<PurchaseOrderFormVM> FormAsync(PurchaseOrderInput input, string? number, IReadOnlyList<string> errors)
    {
        var code = await _company.CodeAsync();
        var demands = new List<SelectListItem>();
        if (input.ProjectId != null)
            demands = (await _service.DemandAsync(code, input.ProjectId.Value, input.Id, HttpContext.RequestAborted))
                .Select(d => new SelectListItem($"{d.Label}: zapotrzebowanie {d.Demand:0.####}, zlecono {d.Assigned:0.####}{(d.Assignments.Count > 0 ? " [" + string.Join("; ", d.Assignments) + "]" : "")}", d.SalesOrderLineId.ToString())).ToList();
        return new PurchaseOrderFormVM
        {
            Input = input, Number = number, Errors = errors, Demands = demands,
            Vendors = await _db.VendTables.AsNoTracking().OrderBy(v => v.VendName).Select(v => new SelectListItem(v.VendName, v.RecId.ToString())).ToListAsync(),
            Projects = await _db.ProjTables.AsNoTracking().InCompany(code).Where(p => p.IsActive).OrderBy(p => p.ProjName).Select(p => new SelectListItem(p.ProjId + " - " + p.ProjName, p.RecId.ToString())).ToListAsync(),
            Currencies = await _db.CurrencyTables.AsNoTracking().OrderBy(c => c.CurrencyCode).Select(c => new SelectListItem(c.CurrencyCode, c.RecId.ToString())).ToListAsync(),
            Items = await _db.InventTables.AsNoTracking().InCompany(code).Where(i => i.IsActive).OrderBy(i => i.ItemId).Select(i => new SelectListItem(i.ItemId + " - " + i.ItemName, i.RecId.ToString())).ToListAsync()
        };
    }

    private async Task<PurchaseOrderDetailsVM?> DetailsAsync(long id, IReadOnlyList<string> errors)
    {
        var code = await _company.CodeAsync();
        var o = await _db.PurchOrders.AsNoTracking().InCompany(code).Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id);
        if (o == null) return null;
        var itemIds = o.Lines.Select(l => l.ItemId).Distinct().ToList();
        var sourceIds = o.Lines.Where(l => l.RefSalesOrderLine != null).Select(l => l.RefSalesOrderLine!.Value).Distinct().ToList();
        var items = await _db.InventTables.AsNoTracking().InCompany(code).Where(i => itemIds.Contains(i.RecId)).ToDictionaryAsync(i => i.RecId, i => i.ItemId + " - " + i.ItemName);
        var units = await _db.UnitTables.AsNoTracking().ToDictionaryAsync(u => u.RecId, u => u.UnitId);
        var sources = await _db.SalesOrderLines.AsNoTracking().Where(l => sourceIds.Contains(l.RecId))
            .Select(l => new { l.RecId, Label = l.SalesOrder.SalesOrderId + " / poz. " + l.LineNumber }).ToDictionaryAsync(l => l.RecId, l => l.Label);
        var confirmations = await _db.PurchOrderConfirmations.AsNoTracking().Where(c => c.PurchOrderRecId == id).OrderBy(c => c.VersionNo).ToListAsync();
        var changes = await _db.PurchOrderChanges.AsNoTracking().Where(c => c.PurchOrderRecId == id).OrderBy(c => c.RecId).ToListAsync();
        var receipts = await _db.PurchOrderReceipts.AsNoTracking().Where(r => r.PurchOrderRecId == id).OrderBy(r => r.RecId).ToListAsync();
        var receiptIds = receipts.Select(r => r.RecId).ToList();
        var reversals = await _db.PurchOrderReceiptReversals.AsNoTracking().Where(r => receiptIds.Contains(r.ReceiptRecId)).ToDictionaryAsync(r => r.ReceiptRecId);
        var lineNumbers = o.Lines.ToDictionary(l => l.RecId, l => l.LineNumber);
        var history = confirmations.Select(c => (c.ConfirmedDateTime, $"potwierdzenie v{c.VersionNo}: {c.TotalAmount:0.00} (data {c.ConfirmationDate:yyyy-MM-dd}, {c.ConfirmedByAccount})"))
            .Concat(changes.Select(c => (c.ChangedDateTime, $"{c.Action}{(c.Qty != null ? " " + c.Qty.Value.ToString("0.####") : "")}: {c.Reason} ({c.ChangedByAccount})")))
            .Concat(receipts.Select(r => (r.ReceivedDateTime, $"przyjęcie poz. {lineNumbers.GetValueOrDefault(r.PurchOrderLineRecId)}: {r.Qty:0.####} (data {r.ReceiptDate:yyyy-MM-dd}{(r.DocumentRef != null ? ", dok. " + r.DocumentRef : "")}, {r.ReceivedByAccount})")))
            .Concat(reversals.Values.Select(r => (r.ReversedDateTime, $"odwrócenie przyjęcia #{r.ReceiptRecId}: {r.Reason} ({r.ReversedByAccount})")))
            .OrderBy(x => x.Item1).Select(x => $"{x.Item1:yyyy-MM-dd HH:mm} UTC, {x.Item2}").ToList();
        return new PurchaseOrderDetailsVM
        {
            Id = o.RecId, Version = o.Version, StatusCode = o.PurchOrderStatus, Number = o.PurchOrderId, Status = PurchaseStatuses.Label(o.PurchOrderStatus), Description = o.Description, Memo = o.Memo,
            Vendor = await _db.VendTables.AsNoTracking().Where(v => v.RecId == o.VendId).Select(v => v.VendName).FirstOrDefaultAsync() ?? "",
            Project = await _db.ProjTables.AsNoTracking().Where(p => p.RecId == o.ProjId).Select(p => p.ProjId + " - " + p.ProjName).FirstOrDefaultAsync() ?? "",
            Currency = await _db.CurrencyTables.AsNoTracking().Where(c => c.RecId == o.CurrencyCode).Select(c => c.CurrencyCode).FirstOrDefaultAsync() ?? "",
            Total = o.Lines.Sum(l => l.TotalAmount), ConfirmedVersions = confirmations.Count, History = history, Errors = errors,
            Receipts = receipts.Select(r => new PurchaseReceiptRowVM
            {
                Id = r.RecId, LineNo = lineNumbers.GetValueOrDefault(r.PurchOrderLineRecId), Qty = r.Qty, Date = r.ReceiptDate, DocumentRef = r.DocumentRef, Account = r.ReceivedByAccount,
                Reversed = reversals.ContainsKey(r.RecId)
            }).ToList(),
            Lines = o.Lines.OrderBy(l => l.LineNumber).Select(l => new PurchaseLineRowVM
            {
                Id = l.RecId, No = l.LineNumber, Item = items.GetValueOrDefault(l.ItemId, ""), Unit = units.GetValueOrDefault(l.Unit ?? 0, ""), Qty = l.QtyOrdered ?? 0m,
                Cancelled = l.QtyCancelled, Received = l.QtyRecieved ?? 0m, Price = l.Price ?? 0m, Total = l.TotalAmount,
                Source = l.RefSalesOrderLine == null ? "bez zapotrzebowania sprzedaży" : sources.GetValueOrDefault(l.RefSalesOrderLine.Value, "")
            }).ToList()
        };
    }
}
