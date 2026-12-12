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
using Microsoft.AspNetCore.Authorization;

namespace Gr8B.Controllers
{
    [Authorize(Roles = "Sprzedaż,Admin")]
    public class InventTablesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly NumberSequenceService _numberSequenceService;
        private readonly IMapper _mapper;
        private readonly IUserContextService _userContext;



        public InventTablesController(AppDbContext context, NumberSequenceService numberSequenceService, IMapper mapper, IUserContextService userContext)
        {
            _userContext = userContext;
            _context = context;
            _numberSequenceService = numberSequenceService;
            _mapper = mapper;
        }

        // GET: InventTables
        public async Task<IActionResult> Index(long? vendorFilter, long? groupFilter, bool? isActiveFilter)
        {
            var query = _context.InventTables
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
        /*

        // GET: InventTables/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            var invent = await _context.InventTables
                .Include(i => i.UnitId)
                .Include(i => i.VendorId)
                .Include(i => i.CurrencyId)
                .Include(i => i.InventGroupId)
                .Include(i => i.InventType)
                .Include(i => i.SalesOrderLines)
                    .ThenInclude(sol => sol.SalesOrder) // 👈 Dodajemy relację
                .FirstOrDefaultAsync(i => i.ItemId == id);

            if (invent == null) return NotFound();

            var vm = new InventCreateVM
            {
                Invent = _mapper.Map<InventTableVM>(invent)
            };

            return View(vm);
        }*/

        public async Task<IActionResult> Details(long id)
        {
            if (id == null) return NotFound();

            var invent = await _context.InventTables//.FirstOrDefaultAsync(i => i.RecId == id);
            /*
                .Include(i => i.UnitId)
                .Include(i => i.VendorId)
                .Include(i => i.CurrencyId)
                .Include(i => i.InventGroupId)
                .Include(i => i.InventTypeId)*/
                .Include(i => i.SalesOrderLines)
                    .ThenInclude(sol => sol.SalesOrder) // 👈 Dodajemy relację
                .FirstOrDefaultAsync(i => i.RecId == id);

            if (invent == null) return NotFound();

            //var vm = new InventCreateVM
            // {
            var Invent = _mapper.Map<InventTableVM>(invent);
            //};

            return View(Invent);
        }


        // GET: InventTables/Create
        [HttpGet]
        public IActionResult Create()
        {
            var model = new InventCreateVM
            {
                Invent = new InventTableVM(),

                VendorList = _context.VendTables
                    .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendName })
                    .ToList(),

                CurrencyList = _context.CurrencyTables
                    .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyCode })
                    .ToList(),

                GroupList = _context.InventGroupTables
                    .Select(g => new SelectListItem { Value = g.RecId.ToString(), Text = g.InventGroupName })
                    .ToList(),

                TypeList = _context.InventTypeTables
                    .Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeName })
                    .ToList(),

                UnitList = _context.UnitTables
                    .Select(u => new SelectListItem { Value = u.RecId.ToString(), Text = u.UnitId })
                    .ToList()
            };

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InventCreateVM model)
        {
            // Ponowne załadowanie list, gdy model jest nieprawidłowy
            model.VendorList = _context.VendTables
                .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendName })
                .ToList();

            model.CurrencyList = _context.CurrencyTables
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyCode })
                .ToList();

            model.GroupList = _context.InventGroupTables
                .Select(g => new SelectListItem { Value = g.RecId.ToString(), Text = g.InventGroupName })
                .ToList();

            model.TypeList = _context.InventTypeTables
                .Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeName })
                .ToList();

            model.UnitList = _context.UnitTables
                .Select(u => new SelectListItem { Value = u.RecId.ToString(), Text = u.UnitId })
                .ToList();

            if (!ModelState.IsValid)
            {
                // Jeśli model nieprawidłowy, wracamy do widoku z komunikatami
                return View(model);
            }

            // Autor to pracownik powiązany z kontem; bez powiązania zapis jest odrzucany (403), bez wartości zastępczej.
            var employeeRecId = await _userContext.RequireEmployeeRecIdAsync();

            // Mapowanie z VM do modelu domenowego
            var entity = new InventTable
            {
                ItemId = model.Invent.ItemId,
                ItemName = model.Invent.ItemName,
                Ean = model.Invent.Ean,
                Length = model.Invent.Length,
                Width = model.Invent.Width,
                Height = model.Invent.Height,
                Weight = model.Invent.Weight,
                PackQty = model.Invent.PackQty,
                PalletQty = model.Invent.PalletQty,
                Price = model.Invent.Price,
                CurrencyId = model.Invent.CurrencyId,
                VendorId = model.Invent.VendorId,
                InventGroupId = model.Invent.InventGroupId,
                InventTypeId = model.Invent.InventTypeId,
                UnitId = model.Invent.UnitId,
                IsActive = model.Invent.IsActive,
                CreatedBy = employeeRecId,
                CreatedDateTime = DateTime.UtcNow
            };

            _context.InventTables.Add(entity);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        // GET: InventTables/Edit/5
        [HttpGet]
        public IActionResult Edit(long id)
        {
            var invent = _context.InventTables.FirstOrDefault(i => i.RecId == id);
            if (invent == null)
            {
                return NotFound();
            }

            var model = new InventCreateVM
            {
                Invent = new InventTableVM
                {
                    RecId = invent.RecId,
                    ItemId = invent.ItemId,
                    ItemName = invent.ItemName,
                    Ean = invent.Ean,
                    Length = invent.Length,
                    Width = invent.Width,
                    Height = invent.Height,
                    Weight = invent.Weight,
                    PackQty = invent.PackQty,
                    PalletQty = invent.PalletQty,
                    Price = invent.Price,
                    CurrencyId = invent.CurrencyId,
                    VendorId = invent.VendorId,
                    InventGroupId = invent.InventGroupId,
                    InventTypeId = invent.InventTypeId,
                    UnitId = invent.UnitId,
                    IsActive = invent.IsActive
                },
                VendorList = _context.VendTables
                    .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendAlias })
                    .ToList(),
                CurrencyList = _context.CurrencyTables
                    .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyCode })
                    .ToList(),
                GroupList = _context.InventGroupTables
                    .Select(g => new SelectListItem { Value = g.RecId.ToString(), Text = g.InventGroupAlias })
                    .ToList(),
                TypeList = _context.InventTypeTables
                    .Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeCode })
                    .ToList(),
                UnitList = _context.UnitTables
                    .Select(u => new SelectListItem { Value = u.RecId.ToString(), Text = u.UnitId })
                    .ToList()
            };

            return View(model);
        }



        // POST: InventTables/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(InventCreateVM model)
        {
            if (!ModelState.IsValid)
            {
                // Jeżeli model jest niepoprawny, załaduj listy rozwijane ponownie
                model.VendorList = _context.VendTables
                    .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendName })
                    .ToList();

                model.CurrencyList = _context.CurrencyTables
                    .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyCode })
                    .ToList();

                model.GroupList = _context.InventGroupTables
                    .Select(g => new SelectListItem { Value = g.RecId.ToString(), Text = g.InventGroupAlias })
                    .ToList();

                model.TypeList = _context.InventTypeTables
                    .Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeCode })
                    .ToList();

                model.UnitList = _context.UnitTables
                    .Select(u => new SelectListItem { Value = u.RecId.ToString(), Text = u.UnitId })
                    .ToList();

                return View(model);
            }

            var entity = _context.InventTables.FirstOrDefault(i => i.RecId == model.Invent.RecId);
            if (entity == null)
            {
                return NotFound();
            }

            // Aktualizacja pól
            entity.ItemId = model.Invent.ItemId;
            entity.ItemName = model.Invent.ItemName;
            entity.Ean = model.Invent.Ean;
            entity.Length = model.Invent.Length;
            entity.Width = model.Invent.Width;
            entity.Height = model.Invent.Height;
            entity.Weight = model.Invent.Weight;
            entity.PackQty = model.Invent.PackQty;
            entity.PalletQty = model.Invent.PalletQty;
            entity.Price = model.Invent.Price;
            entity.CurrencyId = model.Invent.CurrencyId;
            entity.VendorId = model.Invent.VendorId;
            entity.InventGroupId = model.Invent.InventGroupId;
            entity.InventTypeId = model.Invent.InventTypeId;
            entity.UnitId = model.Invent.UnitId;
            entity.IsActive = model.Invent.IsActive;
            entity.ModifiedBy = await _userContext.RequireEmployeeRecIdAsync();
            entity.ModifiedDateTime = DateTime.UtcNow;

            _context.SaveChanges();

            return RedirectToAction("Index");
        }


        // GET: InventTables/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var inventTable = await _context.InventTables
                .Include(i => i.InventType)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (inventTable == null)
            {
                return NotFound();
            }

            return View(inventTable);
        }

        // POST: InventTables/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var inventTable = await _context.InventTables.FindAsync(id);
            if (inventTable != null)
            {
                _context.InventTables.Remove(inventTable);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool InventTableExists(long id)
        {
            return _context.InventTables.Any(e => e.RecId == id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(long id)
        {
            var product = _context.InventTables.Find(id);
            if (product == null)
                return NotFound();

            var actor = _userContext.RequireActor();
            var employeeRecId = await _userContext.RequireEmployeeRecIdAsync();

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
            _context.SaveChanges();

            return RedirectToAction("Details", new { id = product.RecId, statusChanged = true });
        }
    }
}
