using System;
using System.Collections.Generic;
using System.Linq;
using Gr8B.Companies;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using Gr8B.Engine;
using Gr8B.Companies;
using Gr8B.Services;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Gr8B.ViewModels;

namespace Gr8B.Controllers
{
    // Listy wyboru i zapisy ofert działają w zweryfikowanym kontekście spółki (TSK-010).
    [RequireCompany]
    public class SalesQuotationTablesController : Controller
    {
        private readonly AppDbContext           _context;
        private readonly IUserContextService    _userContextService;
        private readonly NumberSequenceService  _numberSequenceService;
        private readonly IDropdownProvider      _dropdowns;
        private readonly ICompanyContext        _company;

        public SalesQuotationTablesController(AppDbContext context, IUserContextService userContextService, NumberSequenceService numberSequenceService, IDropdownProvider dropdowns, ICompanyContext company)
        {
            _company = company;
            _context = context;
            _userContextService = userContextService;
            _dropdowns = dropdowns;
            _numberSequenceService = numberSequenceService;
        }

        private async Task<IQueryable<SalesQuotationTable>> OwnAsync() => _context.SalesQuotationTables.InCompany(await _company.CodeAsync());

        /// <summary>Klient i projekt dokumentu muszą należeć do jego spółki; baza egzekwuje to złożonymi kluczami obcymi.</summary>
        private async Task<string?> ValidateReferencesAsync(string dataAreaId, long custId, long? projectId, long? unchangedCustId = null)
        {
            var customerError = await MasterDataReferences.CustomerErrorAsync(_context, dataAreaId, custId, unchangedCustId);
            if (customerError != null)
                return customerError;
            if (projectId != null && !await _context.ProjTables.AnyAsync(p => p.RecId == projectId && p.DataAreaId == dataAreaId))
                return "Wybrany projekt nie istnieje w tej spółce.";
            return null;
        }

        /// <summary>Słowniki oferty: pusty słownik nie ma domyślnego RecId, a wskazana pozycja musi istnieć.</summary>
        private async Task<string?> ValidateDictionariesAsync(SalesQuotationTable q)
        {
            if (!await _context.CurrencyTables.AnyAsync(c => c.RecId == q.CurrencyCode))
                return "Wybierz walutę ze słownika (słownik jest pusty lub pozycja nie istnieje).";
            if (q.PaymentTerms != null && !await _context.PaymentTermsTables.AnyAsync(p => p.RecId == q.PaymentTerms))
                return "Wybierz warunki płatności ze słownika (słownik jest pusty lub pozycja nie istnieje).";
            if (q.DeliveryTermsId != null && !await _context.DeliveryTerms.AnyAsync(d => d.RecId == q.DeliveryTermsId))
                return "Wybierz warunki dostawy ze słownika (słownik jest pusty lub pozycja nie istnieje).";
            if (!await _context.SalesQuotationStatuses.AnyAsync(s => s.RecId == q.SalesQuotationStatus))
                return "Wybierz status oferty ze słownika (słownik jest pusty lub pozycja nie istnieje).";
            return null;
        }

        // GET: SalesQuotationTables
        public async Task<IActionResult> Index()
        {
            var appDbContext = (await OwnAsync())
                .Include(s => s.CurrencyCodeNavigation)
                .Include(s => s.Cust)
                .Include(s => s.DeliveryTerms)
                .Include(s => s.PaymentTermsNavigation)
                .Include(s => s.Project)
                .Include(s => s.SalesOrder)
                .Include(s => s.SalesQuotationStatusNavigation)
                .Include(x => x.CreatedByNavigation)
                .Include(x => x.ModifiedByNavigation)
                ;

            return View(await appDbContext.ToListAsync());
        }

