using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using AutoMapper.QueryableExtensions;
using Gr8B.ViewModels;
using AutoMapper;
using Gr8B.Engine;
using Gr8B.Companies;
using Microsoft.AspNetCore.Authorization;

namespace Gr8B.Controllers
{
    [Authorize(Roles = "Sprzedaż,Admin")]
    [RequireCompany]
    public class InventTablesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly NumberSequenceService _numberSequenceService;
        private readonly IMapper _mapper;
        private readonly IUserContextService _userContext;
        private readonly ICompanyContext _company;

        public InventTablesController(AppDbContext context, NumberSequenceService numberSequenceService, IMapper mapper, IUserContextService userContext, ICompanyContext company)
        {
            _company = company;
            _userContext = userContext;
            _context = context;
            _numberSequenceService = numberSequenceService;
            _mapper = mapper;
        }

        // GET: InventTables
        public async Task<IActionResult> Index(long? vendorFilter, long? groupFilter, bool? isActiveFilter)
        {
            var query = (await OwnAsync())
                .Include(i => i.InventType)
                .AsQueryable();

            if (vendorFilter.HasValue)
                query = query.Where(i => i.VendorId == vendorFilter.Value);

            if (groupFilter.HasValue)
                query = query.Where(i => i.InventGroupId == groupFilter.Value);

            if (isActiveFilter.HasValue)
                query = query.Where(i => i.IsActive == isActiveFilter.Value);

            var items = await query
                .OrderByDescending(i => i.CreatedDateTime)
                .ProjectTo<InventTableVM>(_mapper.ConfigurationProvider)
                .ToListAsync();

            ViewBag.VendorList = await _context.VendTables
                .Select(v => new SelectListItem
                {
                    Value = v.RecId.ToString(),
                    Text = v.VendName,
                    Selected = vendorFilter.HasValue && v.RecId == vendorFilter.Value
                }).ToListAsync();

            ViewBag.GroupList = await _context.InventGroupTables
                .Select(g => new SelectListItem
                {
                    Value = g.RecId.ToString(),
                    Text = g.InventGroupName,
                    Selected = groupFilter.HasValue && g.RecId == groupFilter.Value
                }).ToListAsync();

            return View(items);
        }
        private ItemCardService Items => new(_context, _userContext, _company);

        /// <summary>Kartoteki zweryfikowanej spółki żądania (decyzja 4.1): kartoteka innej spółki daje 404.</summary>
        private async Task<IQueryable<InventTable>> OwnAsync() => _context.InventTables.InCompany(await _company.CodeAsync());

        public async Task<IActionResult> Details(long id)
        {
            var vm = await (await OwnAsync()).AsNoTracking().Where(i => i.RecId == id).Select(i => new InventTableVM
            {
                RecId = i.RecId, Version = i.Version, ItemId = i.ItemId, ItemName = i.ItemName, Ean = i.Ean,
                ItemKind = i.ItemKind, FulfillmentMethod = i.FulfillmentMethod,
                Length = i.Length, Width = i.Width, Height = i.Height, Weight = i.Weight, PackQty = i.PackQty, PalletQty = i.PalletQty,
                Price = i.Price, CurrencyId = i.CurrencyId, VendorId = i.VendorId, InventGroupId = i.InventGroupId,
                InventTypeId = i.InventTypeId, UnitId = i.UnitId, IsActive = i.IsActive,
                UnitCode = _context.UnitTables.Where(u => u.RecId == i.UnitId).Select(u => u.UnitId).FirstOrDefault(),
                CurrencyCode = _context.CurrencyTables.Where(c => c.RecId == i.CurrencyId).Select(c => c.CurrencyCode).FirstOrDefault(),
                GroupName = _context.InventGroupTables.Where(g => g.RecId == i.InventGroupId).Select(g => g.InventGroupName).FirstOrDefault(),
                TypeName = i.InventType.TypeName,
                VendorName = _context.VendTables.Where(v => v.RecId == i.VendorId).Select(v => v.VendName).FirstOrDefault(),
            }).FirstOrDefaultAsync();
            if (vm == null) return NotFound();
            vm.IsUsed = await Items.IsUsedAsync(id);
            vm.SalesOrderLines = await _context.SalesOrderLines.AsNoTracking().Include(l => l.SalesOrder)
                .Where(l => l.ItemId == id).ToListAsync();
            if (TempData?["ItemMessage"] is string message) ViewBag.ItemMessage = message;
            return View(vm);
        }

