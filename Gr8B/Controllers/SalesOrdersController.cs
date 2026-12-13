using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using Gr8B.Engine;
using System.Text.Json;
using Gr8B.ViewModels;
using AutoMapper;
using Gr8B.DTO;
using Microsoft.AspNetCore.Authorization;
using Gr8B.Companies;

namespace Gr8B.Controllers
{
    // Zamówienia są dokumentami spółki (TSK-025): każdy odczyt i zapis działa w zweryfikowanym kontekście spółki.
    [Authorize(Roles = "Sprzedaż,Admin")]
    [RequireCompany]
    public class SalesOrdersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;
        private readonly ISalesInvoiceService _salesInvoiceService;
        private readonly ILogger<SalesOrdersController> _logger;
        private readonly IUserContextService _userContext;
        private readonly Gr8B.Companies.ICompanyContext _company;

        public SalesOrdersController(
            AppDbContext context,
            IMapper mapper,
            ISalesInvoiceService salesInvoiceService,
            ILogger<SalesOrdersController> logger,
            IUserContextService userContext,
            Gr8B.Companies.ICompanyContext company)
        {
            _company = company;
            _userContext = userContext;
            _context = context;
            _mapper = mapper;
            _salesInvoiceService = salesInvoiceService;
            _logger = logger;
        }

        private async Task<IQueryable<SalesOrder>> OwnAsync() => _context.SalesOrders.InCompany(await _company.CodeAsync());

        /// <summary>Klient i projekt należą do spółki zamówienia, a projekt klienta - do klienta zamówienia (D7.3: jeden klient rozliczeniowy).</summary>
        private async Task<string?> ValidateReferencesAsync(string dataAreaId, long? custId, long? projId)
        {
            if (custId != null && !await _context.CustTables.AnyAsync(c => c.RecId == custId && c.DataAreaId == dataAreaId))
                return "Wybrany klient nie istnieje w tej spółce.";
            if (projId != null)
            {
                var project = await _context.ProjTables.Where(p => p.RecId == projId && p.DataAreaId == dataAreaId).Select(p => new { p.CustId }).FirstOrDefaultAsync();
                if (project == null)
                    return "Wybrany projekt nie istnieje w tej spółce.";
                if (project.CustId != null && project.CustId != custId)
                    return "Projekt należy do innego klienta niż zamówienie.";
            }
            return null;
        }

        // GET: SalesOrders
        public async Task<IActionResult> Index(long? salesRepId)
        {
            var query = (await OwnAsync())
                .Include(o => o.Cust)
                .Include(o => o.SalesRep)
                .Include(o => o.OrderType)
                .Include(o => o.SalesOrderStatusNavigation)
                .AsQueryable();

            if (salesRepId.HasValue)
                query = query.Where(o => o.SalesRepId == salesRepId.Value);

            var list = await query.OrderByDescending(o => o.ModifiedDateTime ?? o.CreatedDate).ToListAsync();


            return View(list);
        }


        // GET: SalesOrders/Details/5
        public async Task<IActionResult> Details(long id)
        {
            var header = await (await OwnAsync())
                .Include(o => o.Cust)
                //.Include(o => o.SalesRep)
                .Include(o => o.CurrencyCodeNavigation)
                .Include(o => o.Proj)
                //.Include(o => o.CreatedUserNavigation)
                //.Include(o => o.ModifiedByNavigation)
                .Include(o => o.OrderType)
                .Include(o => o.SalesOrderStatusNavigation)
                .FirstOrDefaultAsync(o => o.RecId == id);

            if (header == null)
                return NotFound();

            var vm = _mapper.Map<SalesOrderVM>(header);

            // Zmapuj linie powiązane z zamówieniem
            var lines = await _context.SalesOrderLines
                .Include(l => l.Item)
                .Where(l => l.SalesOrderId == id)
                .OrderBy(l => l.LineNumber)
                .Select(l => _mapper.Map<SalesOrderLineVM>(l))
                .ToListAsync();

            vm.SalesOrderLines = lines.ToList();

            // Sprawdź czy można utworzyć fakturę
            ViewBag.CanCreateInvoice = await CanCreateInvoiceAsync(id);

            return View(vm);
        }