        // GET: SalesQuotationTables/Details/5
        public async Task<IActionResult> Details(long id)
        {
            var quotation = await (await OwnAsync())
                .Include(q => q.Cust)
                .Include(q => q.Project)
                .Include(q => q.CurrencyCodeNavigation)
                .Include(q => q.SalesQuotationStatusNavigation)
                .FirstOrDefaultAsync(q => q.RecId == id);

            if (quotation == null)
                return NotFound();

            var lines = await _context.SalesQuotationLines
                .Where(l => l.QuotationId == id)
                .Include(l => l.Item)
                .OrderBy(l => l.LineNum)
                .ToListAsync();

            var vm = new SalesQuotationTableVM
            {
                Quotation = quotation,
                Lines = lines,
                IsEditable = quotation.SalesQuotationStatusNavigation?.StatusCode == "ROB"
            };

            return View(vm);
        }

        [HttpPost("AddLineAjax")]
        public async Task<IActionResult> AddLineAjax([FromBody] SalesQuotationLineVM model)
        {
            if (model == null || model.QuotationId <= 0)
                return BadRequest("Niepoprawne dane");

            // Pozycja należy do spółki nagłówka; nagłówek innej spółki jest niewidoczny.
            var header = await (await OwnAsync()).FirstOrDefaultAsync(q => q.RecId == model.QuotationId);
            if (header == null)
                return NotFound();

            var newLine = new SalesQuotationLine
            {
                DataAreaId = header.DataAreaId,
                QuotationId = model.QuotationId,
                LineNum = await _context.SalesQuotationLines
                    .Where(l => l.QuotationId == model.QuotationId)
                    .Select(l => (int?)l.LineNum)
                    .MaxAsync() + 1 ?? 1,
                Description = model.Description,
                SalesQty = model.Qty,
                SalesPrice = model.SalesPrice,
                LineDiscountPercent = model.DiscountPercentage,
                LineAmount = model.Qty * model.SalesPrice * (1 - model.DiscountPercentage / 100m)
            };

            _context.SalesQuotationLines.Add(newLine);
            await _context.SaveChangesAsync();

            return Json(new
            {
                id = newLine.RecId,
                version = newLine.Version,
                total = newLine.LineAmount.ToString("C"),
                lineNumber = newLine.LineNum
            });
        }


        // GET: SalesQuotationTables/Create
        public async Task<IActionResult> Create()
        {
            var salesQuotationTable = new SalesQuotationTable
            {
                CurrencyCode = await _context.CurrencyTables
                    .Where(c => c.CurrencyCode == "PLN")
                    .Select(c => c.RecId)
                    .FirstOrDefaultAsync(),

                PaymentTerms = await _context.PaymentTermsTables
                    .Where(p => p.IsDefault == true)
                    .Select(p => (long?)p.RecId)
                    .FirstOrDefaultAsync(),

                DeliveryTermsId = await _context.DeliveryTerms
                    .Where(d => d.IsActive == true) // do poprawki
                    .Select(d => (long?)d.RecId)
                    .FirstOrDefaultAsync(),

                SalesQuotationStatus = await _context.SalesQuotationStatuses
                    .Where(s => s.IsDefault == true) 
                    .Select(s => s.RecId)
                    .FirstOrDefaultAsync(),

                QuotationDate = DateTime.UtcNow.Date,
                ValidUntilDate = DateTime.UtcNow.Date.AddDays(14) // domyślnie 2 tygodnie ważności
            };

            await PrepareDropdownsAsync(salesQuotationTable);
            return View(salesQuotationTable);
        }


        // POST: SalesQuotationTables/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SalesQuotationTable salesQuotationTable)
        {
            // Spółka i wersja nie pochodzą z formularza.
            ModelState.Remove(nameof(SalesQuotationTable.DataAreaId));
            ModelState.Remove(nameof(SalesQuotationTable.Version));

            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(salesQuotationTable);
                return View(salesQuotationTable);
            }

            var dataAreaId = await _company.CodeAsync();
            var referenceError = await ValidateReferencesAsync(dataAreaId, salesQuotationTable.CustId, salesQuotationTable.ProjectId)
                ?? await ValidateDictionariesAsync(salesQuotationTable);
            if (referenceError != null)
            {
                ModelState.AddModelError(string.Empty, referenceError);
                await PrepareDropdownsAsync(salesQuotationTable);
                return View(salesQuotationTable);
            }
            salesQuotationTable.DataAreaId = dataAreaId;
            salesQuotationTable.Version = 0;