        // GET: InventTables/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new InventCreateVM { Invent = new InventTableVM() };
            await FillListsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InventCreateVM model)
        {
            if (ModelState.IsValid)
            {
                var result = await Items.CreateAsync(model.Invent);
                if (result.Succeeded) return RedirectToAction(nameof(Details), new { id = result.RecId });
                AddErrors(result);
            }
            await FillListsAsync(model);
            return View(model);
        }

        // GET: InventTables/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var invent = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(i => i.RecId == id);
            if (invent == null) return NotFound();
            var model = new InventCreateVM
            {
                Invent = new InventTableVM
                {
                    RecId = invent.RecId, Version = invent.Version, ItemId = invent.ItemId, ItemName = invent.ItemName, Ean = invent.Ean,
                    ItemKind = invent.ItemKind, FulfillmentMethod = invent.FulfillmentMethod,
                    Length = invent.Length, Width = invent.Width, Height = invent.Height, Weight = invent.Weight,
                    PackQty = invent.PackQty, PalletQty = invent.PalletQty, Price = invent.Price, CurrencyId = invent.CurrencyId,
                    VendorId = invent.VendorId, InventGroupId = invent.InventGroupId, InventTypeId = invent.InventTypeId,
                    UnitId = invent.UnitId, IsActive = invent.IsActive
                }
            };
            await FillListsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(InventCreateVM model)
        {
            if (ModelState.IsValid)
            {
                var result = await Items.UpdateAsync(model.Invent);
                if (result.NotFound) return NotFound();
                if (result.Succeeded) return RedirectToAction(nameof(Details), new { id = result.RecId });
                AddErrors(result);
            }
            await FillListsAsync(model);
            return View(model);
        }

        // GET: InventTables/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null) return NotFound();
            var inventTable = await (await OwnAsync()).AsNoTracking().Include(i => i.InventType).FirstOrDefaultAsync(m => m.RecId == id);
            if (inventTable == null) return NotFound();
            ViewBag.IsUsed = await Items.IsUsedAsync(inventTable.RecId);
            return View(inventTable);
        }

        // POST: InventTables/Delete/5 — tylko nieużyta kartoteka; użytą trzeba wycofać (TSK-015/TSK-016).
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id, uint version)
        {
            var result = await Items.DeleteAsync(id, version);
            if (result.NotFound) return NotFound();
            if (result.Succeeded) return RedirectToAction(nameof(Index));
            if (TempData != null) TempData["ItemMessage"] = string.Join(" ", result.Errors.Values);
            return RedirectToAction(nameof(Details), new { id });
        }

        private void AddErrors(ItemResult result)
        {
            foreach (var (field, message) in result.Errors)
                ModelState.AddModelError(string.IsNullOrEmpty(field) ? string.Empty : "Invent." + field, message);
        }

        /// <summary>Listy wyboru: aktywne pozycje słowników oraz wartość już zapisana w kartotece; brak słownika jest komunikatem.</summary>
        private async Task FillListsAsync(InventCreateVM model)
        {
            var m = model.Invent ??= new InventTableVM();
            model.VendorList = await _context.VendTables.AsNoTracking().OrderBy(v => v.VendName)
                .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendAlias + " - " + v.VendName }).ToListAsync();
            model.CurrencyList = await _context.CurrencyTables.AsNoTracking().Where(c => c.IsActive || c.RecId == m.CurrencyId).OrderBy(c => c.CurrencyCode)
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyCode }).ToListAsync();
            model.GroupList = await _context.InventGroupTables.AsNoTracking().Where(g => g.IsActive || g.RecId == m.InventGroupId).OrderBy(g => g.InventGroupName)
                .Select(g => new SelectListItem { Value = g.RecId.ToString(), Text = g.InventGroupName }).ToListAsync();
            model.TypeList = await _context.InventTypeTables.AsNoTracking().Where(t => t.IsActive || t.RecId == m.InventTypeId).OrderBy(t => t.TypeName)
                .Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeName }).ToListAsync();
            model.UnitList = await _context.UnitTables.AsNoTracking().Where(u => u.IsActive || u.RecId == m.UnitId).OrderBy(u => u.UnitId)
                .Select(u => new SelectListItem { Value = u.RecId.ToString(), Text = u.UnitId }).ToListAsync();
            model.KindList = ItemKinds.All.Select(k => new SelectListItem(ItemKinds.Label(k), k)).ToList();
            model.FulfillmentList = FulfillmentMethods.All.Select(f => new SelectListItem(FulfillmentMethods.Label(f), f)).ToList();
            model.MissingDictionaries = await Items.MissingDictionariesAsync();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(long id, uint version)
        {
            var product = await (await OwnAsync()).FirstOrDefaultAsync(i => i.RecId == id);
            if (product == null)
                return NotFound();

            var actor = _userContext.RequireActor();
            var employeeRecId = await _userContext.RequireEmployeeRecIdAsync();

            _context.Entry(product).Property(i => i.Version).OriginalValue = version;
            product.IsActive = !product.IsActive;
            product.ModifiedBy = employeeRecId;
            product.ModifiedDateTime = DateTime.UtcNow;

            // Zapisanie historii zmian
            var auditLog = new AuditLog
            {
                EntityId = product.RecId,
                EntityType = "InventTable",
                ChangeType = product.IsActive ? "Activate" : "Deactivate",
                ChangeDate = DateTime.UtcNow,
                ChangedBy = employeeRecId,
                ChangedByAccountId = actor.AccountId,
                ChangedByName = actor.AccountName?.Length > 100 ? actor.AccountName[..100] : actor.AccountName,
                ChangeDescription = $"Produkt {(product.IsActive ? "aktywowany" : "dezaktywowany")}"
            };

            _context.AuditLogs.Add(auditLog);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(ItemCardService.ConflictMessage);
            }

            return RedirectToAction("Details", new { id = product.RecId, statusChanged = true });
        }
    }
}
