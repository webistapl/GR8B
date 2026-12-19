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
using Gr8B.Security;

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
        private readonly SalesQuotationReleaseService _release;
        private readonly SalesQuotationConversionService _conversion;
        private readonly SalesQuotationCopyService _copy;

        public SalesQuotationTablesController(AppDbContext context, IUserContextService userContextService, NumberSequenceService numberSequenceService, IDropdownProvider dropdowns, ICompanyContext company,
            SalesQuotationReleaseService? release = null, SalesQuotationConversionService? conversion = null, SalesQuotationCopyService? copy = null)
        {
            _copy = copy ?? new SalesQuotationCopyService(context, numberSequenceService);
            _conversion = conversion ?? new SalesQuotationConversionService(context, numberSequenceService);
            _company = company;
            _release = release ?? new SalesQuotationReleaseService(context, new ClosedFinanceProfileGate());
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
            var vm = await BuildDetailsAsync(id);
            return vm == null ? NotFound() : View(vm);
        }

        private async Task<SalesQuotationTableVM?> BuildDetailsAsync(long id, IEnumerable<string>? errors = null)
        {
            var quotation = await (await OwnAsync()).AsNoTracking()
                .Include(q => q.Cust)
                .Include(q => q.Project)
                .Include(q => q.CurrencyCodeNavigation)
                .Include(q => q.SalesQuotationStatusNavigation)
                .FirstOrDefaultAsync(q => q.RecId == id);

            if (quotation == null)
                return null;

            var lines = await _context.SalesQuotationLines.AsNoTracking()
                .Where(l => l.QuotationId == id)
                .Include(l => l.Item)
                .OrderBy(l => l.LineNum)
                .ToListAsync();

            var order = quotation.SalesOrderId == null ? null : await _context.SalesOrders.AsNoTracking().InCompany(quotation.DataAreaId)
                .Where(o => o.RecId == quotation.SalesOrderId).Select(o => new { o.RecId, o.SalesOrderId }).FirstOrDefaultAsync();

            return new SalesQuotationTableVM
            {
                Quotation = quotation,
                Lines = lines,
                IsEditable = quotation.SalesQuotationStatusNavigation?.StatusCode == QuotationStatusCodes.Draft,
                IsReleased = quotation.SalesQuotationStatusNavigation?.StatusCode == QuotationStatusCodes.Released,
                ReleaseKey = Guid.NewGuid(),
                Versions = await _context.SalesQuotationVersions.AsNoTracking().InCompany(quotation.DataAreaId)
                    .Where(v => v.QuotationRecId == id).OrderByDescending(v => v.VersionNo).ToListAsync(),
                Changes = await _context.SalesQuotationStatusChanges.AsNoTracking().InCompany(quotation.DataAreaId)
                    .Where(c => c.QuotationRecId == id).OrderByDescending(c => c.ChangedDateTime).ThenByDescending(c => c.RecId).ToListAsync(),
                ActionErrors = errors?.ToList() ?? new List<string>(),
                Order = order == null ? null : (order.RecId, order.SalesOrderId),
                StatusCode = quotation.SalesQuotationStatusNavigation?.StatusCode,
                CopiedFrom = quotation.CopiedFromQuotationRecId == null ? null : await _context.SalesQuotationTables.AsNoTracking().InCompany(quotation.DataAreaId)
                    .Where(q => q.RecId == quotation.CopiedFromQuotationRecId).Select(q => q.QuotationId).FirstOrDefaultAsync(),
                CopiedTo = await _context.SalesQuotationTables.AsNoTracking().InCompany(quotation.DataAreaId)
                    .Where(q => q.CopiedFromQuotationRecId == quotation.RecId).OrderBy(q => q.RecId)
                    .Select(q => new SelectListItem(q.QuotationId, q.RecId.ToString())).ToListAsync(),
                OrderTypes = await _context.OrderTypeTables.AsNoTracking().OrderBy(t => t.TypeName)
                    .Select(t => new SelectListItem(t.TypeName, t.RecId.ToString())).ToListAsync(),
                Items = await _context.InventTables.AsNoTracking().InCompany(quotation.DataAreaId).Where(i => i.IsActive)
                    .OrderBy(i => i.ItemId)
                    .Select(i => new SelectListItem(i.ItemId + " - " + i.ItemName, i.RecId.ToString()))
                    .ToListAsync()
            };
        }

        private QuotationActor Actor(long employeeId) => new(employeeId, _userContextService.RequireActor().AccountId);

        /// <summary>Sukces: powrót na kartę (PRG). Odmowa: karta z błędami i kodem odpowiedzi; dane pozostają bez zmian.</summary>
        private async Task<IActionResult> ActionResultAsync(long id, QuotationActionResult result)
        {
            if (result.Success)
                return RedirectToAction(nameof(Details), new { id });
            _context.ChangeTracker.Clear();
            var vm = await BuildDetailsAsync(id, result.Errors);
            if (vm == null)
                return NotFound();
            Response.StatusCode = result.Outcome switch
            {
                QuotationOutcome.Conflict => StatusCodes.Status409Conflict,
                QuotationOutcome.Blocked => StatusCodes.Status403Forbidden,
                QuotationOutcome.NotFound => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status400BadRequest
            };
            return View(nameof(Details), vm);
        }

        // POST: SalesQuotationTables/Release/5 — TSK-020: wydanie wersji (migawka, stan WYD, dziennik). Wymaga prawa SalesQuotation.Release.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireOperationRight(OperationRights.SalesQuotationRelease)]
        public async Task<IActionResult> Release(long id, uint version, Guid requestKey)
        {
            if (requestKey == Guid.Empty)
                return await ActionResultAsync(id, new QuotationActionResult(QuotationOutcome.Invalid, null, new[] { "Formularz nie ma identyfikatora operacji. Odśwież stronę." }));
            var employee = await _userContextService.RequireEmployeeRecIdAsync();
            var result = await _release.ReleaseAsync(new ReleaseQuotationCommand(await _company.CodeAsync(), id, version, requestKey, Actor(employee)));
            return await ActionResultAsync(id, result);
        }

        // POST: SalesQuotationTables/NewRevision/5 — wydana oferta wraca do szkicu; wydane wersje pozostają bez zmian.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireOperationRight(OperationRights.SalesQuotationRelease)]
        public async Task<IActionResult> NewRevision(long id, uint version, string? reason)
        {
            var employee = await _userContextService.RequireEmployeeRecIdAsync();
            return await ActionResultAsync(id, await _release.NewRevisionAsync(await _company.CodeAsync(), id, version, reason, Actor(employee)));
        }

        // POST: SalesQuotationTables/RecordHandover/5 — data i kanał przekazania wersji klientowi; nie zmienia treści wersji.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireOperationRight(OperationRights.SalesQuotationRelease)]
        public async Task<IActionResult> RecordHandover(long id, long versionId, DateOnly? handoverDate, string? channel)
        {
            var employee = await _userContextService.RequireEmployeeRecIdAsync();
            return await ActionResultAsync(id, await _release.RecordHandoverAsync(await _company.CodeAsync(), id, versionId, handoverDate, channel, Actor(employee)));
        }

        // POST: SalesQuotationTables/Convert/5 — TSK-023/024: jedno robocze zamówienie z najnowszej wydanej wersji.
        // Ponowienie zwraca istniejące zamówienie; wymaga prawa SalesOrder.Maintain.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireOperationRight(OperationRights.SalesOrderMaintain)]
        public async Task<IActionResult> Convert(long id, long versionId, long orderTypeId)
        {
            var employee = await _userContextService.RequireEmployeeRecIdAsync();
            var result = await _conversion.ConvertAsync(new ConvertQuotationCommand(await _company.CodeAsync(), id, versionId, orderTypeId, Actor(employee)));
            if (result.Success)
                return RedirectToAction("Details", "SalesOrders", new { id = result.OrderRecId });
            return await ActionResultAsync(id, new QuotationActionResult(result.Outcome, null, result.Errors));
        }

        // POST: SalesQuotationTables/MarkLost/5 — US-012: wydana oferta bez zamówienia przechodzi w stan Utracona (UTR) z powodem.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireOperationRight(OperationRights.SalesQuotationRelease)]
        public async Task<IActionResult> MarkLost(long id, uint version, string? reason)
        {
            var employee = await _userContextService.RequireEmployeeRecIdAsync();
            return await ActionResultAsync(id, await _release.MarkLostAsync(await _company.CodeAsync(), id, version, reason, Actor(employee)));
        }

        // POST: SalesQuotationTables/CopyToNew/5 — US-012: nowa oferta robocza z ostatniej wydanej wersji; źródło bez zmian.
        // Jak „Nowa oferta” nie wymaga osobnego prawa; ten sam token formularza zwraca istniejącą kopię.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CopyToNew(long id, Guid token)
        {
            var employee = await _userContextService.RequireEmployeeRecIdAsync();
            var result = await _copy.CopyAsync(new CopyQuotationCommand(await _company.CodeAsync(), id, token, Actor(employee)));
            if (result.Success)
                return RedirectToAction(nameof(Details), new { id = result.QuotationRecId });
            return await ActionResultAsync(id, new QuotationActionResult(result.Outcome, null, result.Errors));
        }

        // GET: SalesQuotationTables/QuotationVersion/5?versionNo=1 — treść wydanej wersji (migawka).
        public async Task<IActionResult> QuotationVersion(long id, int versionNo)
        {
            var code = await _company.CodeAsync();
            var version = await _context.SalesQuotationVersions.AsNoTracking().InCompany(code)
                .Include(v => v.Lines.OrderBy(l => l.LineNum))
                .FirstOrDefaultAsync(v => v.QuotationRecId == id && v.VersionNo == versionNo);
            return version == null ? NotFound() : View(version);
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

                // Szansa: blokada wiersza i ponowne sprawdzenie w transakcji zapisu (review P1). Równoległe zamknięcie szansy
                // albo zmiana jej klienta czeka na tę transakcję albo jest widoczna tutaj — numer nie jest wtedy rezerwowany.
                var lockedError = await LockedOpportunityErrorAsync(dataAreaId, input.OpportunityId, input.CustId, null);
                if (lockedError != null)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError(nameof(QuotationFormVM.OpportunityId), lockedError);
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
            if (quotation != null && (string.Equals(completed.RequestHash, requestHash, StringComparison.Ordinal)
                                      || string.Equals(completed.RequestHash, LegacyRequestHash(input), StringComparison.Ordinal)))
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

        /// <summary>
        /// Skrót v1 (sprzed pola szansy) dla operacji zapisanych przed wdrożeniem TSK-017 (review P2): ponowienie tej samej treści
        /// bez szansy nadal zwraca tę samą ofertę. Żądanie ze wskazaną szansą nie ma odpowiednika v1, więc daje konflikt.
        /// </summary>
        private static string? LegacyRequestHash(QuotationFormVM input) => input.OpportunityId != null ? null : DocumentCreateOperations.Hash(
            "v1", input.QuotationDate?.Date, input.ValidUntilDate?.Date, input.CustId, input.ProjectId, input.CurrencyCode,
            input.PaymentTerms, input.DeliveryTermsId, string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim());

        /// <summary>Blokuje wiersz wskazanej szansy i sprawdza ją ponownie na świeżym odczycie (w otwartej transakcji).</summary>
        private async Task<string?> LockedOpportunityErrorAsync(string dataAreaId, long? opportunityId, long custId, long? unchangedOpportunityId)
        {
            if (opportunityId == null) return null;
            await OpportunityLocks.LockAsync(_context, dataAreaId, opportunityId.Value, HttpContext?.RequestAborted ?? default);
            return await OpportunityErrorAsync(_context, dataAreaId, opportunityId, custId, unchangedOpportunityId);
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
        /// <summary>Klucz obcy oferty do szansy razem z klientem (migracja QuotationOpportunityCustomer).</summary>
        public const string OpportunityCustomerConstraint = "FK_SalesQuotationTable_OpportunityCustomer";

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
            await using var transaction = await _context.Database.BeginTransactionAsync();
            // Szansa jest sprawdzana ponownie pod blokadą wiersza, w transakcji zapisu (review P1).
            var lockedError = await LockedOpportunityErrorAsync(entity.DataAreaId, input.OpportunityId, input.CustId, entity.OpportunityId);
            if (lockedError != null)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(nameof(QuotationFormVM.OpportunityId), lockedError);
                await PrepareDropdownsAsync(input);
                return View(input);
            }
            // Wersja z formularza jest wartością oryginalną: zapis zmienionego w międzyczasie dokumentu kończy się konfliktem.
            _context.Entry(entity).Property(e => e.Version).OriginalValue = input.Version;
            Apply(entity, input);
            entity.ModifiedBy = employeeRecId;
            entity.ModifiedDateTime = DateTime.UtcNow;
            try
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException
                && ex.InnerException is Npgsql.PostgresException { ConstraintName: OpportunityCustomerConstraint })
            {
                await transaction.RollbackAsync();
                _context.ChangeTracker.Clear();
                ModelState.AddModelError(nameof(QuotationFormVM.OpportunityId), "Szansa należy do innego klienta niż oferta.");
                await PrepareDropdownsAsync(input);
                return View(input);
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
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
            var salesQuotationTable = await (await OwnAsync()).Include(q => q.SalesQuotationStatusNavigation).FirstOrDefaultAsync(q => q.RecId == id);
            if (salesQuotationTable != null)
            {
                // Oferta z wydaną wersją (albo poza szkicem) jest historią przekazaną klientowi: nie wolno jej usunąć.
                if (salesQuotationTable.SalesQuotationStatusNavigation?.StatusCode != QuotationStatusCodes.Draft
                    || await _context.SalesQuotationVersions.AnyAsync(v => v.QuotationRecId == id))
                    return Conflict("Oferty z wydaną wersją nie można usunąć.");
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