            var employeeRecId = await _userContextService.RequireEmployeeRecIdAsync();
            salesQuotationTable.CreatedBy = employeeRecId;
            salesQuotationTable.ModifiedBy = employeeRecId;

            // 🔢 Wygenerowanie numeru QuotationId
            var quotationId = await _numberSequenceService.GetNextNumberAsync("SQ", await _company.CodeAsync(), employeeRecId);

            bool alreadyExists = await _context.SalesQuotationTables
                .AnyAsync(sq => sq.QuotationId == quotationId);

            if (alreadyExists)
            {
                ModelState.AddModelError("", $"Wygenerowany numer '{quotationId}' już istnieje.");
                await PrepareDropdownsAsync(salesQuotationTable);
                return View(salesQuotationTable);
            }

            salesQuotationTable.QuotationId = quotationId;

            salesQuotationTable.CreatedDateTime = DateTime.UtcNow;
            salesQuotationTable.ModifiedDateTime = DateTime.UtcNow;

            _context.Add(salesQuotationTable);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private async Task PrepareDropdownsAsync(SalesQuotationTable model)
        {
            ViewData["CurrencyCode"] = await _dropdowns.GetCurrencyListAsync(model.CurrencyCode);
            ViewData["CustId"] = await _dropdowns.GetCustomerListAsync(model.CustId);
            ViewData["DeliveryTermsId"] = await _dropdowns.GetDeliveryTermsListAsync(model.DeliveryTermsId);
            ViewData["PaymentTerms"] = await _dropdowns.GetPaymentTermsListAsync(model.PaymentTerms);
            ViewData["ProjectId"] = await _dropdowns.GetProjectListAsync(model.ProjectId);
            ViewData["SalesQuotationStatus"] = await _dropdowns.GetQuotationStatusListAsync(model.SalesQuotationStatus);
        }

        [Route("SalesQuotationTables")]
        [RequireCompany]
        public class SalesQuotationTablesAjaxController : Controller
        {
            private readonly AppDbContext _context;
            private readonly ICompanyContext _company;

            public SalesQuotationTablesAjaxController(AppDbContext context, ICompanyContext company)
            {
                _context = context;
                _company = company;
            }

            [HttpPost("UpdateLineInline")]
            public async Task<IActionResult> UpdateLineInline(long recId, decimal qty, decimal salesPrice, decimal discountPercentage, uint version)
            {
                // Pozycja jest widoczna tylko w spółce kontekstu; wersja z formularza jest wartością oryginalną (xmin).
                var line = await _context.SalesQuotationLines.InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(l => l.RecId == recId);
                if (line == null) return NotFound();
                _context.Entry(line).Property(l => l.Version).OriginalValue = version;

                line.SalesQty = qty;
                line.SalesPrice = salesPrice;
                line.LineDiscountPercent = discountPercentage;
                line.LineAmount = qty * salesPrice * (1 - discountPercentage / 100m);

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    return Conflict(new { message = "Pozycja została zmieniona przez inną osobę. Odśwież stronę." });
                }

                var formatted = line.LineAmount.ToString("C");
                return Json(new { formattedTotal = formatted, version = line.Version });
            }
        }


        // GET: SalesQuotationTables/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salesQuotationTable = await (await OwnAsync())
                .Include(q => q.SalesQuotationStatusNavigation)
                .FirstOrDefaultAsync(q => q.RecId == id);

            if (salesQuotationTable == null)
            {
                return NotFound();
            }

            await PrepareDropdownsAsync(salesQuotationTable);

