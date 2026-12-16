using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using Gr8B.Engine;
using AutoMapper;
using Gr8B.ViewModels;
using AutoMapper.QueryableExtensions;
using Gr8B.Companies;

namespace Gr8B.Controllers
{
    // Projekty należą do spółki (TSK-011): odczyty i zapisy działają w zweryfikowanym kontekście spółki.
    [RequireCompany]
    public class ProjTablesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly NumberSequenceService _numberSequenceService;
        private readonly IMapper _mapper;
        private readonly IUserContextService _userContextService;
        private readonly ICompanyContext _company;

        public ProjTablesController(AppDbContext context, NumberSequenceService numberSequenceService, IMapper mapper, IUserContextService userContextService, ICompanyContext company)
        {
            _company = company;
            _context = context;
            _numberSequenceService = numberSequenceService;
            _mapper = mapper;
            _userContextService = userContextService;
        }

        private async Task<IQueryable<ProjTable>> OwnAsync() => _context.ProjTables.InCompany(await _company.CodeAsync());

        // GET: ProjTables
        public async Task<IActionResult> Index(int? statusFilter, long? customerFilter, long? managerFilter)
        {
            var query = (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .Include(p => p.Manager)
                .Include(p => p.Phase)
                .Include(p => p.ProjTypeNavigation)
                .Include(p => p.ProjPriorityNavigation)
                .Include(p => p.ProjStatusNavigation)
                .AsQueryable();

            if (statusFilter.HasValue)
                query = query.Where(p => p.ProjStatus == statusFilter);

            if (customerFilter.HasValue)
                query = query.Where(p => p.CustId == customerFilter);

            if (managerFilter.HasValue)
                query = query.Where(p => p.ManagerId == managerFilter);

            var projects = await query
                .OrderByDescending(p => p.CreatedDate)
                .ProjectTo<ProjTableVM>(_mapper.ConfigurationProvider)
                .ToListAsync();

            // Dropdowny (ViewBag lub TempData zależnie od Twojej architektury)
            /*
            ViewBag.StatusList = await _context.ProjectStatuses
                .Select(s => new SelectListItem { Value = s.Code.ToString(), Text = s.Name })
                .ToListAsync();
            */
            ViewBag.StatusList = await _context.ProjectStatuses
                .Select(c => new SelectListItem
                {
                    Value = c.RecId.ToString(),
                    Text = c.Name,
                    Selected = (statusFilter.HasValue && c.RecId == statusFilter.Value)
                }).ToListAsync();

            ViewBag.CustomerList = await (await OwnCustomersAsync())
                .Select(c => new SelectListItem
                {
                    Value = c.RecId.ToString(),
                    Text = c.CustName,
                    Selected = (customerFilter.HasValue && c.RecId == customerFilter.Value)
                }).ToListAsync();
            /*
            ViewBag.ManagerList = await _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.RecId.ToString(),
                    Text = e.FullName,
                    Selected = (managerFilter.HasValue && e.RecId == managerFilter.Value)
                }).ToListAsync();
            */
            return View(projects);
        }



        // GET: ProjTables/Details/5
        public async Task<IActionResult> Details(long id)
        {
            var entity = await (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .Include(p => p.Manager)
                .Include(p => p.ProjTypeNavigation)
                .Include(p => p.ProjStatusNavigation)
                .Include(p => p.Phase)
                .Include(p => p.RiskLevel)
                .Include(p => p.ProjActivities)
                //.Include(p => p.TimeRegistrations)
                //.Include(p => p.ProjectCosts)
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (entity == null)
                return NotFound();

            var vm = _mapper.Map<ProjTableVM>(entity);

            // Ręczne przypisanie nazw (jeśli nie mapujesz automatycznie)
            vm.CustomerName = entity.Cust?.CustName;
            vm.VendorName = entity.Vend?.VendName;
            vm.ManagerName = entity.Manager?.FullName;
            vm.ProjTypeName = entity.ProjTypeNavigation?.TypeName;
            vm.PhaseName = entity.Phase?.Name;
            vm.RiskLevelName = entity.RiskLevel?.Name;

            // Dokumenty sprzedaży projektu z odnośnikami (TSK-029): oferty tylko tej samej spółki, zamówienia po kluczu projektu.
            var quotations = await _context.SalesQuotationTables.InCompany(entity.DataAreaId)
                .Where(q => q.ProjectId == id)
                .Include(q => q.SalesQuotationStatusNavigation)
                .OrderBy(q => q.QuotationDate).ThenBy(q => q.RecId)
                .Select(q => new ProjectDocumentLink("Oferta", "SalesQuotationTables", q.RecId, q.QuotationId ?? "",
                    q.SalesQuotationStatusNavigation == null ? null : q.SalesQuotationStatusNavigation.StatusName, q.QuotationDate, q.CustId != entity.CustId))
                .ToListAsync();
            var orders = await _context.SalesOrders
                .Where(o => o.ProjId == id)
                .Include(o => o.SalesOrderStatusNavigation)
                .OrderBy(o => o.CreatedDate).ThenBy(o => o.RecId)
                .Select(o => new ProjectDocumentLink("Zamówienie", "SalesOrders", o.RecId, o.SalesOrderId,
                    o.SalesOrderStatusNavigation.StatusName, o.CreatedDate, o.CustId != entity.CustId))
                .ToListAsync();

            return View(new ProjectCardVM { DataAreaId = entity.DataAreaId, Project = vm, Quotations = quotations, Orders = orders });
        }


        // GET: ProjTables/Create
        // Akcja do pobierania odbiorców
        public async Task<IActionResult> Create()
        {
            var vm = new ProjTableVM
            {
                CustomerOptions = await (await OwnCustomersAsync())
                    .OrderBy(c => c.CustName)
                    .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustName })
                    .ToListAsync(),

                VendorOptions = await _context.VendTables
                    .OrderBy(v => v.VendName)
                    .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendName })
                    .ToListAsync(),
                /*
                ManagerOptions = await _context.Employees
                    .OrderBy(e => e.FullName)
                    .Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.FullName })
                    .ToListAsync(),
                */
                ProjTypeOptions = await _context.ProjTypes
                    .OrderBy(p => p.TypeName)
                    .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.TypeName })
                    .ToListAsync(),

                PhaseOptions = await _context.ProjectPhases
                    .OrderBy(p => p.Name)
                    .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                    .ToListAsync(),

                RiskLevelOptions = await _context.RiskLevels
                    .OrderBy(r => r.Name)
                    .Select(r => new SelectListItem { Value = r.RecId.ToString(), Text = r.Name })
                    .ToListAsync(),

                ProjStatusOptions = await _context.ProjectStatuses
                    .OrderBy(s => s.Name)
                    .Select(s => new SelectListItem { Value = s.Code.ToString(), Text = s.Name })
                    .ToListAsync(),

                ProjPriorityOptions = await _context.ProjectPrioryties
                    .OrderBy(p => p.Name)
                    .Select(p => new SelectListItem { Value = p.Code.ToString(), Text = p.Name })
                    .ToListAsync(),

                IsActive = true,
                CreatedDate = DateTime.UtcNow
            };

            return View(vm);
        }

        public async Task<IActionResult> GetCustomers(string term)
        {
            var customers = await (await OwnCustomersAsync())
                .Where(c => c.IsActive && (c.CustName.Contains(term) || c.CustAlias.Contains(term)))
                .Select(c => new {
                    recId = c.RecId,
                    name = c.CustName,
                    code = c.CustAlias
                })
                .ToListAsync();

            return Json(customers);
        }

        // Akcja do pobierania dostawców dla danego odbiorcy
        [HttpGet]
        public async Task<IActionResult> GetVendors(long? vendorId, string term)
        {
            var query = _context.VendTables.Where(v => v.RecId != 0);

            if (vendorId.HasValue)
            {
                // Można dodać logikę filtrowania dostawców dla konkretnego klienta
                //query = query.Where(v => v.VendAlias.Any(c => c. == vendorId));
            }

            if (!string.IsNullOrEmpty(term))
            {
                //query = query.Where(v => v.Name.Contains(term) || v.Specialization.Contains(term));
            }

            var vendors = await query
                .Select(v => new {
                    recId = v.RecId,
                    name = v.VendName,
                    specialization = "drukarnia"
                })
                .ToListAsync();

            return Json(vendors);
        }

       
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjTableVM model)
        {
            await CustomerBelongsToCompanyAsync(model);
            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            // ✅ Sprawdzenie unikalności ProjName
            bool nameExists = await _context.ProjTables
                .AnyAsync(p => p.ProjName == model.ProjName);

            if (nameExists)
            {
                ModelState.AddModelError("ProjName", "Projekt o takiej nazwie już istnieje.");
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            // Konto (tekst) i pracownik (RecId) są odrębne; brak powiązania = odmowa 403, bez wartości zastępczych.
            var actor = _userContextService.RequireActor();
            var employeeRecId = await _userContextService.RequireEmployeeRecIdAsync();

            

            // 🔢 Wygenerowanie ProjId
            var projId = await _numberSequenceService.GetNextNumberAsync("PRJ", await _company.CodeAsync(), employeeRecId);

            // ✅ Sprawdzenie unikalności wygenerowanego numeru (na wypadek kolizji)
            bool idExists = await _context.ProjTables
                .AnyAsync(p => p.ProjId == projId);

            if (idExists)
            {
                // Możesz też wygenerować ponownie albo przerwać
                ModelState.AddModelError("", $"Wygenerowany numer projektu '{projId}' już istnieje. Spróbuj ponownie.");
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            var entity = _mapper.Map<ProjTable>(model);
            entity.ProjId = projId;
            entity.DataAreaId = await _company.CodeAsync();

            entity.CreatedBy = actor.AccountId; // kolumna tekstowa przechowuje konto Identity
            entity.ModifiedBy = entity.CreatedBy;
            entity.CreatedDate = DateTime.UtcNow;
            entity.ModifiedDate = DateTime.UtcNow;

            _context.ProjTables.Add(entity);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<JsonResult> IsProjNameAvailable(string projName)
        {
            bool exists = await _context.ProjTables.AnyAsync(p => p.ProjName == projName);
            return Json(!exists); // true = dostępna
        }

        /// <summary>Klienci bieżącej spółki: jedyne źródło list wyboru i walidacji CustId.</summary>
        private async Task<IQueryable<CustTable>> OwnCustomersAsync() => _context.CustTables.InCompany(await _company.CodeAsync());

        /// <summary>Klient wskazany w formularzu musi należeć do bieżącej spółki (baza egzekwuje to złożonym FK).</summary>
        private async Task<bool> CustomerBelongsToCompanyAsync(ProjTableVM model, long? unchangedCustId = null)
        {
            if (!model.CustId.HasValue) return true;
            var error = await MasterDataReferences.CustomerErrorAsync(_context, await _company.CodeAsync(), model.CustId, unchangedCustId);
            if (error == null) return true;
            ModelState.AddModelError(nameof(ProjTableVM.CustId), error);
            return false;
        }

        private async Task PrepareDropdownsAsync(ProjTableVM vm)
        {
            var selectedCustomer = vm.CustId;
            vm.CustomerOptions = await (await OwnCustomersAsync())
                .Where(c => c.IsActive || c.RecId == selectedCustomer)
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustName })
                .ToListAsync();

            vm.VendorOptions = await _context.VendTables
                .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendName })
                .ToListAsync();
            /*
            vm.ManagerOptions = await _context.Employees
                .Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.FullName })
                .ToListAsync();
            */
            vm.ProjTypeOptions = await _context.ProjTypes
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.TypeName })
                .ToListAsync();

            vm.ProjPriorityOptions = await _context.ProjectPrioryties
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                .ToListAsync();

            vm.ProjStatusOptions = await _context.ProjectStatuses
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                .ToListAsync();

            vm.PhaseOptions = await _context.ProjectPhases
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                .ToListAsync();

            vm.RiskLevelOptions = await _context.RiskLevels
                .Select(r => new SelectListItem { Value = r.RecId.ToString(), Text = r.Name })
                .ToListAsync();
        }


        // GET: ProjTables/Edit/5
        public async Task<IActionResult> Edit(long id)
        {
            var entity = await (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .Include(p => p.Manager)
                .Include(p => p.ProjTypeNavigation)
                .Include(p => p.ProjPriorityNavigation)
                .Include(p => p.ProjStatusNavigation)
                .Include(p => p.Phase)
                .Include(p => p.RiskLevel)
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (entity == null)
                return NotFound();

            var vm = _mapper.Map<ProjTableVM>(entity);
            await PrepareDropdownsAsync(vm);

            return View(vm);
        }

        // POST: ProjTables/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, ProjTableVM model)
        {
            if (id != model.RecId)
                return NotFound();

            var storedCustId = await (await OwnAsync()).Where(x => x.RecId == id).Select(x => x.CustId).FirstOrDefaultAsync();
            await CustomerBelongsToCompanyAsync(model, storedCustId);
            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            var entity = await (await OwnAsync()).FirstOrDefaultAsync(p => p.RecId == id);
            if (entity == null)
                return NotFound();

            // 🔁 Mapuj tylko edytowalne pola
            // Autor i data utworzenia zostają z załadowanej encji (mapowanie ich nie dotyka).
            var modifiedBy = _userContextService.RequireActor().AccountId;
            _mapper.Map(model, entity);
            entity.ModifiedDate = DateTime.UtcNow;
            entity.ModifiedBy = modifiedBy;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }


        // GET: ProjTables/Delete/5
        public async Task<IActionResult> Delete(long id)
        {
            var project = await (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (project == null)
                return NotFound();
            project.ProjStatusNavigation = _context.ProjectStatuses.FirstOrDefault(o=>o.RecId == project.ProjStatus);
            return View(_mapper.Map<ProjTableVM>(project));
        }

     

        // POST: ProjTables/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var project = await (await OwnAsync())
                .Include(p => p.SalesOrders)// jeśli istnieje analogiczna relacja
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (project == null)
                return NotFound();

            // ❗ Walidacja relacji
            if (project.SalesOrders.Any())
            {
                TempData["DeleteError"] = "Nie można usunąć projektu, ponieważ powiązane są z nim zamówienia sprzedaży.";
                return RedirectToAction(nameof(Delete), new { id });
            }
            /*
            if (project.PurchaseOrders.Any())
            {
                TempData["DeleteError"] = "Nie można usunąć projektu, ponieważ powiązane są z nim zamówienia zakupu.";
                return RedirectToAction(nameof(Delete), new { id });
            }*/

            _context.ProjTables.Remove(project);
            await _context.SaveChangesAsync();

            TempData["DeleteSuccess"] = "Projekt został pomyślnie usunięty.";
            return RedirectToAction(nameof(Index));
        }


        private bool ProjTableExists(long id)
        {
            return _context.ProjTables.Any(e => e.RecId == id);
        }
    }
}
