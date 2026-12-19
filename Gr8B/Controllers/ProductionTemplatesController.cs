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

/// <summary>Wzorce prostej BOM/marszruty wyrobu (US-024). Wersje są niezmienne; zmiana tworzy nową wersję.</summary>
[Authorize]
[RequireCompany]
public class ProductionTemplatesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IProductionService _service;
    private readonly IUserContextService _userContext;
    private readonly ICompanyContext _company;

    public ProductionTemplatesController(AppDbContext db, IProductionService service, IUserContextService userContext, ICompanyContext company)
    {
        _db = db;
        _service = service;
        _userContext = userContext;
        _company = company;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var code = await _company.CodeAsync();
        var rows = await _db.ProductionTemplates.AsNoTracking().InCompany(code).OrderBy(t => t.ItemId).ThenByDescending(t => t.VersionNo).Select(t => new ProductionTemplateRowVM
        {
            Id = t.RecId, VersionNo = t.VersionNo, Name = t.Name, BaseQty = t.BaseQty, IsActive = t.IsActive, Operations = t.Operations.Count, Components = t.Components.Count,
            Item = _db.InventTables.InCompany(code).Where(i => i.RecId == t.ItemId).Select(i => i.ItemId).FirstOrDefault() ?? ""
        }).ToListAsync();
        return View(rows);
    }

    [HttpGet, RequireOperationRight(OperationRights.ProductionPlan)]
    public async Task<IActionResult> Create()
        => View("Form", await FormAsync(new ProductionTemplateInput
        {
            Operations = Enumerable.Range(0, 4).Select(_ => new ProductionOperationForm()).ToList(), Components = Enumerable.Range(0, 4).Select(_ => new ProductionComponentForm()).ToList()
        }, Array.Empty<string>()));

    [HttpPost, ValidateAntiForgeryToken, RequireOperationRight(OperationRights.ProductionPlan)]
    public async Task<IActionResult> Create(ProductionTemplateInput input)
    {
        var ops = input.Operations.Where(o => o.OperationNo != null || !string.IsNullOrWhiteSpace(o.Name) || o.PlannedHours != null).ToList();
        var comps = input.Components.Where(c => c.ItemId != null || c.Qty != null).ToList();
        if (input.ItemId == null || input.BaseQty == null || ops.Any(o => o.OperationNo == null || string.IsNullOrWhiteSpace(o.Name)) || comps.Any(c => c.ItemId == null || c.Qty == null))
            return await ErrorAsync(input, new[] { "Wypełnij wyrób, ilość bazową oraz kompletne operacje i komponenty." }, StatusCodes.Status400BadRequest);
        var result = await _service.SaveTemplateAsync(new SaveTemplateCommand(await _company.CodeAsync(), input.ItemId.Value, input.Name ?? "", input.BaseQty.Value,
            ops.Select(o => new TemplateOperationInput(o.OperationNo!.Value, o.Name!, o.PlannedHours ?? 0m)).ToList(),
            comps.Select(c => new TemplateComponentInput(c.ItemId!.Value, c.Qty!.Value)).ToList(), _userContext.RequireActor().AccountId), HttpContext.RequestAborted);
        return result.Success ? RedirectToAction(nameof(Index)) : await ErrorAsync(input, result.Errors, result.Outcome == WorkOrderOutcome.Conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest);
    }

    private async Task<IActionResult> ErrorAsync(ProductionTemplateInput input, IReadOnlyList<string> errors, int status)
    {
        _db.ChangeTracker.Clear();
        Response.StatusCode = status;
        return View("Form", await FormAsync(input, errors));
    }

    private async Task<ProductionTemplateFormVM> FormAsync(ProductionTemplateInput input, IReadOnlyList<string> errors) => new()
    {
        Input = input, Errors = errors,
        Items = await _db.InventTables.AsNoTracking().InCompany(await _company.CodeAsync()).Where(i => i.IsActive).OrderBy(i => i.ItemId).Select(i => new SelectListItem(i.ItemId + " - " + i.ItemName, i.RecId.ToString())).ToListAsync()
    };
}