            return View(salesQuotationTable);
        }

        // POST: SalesQuotationTables/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,QuotationId,QuotationDate,CustId,SalesQuotationStatus,ValidUntilDate,PaymentTerms,DeliveryTermsId,CurrencyCode,SalesOrderId,Notes,ProjectId,Version")] SalesQuotationTable salesQuotationTable)
        {
            if (id != salesQuotationTable.RecId)
            {
                return NotFound();
            }

            ModelState.Remove("CurrencyCodeNavigation");
            ModelState.Remove("Cust");
            ModelState.Remove("QuotationId");
            ModelState.Remove("SalesQuotationStatusNavigation");
            ModelState.Remove(nameof(SalesQuotationTable.DataAreaId));

            if (ModelState.IsValid)
            {
                try
                {
                    // Pola autorstwa nie pochodzą z formularza: encja jest ładowana, a utworzenie zostaje bez zmian.
                    var entity = await (await OwnAsync()).FirstOrDefaultAsync(q => q.RecId == id);
                    if (entity == null)
                        return NotFound();
                    var employeeRecId = await _userContextService.RequireEmployeeRecIdAsync();
                    var referenceError = await ValidateReferencesAsync(entity.DataAreaId, salesQuotationTable.CustId, salesQuotationTable.ProjectId, entity.CustId)
                        ?? await ValidateDictionariesAsync(salesQuotationTable);
                    if (referenceError != null)
                    {
                        ModelState.AddModelError(string.Empty, referenceError);
                        await PrepareDropdownsAsync(salesQuotationTable);
                        return View(salesQuotationTable);
                    }
                    // Wersja z formularza jest wartością oryginalną: zapis zmienionego w międzyczasie dokumentu kończy się konfliktem.
                    _context.Entry(entity).Property(e => e.Version).OriginalValue = salesQuotationTable.Version;

                    entity.QuotationDate = salesQuotationTable.QuotationDate;
                    entity.CustId = salesQuotationTable.CustId;
                    entity.SalesQuotationStatus = salesQuotationTable.SalesQuotationStatus;
                    entity.ValidUntilDate = salesQuotationTable.ValidUntilDate;
                    entity.PaymentTerms = salesQuotationTable.PaymentTerms;
                    entity.DeliveryTermsId = salesQuotationTable.DeliveryTermsId;
                    entity.CurrencyCode = salesQuotationTable.CurrencyCode;
                    entity.SalesOrderId = salesQuotationTable.SalesOrderId;
                    entity.Notes = salesQuotationTable.Notes;
                    entity.ProjectId = salesQuotationTable.ProjectId;
                    entity.ModifiedBy = employeeRecId;
                    entity.ModifiedDateTime = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SalesQuotationTableExists(salesQuotationTable.RecId))
                    {
                        return NotFound();
                    }
                    _context.ChangeTracker.Clear();
                    var current = await (await OwnAsync()).FirstOrDefaultAsync(q => q.RecId == id);
                    if (current == null)
                        return NotFound();
                    ModelState.Clear();
                    ModelState.AddModelError(string.Empty, "Dokument został zmieniony przez inną osobę. Poniżej są aktualne dane; sprawdź je i ponów edycję.");
                    await PrepareDropdownsAsync(current);
                    return View(current);
                }
                return RedirectToAction(nameof(Index));
            }

            await PrepareDropdownsAsync(salesQuotationTable);

            return View(salesQuotationTable);
        }

        // GET: SalesQuotationTables/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salesQuotationTable = await (await OwnAsync())
                .Include(s => s.CurrencyCodeNavigation)
                .Include(s => s.Cust)
                .Include(s => s.DeliveryTerms)
                .Include(s => s.PaymentTermsNavigation)
                .Include(s => s.Project)
                .Include(s => s.SalesOrder)
                .Include(s => s.SalesQuotationStatusNavigation)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (salesQuotationTable == null)
            {
                return NotFound();
            }

            return View(salesQuotationTable);
        }

        // POST: SalesQuotationTables/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var salesQuotationTable = await (await OwnAsync()).FirstOrDefaultAsync(q => q.RecId == id);
            if (salesQuotationTable != null)
            {
                _context.SalesQuotationTables.Remove(salesQuotationTable);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SalesQuotationTableExists(long id)
        {
            return _context.SalesQuotationTables.Any(e => e.RecId == id);
        }
    }
}
