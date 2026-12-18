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
                ValidUntilDate = DateTime.UtcNow.Date.AddDays(14), // domyślnie 2 tygodnie ważności
                CreateToken = Guid.NewGuid() // jedna operacja utworzenia na otwarty formularz (US-007)
            };
            await PrepareDropdownsAsync(model);
            return View(model);
        }

        // POST: SalesQuotationTables/Create
        // Ponowienie tego samego formularza (ten sam token) zwraca wcześniej utworzoną ofertę zamiast duplikatu (US-007).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CreateToken,QuotationDate,ValidUntilDate,CustId,ProjectId,OpportunityId,CurrencyCode,PaymentTerms,DeliveryTermsId,Notes")] QuotationFormVM input)
        {
            var dataAreaId = await _company.CodeAsync();
            var accountId = _userContextService.RequireActor().AccountId;
            if (input.CreateToken == Guid.Empty)
            {
                // Formularz bez tokenu (np. otwarty przed wdrożeniem): nowy token, a zapis wymaga świadomego ponowienia.
                ModelState.AddModelError(string.Empty, "Formularz nie ma identyfikatora operacji. Sprawdź dane i zapisz ponownie.");
                ModelState.Remove(nameof(QuotationFormVM.CreateToken));
                input.CreateToken = Guid.NewGuid();
                await PrepareDropdownsAsync(input);
                return View(input);
            }

            var operations = new DocumentCreateOperations(_context);
            var requestHash = CreateRequestHash(input);
            // Udana operacja jest rozpoznawana przed walidacją i rezerwacją numeru: ponowienie nie zależy od zmian słowników.
            var completed = await operations.FindAsync(dataAreaId, DocumentCreateOperations.SalesQuotation, accountId, input.CreateToken);
            if (completed != null)
                return await CompletedCreateAsync(completed, requestHash, input);

            await ValidateHeaderAsync(dataAreaId, input);
            var statusId = await ResolveDraftStatusAsync();
            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(input);
                return View(input);
            }

            var employeeRecId = await _userContextService.RequireEmployeeRecIdAsync();
            long quotationRecId;
            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                // Zajęcie operacji przed numerem: równoległe żądanie z tym samym tokenem czeka tutaj i nie rezerwuje numeru.
                var claim = await operations.TryClaimAsync(dataAreaId, DocumentCreateOperations.SalesQuotation, accountId, input.CreateToken, requestHash);
                if (claim == null)
                {
                    await transaction.RollbackAsync();
                    completed = await operations.FindAsync(dataAreaId, DocumentCreateOperations.SalesQuotation, accountId, input.CreateToken);
                    if (completed != null)
                        return await CompletedCreateAsync(completed, requestHash, input);
                    ModelState.AddModelError(string.Empty, "Nie udało się zapisać oferty. Sprawdź dane i ponów zapis.");
                    await PrepareDropdownsAsync(input);
                    return View(input);
                }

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
                    await operations.CompleteAsync(claim.Value, quotation.RecId);
                    await transaction.CommitAsync();
                }
                catch (DbUpdateException)
                {
                    // Numer lub klucz obcy odrzucone przez bazę: wycofanie usuwa też zajęcie operacji, bez cichego sukcesu.
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    ModelState.AddModelError(string.Empty, "Nie udało się zapisać oferty. Sprawdź dane i ponów zapis.");
                    await PrepareDropdownsAsync(input);
                    return View(input);
                }
                quotationRecId = quotation.RecId;
            }
            return RedirectToAction(nameof(Details), new { id = quotationRecId });
        }

        /// <summary>
        /// Wynik zatwierdzonej operacji: ta sama treść zwraca odnośnik do tej samej oferty, inna treść to jawny konflikt.
        /// Kontrola członkostwa spółki już się odbyła (filtr), a oferta jest czytana wyłącznie w bieżącej spółce.
        /// </summary>
        private async Task<IActionResult> CompletedCreateAsync(DocumentCreateOperation completed, string requestHash, QuotationFormVM input)
        {
            var quotation = completed.DocumentRecId == null ? null
                : await (await OwnAsync()).AsNoTracking().Where(q => q.RecId == completed.DocumentRecId)
                    .Select(q => new { q.RecId, q.QuotationId }).FirstOrDefaultAsync();
            if (quotation != null && string.Equals(completed.RequestHash, requestHash, StringComparison.Ordinal))
                return RedirectToAction(nameof(Details), new { id = quotation.RecId });

            ModelState.AddModelError(string.Empty, quotation == null
                ? "Ta operacja została już zakończona, ale jej oferta nie jest dostępna. Otwórz nowy formularz."
                : $"Ten formularz utworzył już ofertę {quotation.QuotationId} z innymi danymi. Otwórz ofertę albo nowy formularz.");
            await PrepareDropdownsAsync(input);
            var conflict = View(input);
            conflict.StatusCode = StatusCodes.Status409Conflict;
            return conflict;
        }

        /// <summary>Treść żądania utworzenia w postaci znormalizowanej jak przy zapisie (daty bez czasu, uwagi po przycięciu).</summary>
        private static string CreateRequestHash(QuotationFormVM input) => DocumentCreateOperations.Hash(
            "v2", input.QuotationDate?.Date, input.ValidUntilDate?.Date, input.CustId, input.ProjectId, input.CurrencyCode,
            input.PaymentTerms, input.DeliveryTermsId, string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(), input.OpportunityId);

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
            target.OpportunityId = input.OpportunityId;
            target.CurrencyCode = input.CurrencyCode;
            target.PaymentTerms = input.PaymentTerms;
            target.DeliveryTermsId = input.DeliveryTermsId;
            target.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        }

        /// <summary>Daty, klient i projekt spółki, słowniki: błędy trafiają do ModelState, nic nie jest zgadywane.</summary>
        private async Task ValidateHeaderAsync(string dataAreaId, QuotationFormVM input, long? unchangedCustId = null, long? unchangedOpportunityId = null)
        {
            var opportunityError = await OpportunityErrorAsync(_context, dataAreaId, input.OpportunityId, input.CustId, unchangedOpportunityId);
            if (opportunityError != null) ModelState.AddModelError(nameof(QuotationFormVM.OpportunityId), opportunityError);
            if (input.QuotationDate == null) ModelState.AddModelError(nameof(QuotationFormVM.QuotationDate), "Podaj datę oferty.");
            if (input.ValidUntilDate == null) ModelState.AddModelError(nameof(QuotationFormVM.ValidUntilDate), "Podaj datę ważności.");
            if (input.QuotationDate != null && input.ValidUntilDate != null && input.ValidUntilDate.Value.Date < input.QuotationDate.Value.Date)
                ModelState.AddModelError(nameof(QuotationFormVM.ValidUntilDate), "Data ważności nie może być wcześniejsza niż data oferty.");
            var referenceError = await ValidateReferencesAsync(dataAreaId, input.CustId, input.ProjectId, unchangedCustId);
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
            // Szanse otwarte w spółce oraz już wskazana (także zamknięta), aby edycja jej nie gubiła.
            var company = await _company.CodeAsync();
            ViewData["OpportunityId"] = new SelectList(await _context.CrmOpportunityTables.AsNoTracking().InCompany(company)
                .Where(o => o.Outcome == OpportunityOutcome.Open || o.RecId == model.OpportunityId)
                .OrderBy(o => o.Title)
                .Select(o => new { o.RecId, Text = o.Title + " (" + o.Cust.CustAlias + ")" }).ToListAsync(), "RecId", "Text", model.OpportunityId);
        }

        /// <summary>
        /// TSK-017: oferta może wskazać otwartą szansę tej samej spółki i tego samego klienta. Już powiązana szansa może być
        /// zamknięta (oferty nie są przepinane), ale klient oferty musi nadal być klientem szansy.
        /// </summary>
        public static async Task<string?> OpportunityErrorAsync(AppDbContext db, string dataAreaId, long? opportunityId, long custId, long? unchangedOpportunityId)
        {
            if (opportunityId == null) return null;
            var opportunity = await db.CrmOpportunityTables.AsNoTracking().InCompany(dataAreaId).Where(o => o.RecId == opportunityId)
                .Select(o => new { o.CustId, o.Outcome }).FirstOrDefaultAsync();
            if (opportunity == null) return "Wybrana szansa nie istnieje w tej spółce.";
            if (opportunity.CustId != custId) return "Szansa należy do innego klienta niż oferta.";
            if (opportunity.Outcome != OpportunityOutcome.Open && opportunityId != unchangedOpportunityId)
                return "Ofertę można powiązać tylko z otwartą szansą.";
            return null;
        }

        private static QuotationFormVM ToForm(SalesQuotationTable q) => new()
        {
            RecId = q.RecId, Version = q.Version, QuotationId = q.QuotationId, StatusName = q.SalesQuotationStatusNavigation?.StatusName,
            QuotationDate = q.QuotationDate, ValidUntilDate = q.ValidUntilDate, CustId = q.CustId, ProjectId = q.ProjectId, OpportunityId = q.OpportunityId,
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
        public async Task<IActionResult> Edit(long id, [Bind("RecId,Version,QuotationDate,ValidUntilDate,CustId,ProjectId,OpportunityId,CurrencyCode,PaymentTerms,DeliveryTermsId,Notes")] QuotationFormVM input)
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

            await ValidateHeaderAsync(entity.DataAreaId, input, entity.CustId, entity.OpportunityId); // zachowany klient dokumentu może być już wycofany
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
