using Gr8B.Companies;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers
{
    /// <summary>
    /// Faktury robocze (TSK-011). Faktura należy do spółki; klient, projekt i zamówienie muszą być z tej samej spółki
    /// (złożone FK w bazie, sprawdzenie także w kontrolerze). Formularz przyjmuje wyłącznie dane nagłówka dokumentu
    /// roboczego: statusy, płatności, kwoty, księgowanie, eksport, spółkę i autorstwo ustawia serwer, a referencje
    /// bez obsługi w aplikacji (oferta, umowa, WZ, adres, kontakt, MPK) nie są przyjmowane z formularza.
    /// Zapis nieaktualnej wersji kończy się konfliktem. Semantykę szkicu rozliczenia zastępuje SettlementDraft (US-017/018).
    /// </summary>
    [RequireCompany]
    public class SalesInvoiceTablesController : Controller
    {
        private const string ConflictMessage = "Faktura została zmieniona przez inną osobę. Odśwież stronę i ponów zmianę.";

        private const string NumberTakenMessage = "Faktura o tym numerze już istnieje w tej spółce.";

        // Pola formularza, które użytkownik może ustawić w dokumencie roboczym. Statusy (faktury, płatności, akceptacji,
        // zgodności podatkowej), kwoty, data księgowania i znacznik e-faktury nie są danymi formularza: ustala je serwer,
        // a reguły finansowe czekają na P06 i US-017/018. Spółka, wersja, autorstwo, księgowanie i eksport są serwerowe.
        private const string EditableFields = "InvoiceId,InvoiceType,InvoiceDate,DueDate,DocumentDate,CurrencyCode,ExchangeRate,SalesOrderId,CustId,ProjectId,Notes,InternalComments";

        private readonly AppDbContext _context;
        private readonly ICompanyContext _company;
        private readonly IUserContextService _user;

        public SalesInvoiceTablesController(AppDbContext context, ICompanyContext company, IUserContextService user)
        {
            _context = context;
            _company = company;
            _user = user;
        }

        private async Task<IQueryable<SalesInvoiceTable>> OwnAsync() => _context.SalesInvoiceTables.InCompany(await _company.CodeAsync());

        private async Task<IQueryable<SalesInvoiceTable>> OwnWithNamesAsync() => (await OwnAsync())
            .Include(s => s.Cust)
            .Include(s => s.InvoiceStatusNavigation)
            .Include(s => s.InvoiceTypeNavigation)
            .Include(s => s.PaymentStatusNavigation)
            .Include(s => s.Project)
            .Include(s => s.SalesOrder)
            .Include(s => s.TaxComplianceNavigation);

        public async Task<IActionResult> Index(string search)
        {
            var query = await OwnWithNamesAsync();
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c => c.Cust.CustName.Contains(search));
            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> Details(long? id)
        {
            if (id == null) return NotFound();
            var invoice = await (await OwnWithNamesAsync()).FirstOrDefaultAsync(m => m.RecId == id);
            return invoice == null ? NotFound() : View(invoice);
        }

        public async Task<IActionResult> Create()
        {
            var invoice = new SalesInvoiceTable();
            await FillListsAsync(invoice);
            return View(invoice);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(EditableFields)] SalesInvoiceTable input)
        {
            var dataAreaId = await _company.CodeAsync();
            ClearServerFields();
            await ValidateAsync(input, dataAreaId, null);
            if (!ModelState.IsValid)
            {
                await FillListsAsync(input);
                return View(input);
            }

            // Nowa encja z pól edytowalnych: spółka, autor, stan i kwoty zawsze pochodzą z serwera. Dokument roboczy
            // nie ma pozycji, więc kwoty są zerowe; statusy pozostają puste do decyzji US-017/018 (bez kodów z RecId).
            var invoice = new SalesInvoiceTable
            {
                DataAreaId = dataAreaId,
                NetAmount = 0,
                TaxAmount = 0,
                GrossAmount = 0,
                PaidAmount = 0,
                DiscountTotal = 0,
                IsPosted = false,
                IsExported = false,
                IsElectronic = false,
                CreatedBy = await _user.RequireEmployeeRecIdAsync(),
                CreatedDateTime = DateTime.UtcNow
            };
            Apply(invoice, input);
            _context.SalesInvoiceTables.Add(invoice);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsNumberTaken(ex))
            {
                // Równoległe utworzenie tego samego numeru: sprawdzenie przed zapisem nie wystarcza, rozstrzyga indeks.
                _context.ChangeTracker.Clear();
                ModelState.AddModelError(nameof(SalesInvoiceTable.InvoiceId), NumberTakenMessage);
                await FillListsAsync(input);
                return View(input);
            }
            catch (DbUpdateException ex) when (InvoiceSourceIntegrity.IsViolation(ex) || InvoiceSourceIntegrity.IsOrderWithoutProject(ex))
            {
                // Źródło zmieniło się równolegle po walidacji: baza odmawia, formularz wraca z danymi.
                _context.ChangeTracker.Clear();
                ModelState.AddModelError(string.Empty, InvoiceSourceIntegrity.IsOrderWithoutProject(ex)
                    ? InvoiceSourceIntegrity.OrderWithoutProjectMessage : InvoiceSourceIntegrity.ChangedSourceMessage);
                await FillListsAsync(input);
                return View(input);
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null) return NotFound();
            var invoice = await (await OwnAsync()).FirstOrDefaultAsync(i => i.RecId == id);
            if (invoice == null) return NotFound();
            await FillListsAsync(invoice);
            return View(invoice);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, uint version, [Bind(EditableFields)] SalesInvoiceTable input)
        {
            var dataAreaId = await _company.CodeAsync();
            var invoice = await (await OwnAsync()).FirstOrDefaultAsync(i => i.RecId == id);
            if (invoice == null) return NotFound();

            ClearServerFields();
            await ValidateAsync(input, dataAreaId, invoice);
            if (!ModelState.IsValid)
            {
                input.RecId = id;
                input.Version = version;
                await FillListsAsync(input);
                return View(input);
            }

            // Token ze strony jest wartością oryginalną: zmiana w międzyczasie kończy się konfliktem, nie cichym nadpisaniem.
            _context.Entry(invoice).Property(i => i.Version).OriginalValue = version;
            Apply(invoice, input);
            invoice.ModifiedBy = await _user.RequireEmployeeRecIdAsync();
            invoice.ModifiedDateTime = DateTime.UtcNow;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                var current = await (await OwnAsync()).FirstOrDefaultAsync(i => i.RecId == id);
                if (current == null) return NotFound();
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ConflictMessage);
                await FillListsAsync(current);
                return View(current);
            }
            catch (DbUpdateException ex) when (IsNumberTaken(ex) || InvoiceSourceIntegrity.IsViolation(ex) || InvoiceSourceIntegrity.IsOrderWithoutProject(ex))
            {
                _context.ChangeTracker.Clear();
                if (IsNumberTaken(ex)) ModelState.AddModelError(nameof(SalesInvoiceTable.InvoiceId), NumberTakenMessage);
                else ModelState.AddModelError(string.Empty, InvoiceSourceIntegrity.IsOrderWithoutProject(ex)
                    ? InvoiceSourceIntegrity.OrderWithoutProjectMessage : InvoiceSourceIntegrity.ChangedSourceMessage);
                input.RecId = id;
                input.Version = version;
                await FillListsAsync(input);
                return View(input);
            }
            return RedirectToAction(nameof(Index));
        }

        private static bool IsNumberTaken(DbUpdateException ex) =>
            ex.InnerException is Npgsql.PostgresException { SqlState: "23505", ConstraintName: "UQ_SalesInvoiceTable_Company_InvoiceId" };

        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null) return NotFound();
            var invoice = await (await OwnWithNamesAsync()).FirstOrDefaultAsync(m => m.RecId == id);
            return invoice == null ? NotFound() : View(invoice);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id, uint version)
        {
            var invoice = await (await OwnAsync()).FirstOrDefaultAsync(i => i.RecId == id);
            if (invoice == null) return NotFound();
            if (invoice.Version != version) return Conflict(ConflictMessage);

            _context.Entry(invoice).Property(i => i.Version).OriginalValue = version;
            _context.SalesInvoiceTables.Remove(invoice);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return Conflict(ConflictMessage);
            }
            return RedirectToAction(nameof(Index));
        }

        private static readonly HashSet<string> Editable = new(EditableFields.Split(','), StringComparer.Ordinal);

        /// <summary>
        /// Pola ustawiane przez serwer i właściwości nawigacyjne (np. Cust, niepuste w modelu, więc niejawnie wymagane)
        /// nie biorą udziału w walidacji formularza: sprawdzamy tylko pola edytowalne i referencje w ValidateAsync.
        /// </summary>
        private void ClearServerFields()
        {
            foreach (var key in ModelState.Keys.Where(k => !Editable.Contains(k)).ToList())
                ModelState.Remove(key);
        }

        private static void Apply(SalesInvoiceTable target, SalesInvoiceTable input)
        {
            target.InvoiceId = input.InvoiceId; target.InvoiceType = input.InvoiceType;
            target.InvoiceDate = input.InvoiceDate; target.DueDate = input.DueDate; target.DocumentDate = input.DocumentDate;
            target.CurrencyCode = input.CurrencyCode; target.ExchangeRate = input.ExchangeRate;
            target.SalesOrderId = input.SalesOrderId; target.CustId = input.CustId; target.ProjectId = input.ProjectId;
            target.Notes = input.Notes; target.InternalComments = input.InternalComments;
        }

        /// <summary>Referencje muszą należeć do bieżącej spółki; baza dodatkowo egzekwuje to złożonymi kluczami obcymi.</summary>
        private async Task ValidateAsync(SalesInvoiceTable input, string dataAreaId, SalesInvoiceTable? stored)
        {
            if (string.IsNullOrWhiteSpace(input.InvoiceId))
                ModelState.AddModelError(nameof(SalesInvoiceTable.InvoiceId), "Podaj numer faktury.");
            else if (await _context.SalesInvoiceTables.InCompany(dataAreaId)
                .AnyAsync(i => i.InvoiceId == input.InvoiceId && (stored == null || i.RecId != stored.RecId)))
                ModelState.AddModelError(nameof(SalesInvoiceTable.InvoiceId), NumberTakenMessage);

            var customer = await MasterDataReferences.CustomerErrorAsync(_context, dataAreaId, input.CustId, stored?.CustId);
            if (customer != null) ModelState.AddModelError(nameof(SalesInvoiceTable.CustId), customer);

            // Spójność dokumentu (trwała reguła, egzekwowana też w bazie - InvoiceSourceIntegrity): zamówienie wyznacza klienta
            // i projekt faktury, a projekt przypisany do klienta - klienta. Projekt dotyczy jednego klienta.
            var project = input.ProjectId == null ? null : await _context.ProjTables.InCompany(dataAreaId)
                .Where(p => p.RecId == input.ProjectId).Select(p => new { p.CustId }).FirstOrDefaultAsync();
            if (input.ProjectId != null && project == null)
                ModelState.AddModelError(nameof(SalesInvoiceTable.ProjectId), "Wybrany projekt nie istnieje w tej spółce.");
            else if (project?.CustId != null && project.CustId != input.CustId)
                ModelState.AddModelError(nameof(SalesInvoiceTable.ProjectId), "Projekt dotyczy innego klienta niż faktura.");

            var order = input.SalesOrderId == null ? null : await _context.SalesOrders.InCompany(dataAreaId)
                .Where(o => o.RecId == input.SalesOrderId).Select(o => new { o.CustId, o.ProjId }).FirstOrDefaultAsync();
            if (input.SalesOrderId != null && order == null)
                ModelState.AddModelError(nameof(SalesInvoiceTable.SalesOrderId), "Wybrane zamówienie nie istnieje w tej spółce.");
            else if (order != null)
            {
                // Nowa faktura do zamówienia albo nowe powiązanie wymaga projektu zamówienia. Istniejące faktury do zamówień
                // bez projektu zostają bez automatycznych zmian i można je dalej edytować lub usunąć.
                if (order.ProjId == null && (stored == null || stored.SalesOrderId != input.SalesOrderId))
                    ModelState.AddModelError(nameof(SalesInvoiceTable.SalesOrderId), InvoiceSourceIntegrity.OrderWithoutProjectMessage);
                if (order.CustId != input.CustId)
                    ModelState.AddModelError(nameof(SalesInvoiceTable.SalesOrderId), "Zamówienie dotyczy innego klienta niż faktura.");
                if (order.ProjId != input.ProjectId)
                    ModelState.AddModelError(nameof(SalesInvoiceTable.ProjectId), order.ProjId == null
                        ? "Zamówienie nie ma projektu; faktura tego zamówienia też nie może go mieć."
                        : "Projekt faktury musi być projektem zamówienia.");
            }

            // Pozycje wskazujące pozycje zamówienia są związane z zamówieniem nagłówka (FK w bazie); zmiana zamówienia
            // odcięłaby je od źródła.
            if (stored != null && stored.SalesOrderId != input.SalesOrderId
                && await _context.SalesInvoiceLines.AnyAsync(l => l.DataAreaId == dataAreaId && l.InvoiceId == stored.RecId && l.SalesOrderId != null))
                ModelState.AddModelError(nameof(SalesInvoiceTable.SalesOrderId), "Faktura ma pozycje z zamówienia; nie można zmienić zamówienia źródłowego.");
        }

        private async Task FillListsAsync(SalesInvoiceTable invoice)
        {
            var dataAreaId = await _company.CodeAsync();
            ViewData["CustId"] = new SelectList(await _context.CustTables.InCompany(dataAreaId).OrderBy(c => c.CustName).ToListAsync(), "RecId", "CustName", invoice.CustId);
            ViewData["InvoiceType"] = new SelectList(_context.InvoiceTypes, "RecId", "RecId", invoice.InvoiceType);
            ViewData["ProjectId"] = new SelectList(await _context.ProjTables.InCompany(dataAreaId).OrderBy(p => p.ProjName).ToListAsync(), "RecId", "ProjName", invoice.ProjectId);
            ViewData["SalesOrderId"] = new SelectList(await _context.SalesOrders.InCompany(dataAreaId).OrderBy(o => o.SalesOrderId).ToListAsync(), "RecId", "SalesOrderId", invoice.SalesOrderId);
        }
    }
}