        // GET: SalesOrders/Create
        [HttpGet]
        public async Task<IActionResult> Create(long id)
        {
            var order = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            SalesOrderVM salesOrderVM = new SalesOrderVM();

            if(order != null)
                salesOrderVM = _mapper.Map<SalesOrderVM>(order);

            

            // Załaduj dropdowny
            salesOrderVM.CustomerOptions = await _context.CustTables.InCompany(await _company.CodeAsync())
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustAlias })
                .ToListAsync();
            /*
            salesOrderVM.SalesRepOptions = await _context.Employees
                .Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.FullName })
                .ToListAsync();*/

            salesOrderVM.CurrencyOptions = await _context.CurrencyTables
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyName })
                .ToListAsync();

            salesOrderVM.ProjectOptions = await _context.ProjTables.InCompany(await _company.CodeAsync())
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.ProjName })
                .ToListAsync();

            salesOrderVM.OrderTypeOptions = await _context.OrderTypeTables
                .Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeName })
                .ToListAsync();


            salesOrderVM.PaymentTermsOptions = await _context.PaymentTermsTables.Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name }).ToListAsync();

            salesOrderVM.ShippingMethodOptions = await _context.ShippingMethodTables.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.Name }).ToListAsync();

            salesOrderVM.SalesOrderStatuses = await _context.SalesOrderStatuses.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.StatusName }).ToListAsync();

            return View(salesOrderVM);
        }


        // POST: SalesOrders/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SalesOrderVM vm)
        {
            // Spółka, wersja i autor nie pochodzą z formularza.
            ModelState.Remove(nameof(SalesOrderVM.Version));
            var dataAreaId = await _company.CodeAsync();
            if (ModelState.IsValid)
            {
                var referenceError = await ValidateReferencesAsync(dataAreaId, vm.CustId, vm.ProjId);
                if (referenceError != null)
                    ModelState.AddModelError(string.Empty, referenceError);
                else if (await _context.SalesOrders.AnyAsync(o => o.DataAreaId == dataAreaId && o.SalesOrderId == vm.SalesOrderId))
                    ModelState.AddModelError(nameof(SalesOrderVM.SalesOrderId), "Zamówienie o tym numerze już istnieje w tej spółce.");
            }
            if (!ModelState.IsValid)
            {
                await LoadSelectListsAsync(vm);
                return View(vm);
            }

            var userId = await GetCurrentEmployeeIdAsync();

            var entity = new SalesOrder
            {
                DataAreaId = dataAreaId,
                SalesOrderId = vm.SalesOrderId,
                Description = vm.Description,
                CustId = vm.CustId,
                ExtSalesOrderId = vm.ExtSalesOrderId,
                SalesOrderStatus = vm.SalesOrderStatus,
                OrderTypeId = vm.OrderTypeId,
                ProjId = vm.ProjId,
                SalesRepId = vm.SalesRepId,
                ExpectedShipDate = vm.ExpectedShipDate,
                TotalAmount = vm.TotalAmount,
                CurrencyCode = vm.CurrencyCode,
                PaymentTermsId = vm.PaymentTermsId,
                ShippingMethodId = vm.ShippingMethodId,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = userId
            };

            _context.SalesOrders.Add(entity);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }



        // GET: SalesOrders/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var order = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            if (order == null) return NotFound();

            var vm = _mapper.Map<SalesOrderVM>(order);

            // Załaduj dropdowny
            vm.CustomerOptions = await _context.CustTables.InCompany(await _company.CodeAsync())
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustAlias })
                .ToListAsync();
            /*
            vm.SalesRepOptions = await _context.Employees
                .Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.FullName })
                .ToListAsync();*/

            vm.CurrencyOptions = await _context.CurrencyTables
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyName })
                .ToListAsync();

            vm.ProjectOptions = await _context.ProjTables.InCompany(await _company.CodeAsync())
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.ProjName })
                .ToListAsync();

            vm.OrderTypeOptions = await _context.OrderTypeTables
                .Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeName })
                .ToListAsync();
            
            vm.PaymentTermsOptions = await _context.PaymentTermsTables.Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name }).ToListAsync();

            vm.ShippingMethodOptions = await _context.ShippingMethodTables.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.Name }).ToListAsync();

            vm.SalesOrderStatuses = await _context.SalesOrderStatuses.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.StatusName }).ToListAsync();

            return View(vm);
        }


        // POST: SalesOrders/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, SalesOrderVM vm)
        {
            if (id != vm.RecId) return BadRequest();

            var entity = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            if (entity == null) return NotFound();

            if (ModelState.IsValid)
            {
                var referenceError = await ValidateReferencesAsync(entity.DataAreaId, vm.CustId, vm.ProjId);
                if (referenceError != null)
                    ModelState.AddModelError(string.Empty, referenceError);
                else if (await _context.SalesOrders.AnyAsync(o => o.DataAreaId == entity.DataAreaId && o.SalesOrderId == vm.SalesOrderId && o.RecId != id))
                    ModelState.AddModelError(nameof(SalesOrderVM.SalesOrderId), "Zamówienie o tym numerze już istnieje w tej spółce.");
            }
            if (!ModelState.IsValid)
            {
                await LoadSelectListsAsync(vm);
                return View(vm);
            }

            var userId = await GetCurrentEmployeeIdAsync();
            // Wersja z formularza jest wartością oryginalną: zapis zmienionego w międzyczasie zamówienia kończy się konfliktem.
            _context.Entry(entity).Property(e => e.Version).OriginalValue = vm.Version;

            entity.SalesOrderId = vm.SalesOrderId;
            entity.Description = vm.Description;
            entity.CustId = vm.CustId;
            entity.ExtSalesOrderId = vm.ExtSalesOrderId;
            entity.SalesOrderStatus = vm.SalesOrderStatus;
            entity.OrderTypeId = vm.OrderTypeId;
            entity.ProjId = vm.ProjId;
            entity.SalesRepId = vm.SalesRepId;
            entity.ExpectedShipDate = vm.ExpectedShipDate;
            entity.TotalAmount = vm.TotalAmount;
            entity.CurrencyCode = vm.CurrencyCode;
            entity.PaymentTermsId = vm.PaymentTermsId;
            entity.ShippingMethodId = vm.ShippingMethodId;

            entity.ModifiedDateTime = DateTime.UtcNow;
            entity.ModifiedBy = userId;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                var current = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
                if (current == null) return NotFound();
                var currentVm = _mapper.Map<SalesOrderVM>(current);
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, "Zamówienie zostało zmienione przez inną osobę. Poniżej są aktualne dane; sprawdź je i ponów edycję.");
                await LoadSelectListsAsync(currentVm);
                return View(currentVm);
            }

            return RedirectToAction(nameof(Index));
        }


        private async Task LoadSelectListsAsync(SalesOrderVM vm)
        {
            var code = await _company.CodeAsync();
            vm.CustomerOptions = await _context.CustTables.InCompany(code).Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustAlias }).ToListAsync();
            //vm.SalesRepOptions = await _context.Employees.Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.FullName }).ToListAsync();
            vm.CurrencyOptions = await _context.CurrencyTables.Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyName }).ToListAsync();
            vm.ProjectOptions = await _context.ProjTables.InCompany(code).Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.ProjName }).ToListAsync();
            vm.OrderTypeOptions = await _context.OrderTypeTables.Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeName }).ToListAsync();
            vm.PaymentTermsOptions = await _context.PaymentTermsTables.Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name }).ToListAsync();
            vm.ShippingMethodOptions = await _context.ShippingMethodTables.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.Name }).ToListAsync();
            vm.SalesOrderStatuses = await _context.SalesOrderStatuses.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.StatusName }).ToListAsync();
        }

        /// <summary>Pracownik powiązany z kontem; bez powiązania odmowa (403), bez wartości zastępczej.</summary>
        private Task<long> GetCurrentEmployeeIdAsync() => _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted);

        // GET: SalesOrders/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salesOrder = await (await OwnAsync())
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (salesOrder == null)
            {
                return NotFound();
            }

            return View(salesOrder);
        }

        // POST: SalesOrders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var salesOrder = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            if (salesOrder != null)
            {
                _context.SalesOrders.Remove(salesOrder);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SalesOrderExists(long id)
        {
            return _context.SalesOrders.Any(e => e.RecId == id);
        }

        [HttpPost]
        public async Task<JsonResult> LoadData()
        {
            var salesOrders = (await OwnAsync())
                .Include(s => s.Cust)
                .Include(s => s.SalesRep)
                .Include(s => s.CurrencyCodeNavigation)
                .Include(s => s.OrderType)
                .Select(s => new
                {
                    s.SalesOrderId,
                    s.Description,
                    CustAlias = s.Cust.CustAlias,
                    s.CreatedDate,
                    s.ExtSalesOrderId,
                    CreatedUser = s.CreatedUserNavigation.FullName,
                    s.SalesOrderStatus,
                    SalesRep = s.SalesRep.FullName,
                    ProjName = s.Proj.ProjName,
                    s.ExpectedShipDate,
                    s.PaymentTermsId,
                    s.ShippingMethodId,
                    s.TotalAmount,
                    s.ModifiedDateTime,
                    ModifiedBy = s.ModifiedByNavigation.FullName,
                    Currency = s.CurrencyCodeNavigation.CurrencyName,
                    OrderType = s.OrderType.TypeName
                }).ToList();

            return Json(new { data = salesOrders });
        }

        [HttpGet]
        public async Task<PartialViewResult> EditLine(long id)
        {
            var code = await _company.CodeAsync();
            var entity = await _context.SalesOrderLines
                .Include(l => l.Item)
                .Where(l => _context.SalesOrders.Any(o => o.RecId == l.SalesOrderId && o.DataAreaId == code))
                .FirstOrDefaultAsync(l => l.RecId == id);

            if (entity == null) return PartialView("_LineEditError");

            var dto = new SalesOrderLineEditDto
            {
                RecId = entity.RecId,
                Qty = entity.Qty,
                SalesPrice = entity.SalesPrice,
                DiscountPercentage = entity.DiscountPercentage,
                Description = entity.Description
            };

            return PartialView("_EditSalesLine", dto);
        }

        [HttpPost]
        public async Task<IActionResult> EditLine(SalesOrderLineEditDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var code = await _company.CodeAsync();
            var entity = await _context.SalesOrderLines
                .Where(l => _context.SalesOrders.Any(o => o.RecId == l.SalesOrderId && o.DataAreaId == code))
                .FirstOrDefaultAsync(l => l.RecId == dto.RecId);
            if (entity == null) return NotFound();

            entity.Qty = dto.Qty;
            entity.SalesPrice = dto.SalesPrice;
            entity.DiscountPercentage = dto.DiscountPercentage;
            entity.Description = dto.Description;
            entity.TotalLineAmount = (dto.Qty * dto.SalesPrice) * (1 - dto.DiscountPercentage / 100);

            entity.ModifiedDateTime = DateTime.UtcNow;
            entity.ModifiedBy = await GetCurrentEmployeeIdAsync();

            await _context.SaveChangesAsync();

            return Ok(new
            {
                total = entity.TotalLineAmount?.ToString("C"),
                qty = dto.Qty,
                price = dto.SalesPrice,
                discount = dto.DiscountPercentage
            });
        }


        [HttpPost]
        public IActionResult UpdateLineInline(SalesOrderLineEditDto dto)
        {
            // walidacja + przeliczenie
            var total = dto.Qty * dto.SalesPrice * (100 - dto.DiscountPercentage )/ 100;
            var formatted = total.ToString("C");

            // Zapis danych (pomiń w demie)
            return Json(new { formattedTotal = formatted });
        }

        private int GenerateNextLineNumber(long salesOrderRecId)
        {
            var max = _context.SalesOrderLines
                .Where(l => l.RecId == salesOrderRecId)
                .Max(l => (int?)l.LineNumber) ?? 0;

            return max + 1;
        }

        [HttpPost]
        public IActionResult SaveLine(SalesOrderLineEditDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest("Nieprawidłowe dane wejściowe.");

            var total = dto.Qty * dto.SalesPrice * (1 - dto.DiscountPercentage / 100m);

            SalesOrderLine? line;
            if (dto.RecId > 0)
            {
                // 🔄 Aktualizacja istniejącej linii
                line = _context.SalesOrderLines.FirstOrDefault(l => l.RecId == dto.RecId);
                if (line == null)
                    return NotFound("Nie znaleziono pozycji zamówienia.");

                line.Qty = dto.Qty;
                line.SalesPrice = dto.SalesPrice;
                line.DiscountPercentage = dto.DiscountPercentage;
                line.TotalLineAmount = total;
                line.Description = dto.Description;
            }
            else
            {
                // ➕ Dodanie nowej linii
                line = new SalesOrderLine
                {
                    RecId = dto.RecId,
                    Qty = dto.Qty,
                    SalesPrice = dto.SalesPrice,
                    DiscountPercentage = dto.DiscountPercentage,
                    TotalLineAmount = total,
                    Description = dto.Description ?? "",
                    //ItemName = dto.ItemName ?? "Nowy produkt",
                    //SalesLineStatus = _context.SalesOrderStatuses.FirstOrDefault().RecId,
                    LineNumber = GenerateNextLineNumber(dto.RecId)
                };

                _context.SalesOrderLines.Add(line);
            }

            // 🔁 Aktualizacja kwoty brutto zamówienia
            var order = _context.SalesOrders.FirstOrDefault(s => s.RecId == dto.RecId);
            if (order != null)
            {
                order.TotalAmount = _context.SalesOrderLines
                    .Where(l => l.RecId == dto.RecId)
                    .Sum(l => l.TotalLineAmount ?? 0);
            }

            _context.SaveChanges();

            return Json(new
            {
                formattedLineTotal = total.ToString("C"),
                formattedOrderTotal = order?.TotalAmount?.ToString("C") ?? "0,00 zł"
            });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateInvoice(long salesOrderId)
        {
            try
            {
                if (!await CanCreateInvoiceAsync(salesOrderId))
                {
                    TempData["ErrorMessage"] = "Nie można utworzyć faktury dla tego zamówienia";
                    return RedirectToAction("Details", new { id = salesOrderId });
                }

                var userId = await GetCurrentEmployeeIdAsync();

                var result = await _salesInvoiceService.CreateInvoiceFromSalesOrderAsync(salesOrderId, userId, await Gr8B.Companies.CompanyScope.CodeAsync(_company));

                if (!result.IsSuccess)
                {
                    TempData["ErrorMessage"] = result.ErrorMessage;
                    return RedirectToAction("Details", new { id = salesOrderId });
                }

                TempData["SuccessMessage"] = "Faktura została pomyślnie utworzona";
                return RedirectToAction("Details", "SalesInvoices", new { id = result.Data.RecId });
            }
            catch (ActorRequirementException)
            {
                throw; // czytelna odmowa 403 obsługiwana przez filtr, nie ogólny błąd
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd podczas tworzenia faktury dla zamówienia {SalesOrderId}", salesOrderId);
                TempData["ErrorMessage"] = "Wystąpił błąd podczas tworzenia faktury";
                return RedirectToAction("Details", new { id = salesOrderId });
            }
        }

        private async Task<bool> CanCreateInvoiceAsync(long salesOrderId)
        {
            // Sprawdź czy zamówienie istnieje i nie jest anulowane
            var order = await (await OwnAsync())
                .Include(o => o.SalesOrderLines)
                .FirstOrDefaultAsync(o => o.RecId == salesOrderId);

            if (order == null || order.SalesOrderStatus == 7)//(long)SalesOrderStatus.Cancelled)
                return false;

            // Sprawdź czy istnieją nieanulowane pozycje
            if (!order.SalesOrderLines.Any(l => l.SalesLineStatus != 7))
                return false;

            // Sprawdź czy nie ma już faktury dla tego zamówienia
            var hasInvoice = await _context.SalesInvoiceTables
                .AnyAsync(i => i.SalesOrderId == salesOrderId);

            return !hasInvoice;
        }

    }

}

