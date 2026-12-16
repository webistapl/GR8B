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
        private async Task<string?> ValidateReferencesAsync(string dataAreaId, long custId, long? projectId)
        {
            if (!await _context.CustTables.AnyAsync(c => c.RecId == custId && c.DataAreaId == dataAreaId))
                return "Wybrany klient nie istnieje w tej spółce.";
            if (projectId != null && !await _context.ProjTables.AnyAsync(p => p.RecId == projectId && p.DataAreaId == dataAreaId))
                return "Wybrany projekt nie istnieje w tej spółce.";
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
                IsEditable = quotation.SalesQuotationStatusNavigation?.StatusCode == SalesQuotationLinesController.EditableStatusCode,
                Items = await _context.InventTables.AsNoTracking().Where(i => i.IsActive)
                    .OrderBy(i => i.ItemId)
                    .Select(i => new SelectListItem(i.ItemId + " - " + i.ItemName, i.RecId.ToString()))
                    .ToListAsync()
            };

            return View(vm);
        }

        // GET: SalesQuotationTables/Create
        public async Task<IActionResult> Create()
        {
            // Domyślne wartości tylko z istniejących wierszy słowników; pusty słownik zostaje bez wyboru (bez RecId = 0).
            var model = new QuotationFormVM
            {
                CurrencyCode = await _context.CurrencyTables.Where(c => c.CurrencyCode == "PLN").Select(c => c.RecId).FirstOrDefaultAsync(),
                PaymentTerms = await _context.PaymentTermsTables.Where(p => p.IsDefault == true).Select(p => (long?)p.RecId).FirstOrDefaultAsync(),
                QuotationDate = DateTime.UtcNow.Date,
                ValidUntilDate = DateTime.UtcNow.Date.AddDays(14) // domyślnie 2 tygodnie ważności
            };
            await PrepareDropdownsAsync(model);
            return View(model);
        }

        // POST: SalesQuotationTables/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("QuotationDate,ValidUntilDate,CustId,ProjectId,CurrencyCode,PaymentTerms,DeliveryTermsId,Notes")] QuotationFormVM input)
        {
            var dataAreaId = await _company.CodeAsync();
            await ValidateHeaderAsync(dataAreaId, input);
            var statusId = await ResolveDraftStatusAsync();
            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(input);
                return View(input);
            }

            var employeeRecId = await _userContextService.RequireEmployeeRecIdAsync();
            // Numer nadaje serwer w numeracji spółki; użytkownik go nie podaje i nie edytuje.
            var quotationId = await _numberSequenceService.GetNextNumberAsync("SQ", dataAreaId, employeeRecId);
            var now = DateTime.UtcNow;
            var quotation = new SalesQuotationTable
            {
                DataAreaId = dataAreaId, QuotationId = quotationId, SalesQuotationStatus = statusId!.Value,
                CreatedBy = employeeRecId, ModifiedBy = employeeRecId, CreatedDateTime = now, ModifiedDateTime = now
            };
            Apply(quotation, input);
            _context.Add(quotation);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Numer lub klucz obcy odrzucone przez bazę (np. równoległy zapis): bez cichego sukcesu.
                _context.ChangeTracker.Clear();
                ModelState.AddModelError(string.Empty, "Nie udało się zapisać oferty. Sprawdź dane i ponów zapis.");
                await PrepareDropdownsAsync(input);
                return View(input);
            }
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Status roboczy ustawia serwer: jedyny aktywny status domyślny; w przeciwnym razie błąd modelu.</summary>
        private async Task<long?> ResolveDraftStatusAsync()
        {
            var defaults = await _context.SalesQuotationStatuses.AsNoTracking().Where(s => s.IsDefault && s.IsActive)
                .Select(s => new { s.RecId, s.StatusCode }).Take(2).ToListAsync();
            if (defaults.Count == 1 && defaults[0].StatusCode == SalesQuotationLinesController.EditableStatusCode)
                return defaults[0].RecId;
            ModelState.AddModelError(string.Empty, "Słownik statusów ofert musi mieć dokładnie jeden aktywny status domyślny o kodzie ROB.");
            return null;
        }

        private static void Apply(SalesQuotationTable target, QuotationFormVM input)
        {
            target.QuotationDate = input.QuotationDate!.Value.Date;
            target.ValidUntilDate = input.ValidUntilDate!.Value.Date;
            target.CustId = input.CustId;
            target.ProjectId = input.ProjectId;
            target.CurrencyCode = input.CurrencyCode;
            target.PaymentTerms = input.PaymentTerms;
            target.DeliveryTermsId = input.DeliveryTermsId;
            target.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        }

        /// <summary>Daty, klient i projekt spółki, słowniki: błędy trafiają do ModelState, nic nie jest zgadywane.</summary>
        private async Task ValidateHeaderAsync(string dataAreaId, QuotationFormVM input)
        {
            if (input.QuotationDate == null) ModelState.AddModelError(nameof(QuotationFormVM.QuotationDate), "Podaj datę oferty.");
            if (input.ValidUntilDate == null) ModelState.AddModelError(nameof(QuotationFormVM.ValidUntilDate), "Podaj datę ważności.");
            if (input.QuotationDate != null && input.ValidUntilDate != null && input.ValidUntilDate.Value.Date < input.QuotationDate.Value.Date)
                ModelState.AddModelError(nameof(QuotationFormVM.ValidUntilDate), "Data ważności nie może być wcześniejsza niż data oferty.");
            var referenceError = await ValidateReferencesAsync(dataAreaId, input.CustId, input.ProjectId);
            if (referenceError != null) ModelState.AddModelError(string.Empty, referenceError);
            if (!await _context.CurrencyTables.AnyAsync(c => c.RecId == input.CurrencyCode))
                ModelState.AddModelError(nameof(QuotationFormVM.CurrencyCode), "Wybierz walutę ze słownika.");
            if (input.PaymentTerms != null && !await _context.PaymentTermsTables.AnyAsync(p => p.RecId == input.PaymentTerms))
                ModelState.AddModelError(nameof(QuotationFormVM.PaymentTerms), "Wybrane warunki płatności nie istnieją.");
            if (input.DeliveryTermsId != null && !await _context.DeliveryTerms.AnyAsync(d => d.RecId == input.DeliveryTermsId))
                ModelState.AddModelError(nameof(QuotationFormVM.DeliveryTermsId), "Wybrane warunki dostawy nie istnieją.");
        }

        private async Task PrepareDropdownsAsync(QuotationFormVM model)
        {
            ViewData["CurrencyCode"] = await _dropdowns.GetCurrencyListAsync(model.CurrencyCode);
            ViewData["CustId"] = await _dropdowns.GetCustomerListAsync(model.CustId);
            ViewData["DeliveryTermsId"] = await _dropdowns.GetDeliveryTermsListAsync(model.DeliveryTermsId);
            ViewData["PaymentTerms"] = await _dropdowns.GetPaymentTermsListAsync(model.PaymentTerms);
            ViewData["ProjectId"] = await _dropdowns.GetProjectListAsync(model.ProjectId);
        }

        private static QuotationFormVM ToForm(SalesQuotationTable q) => new()
        {
            RecId = q.RecId, Version = q.Version, QuotationId = q.QuotationId, StatusName = q.SalesQuotationStatusNavigation?.StatusName,
            QuotationDate = q.QuotationDate, ValidUntilDate = q.ValidUntilDate, CustId = q.CustId, ProjectId = q.ProjectId,
            CurrencyCode = q.CurrencyCode, PaymentTerms = q.PaymentTerms, DeliveryTermsId = q.DeliveryTermsId, Notes = q.Notes
        };

        // GET: SalesQuotationTables/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
                return NotFound();
            var quotation = await (await OwnAsync()).AsNoTracking().Include(q => q.SalesQuotationStatusNavigation).FirstOrDefaultAsync(q => q.RecId == id);
            if (quotation == null)
                return NotFound();
            if (quotation.SalesQuotationStatusNavigation?.StatusCode != SalesQuotationLinesController.EditableStatusCode)
                return Conflict("Nagłówek oferty można zmieniać tylko w statusie roboczym.");
            var model = ToForm(quotation);
            await PrepareDropdownsAsync(model);
            return View(model);
        }

        // POST: SalesQuotationTables/Edit/5
        // Status, numer, zamówienie i autorstwo zostają bez zmian; wersja z formularza chroni przed utratą aktualizacji.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,Version,QuotationDate,ValidUntilDate,CustId,ProjectId,CurrencyCode,PaymentTerms,DeliveryTermsId,Notes")] QuotationFormVM input)
        {
            if (id != input.RecId)
                return NotFound();
            var entity = await (await OwnAsync()).Include(q => q.SalesQuotationStatusNavigation).FirstOrDefaultAsync(q => q.RecId == id);
            if (entity == null)
                return NotFound();
            if (entity.SalesQuotationStatusNavigation?.StatusCode != SalesQuotationLinesController.EditableStatusCode)
                return Conflict("Nagłówek oferty można zmieniać tylko w statusie roboczym.");
            input.QuotationId = entity.QuotationId;
            input.StatusName = entity.SalesQuotationStatusNavigation?.StatusName;

            await ValidateHeaderAsync(entity.DataAreaId, input);
            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(input);
                return View(input);
            }

            var employeeRecId = await _userContextService.RequireEmployeeRecIdAsync();
            // Wersja z formularza jest wartością oryginalną: zapis zmienionego w międzyczasie dokumentu kończy się konfliktem.
            _context.Entry(entity).Property(e => e.Version).OriginalValue = input.Version;
            Apply(entity, input);
            entity.ModifiedBy = employeeRecId;
            entity.ModifiedDateTime = DateTime.UtcNow;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                var current = await (await OwnAsync()).AsNoTracking().Include(q => q.SalesQuotationStatusNavigation).FirstOrDefaultAsync(q => q.RecId == id);
                if (current == null)
                    return NotFound();
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, "Dokument został zmieniony przez inną osobę. Poniżej są aktualne dane; sprawdź je i ponów edycję.");
                var model = ToForm(current);
                await PrepareDropdownsAsync(model);
                return View(model);
            }
            return RedirectToAction(nameof(Index));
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
