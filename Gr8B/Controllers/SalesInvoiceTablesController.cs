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
    /// (złożone FK w bazie, sprawdzenie także w kontrolerze). Spółkę, autorstwo, księgowanie i eksport ustawia serwer,
    /// a zapis nieaktualnej wersji kończy się konfliktem. Semantykę szkicu rozliczenia zastępuje SettlementDraft (US-017/018).
    /// </summary>
    [RequireCompany]
    public class SalesInvoiceTablesController : Controller
    {
        private const string ConflictMessage = "Faktura została zmieniona przez inną osobę. Odśwież stronę i ponów zmianę.";

        // Pola formularza, które użytkownik może ustawić. Spółka, wersja, autorstwo, księgowanie i eksport są serwerowe.
        private const string EditableFields = "InvoiceId,InvoiceType,InvoiceDate,DueDate,PostingDate,DocumentDate,CurrencyCode,ExchangeRate,SalesOrderId,SalesQuotationId,SalesAgreementId,DeliveryNoteId,CustId,ShipToId,ContactPersonId,NetAmount,TaxAmount,GrossAmount,PaidAmount,OutstandingAmount,DiscountTotal,InvoiceStatus,PaymentStatus,ApprovalStatus,ProjectId,CostCenterId,IsElectronic,TaxCompliance,Notes,InternalComments";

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

            // Nowa encja z pól edytowalnych: spółka, autor, księgowanie i eksport zawsze pochodzą z serwera.
            var invoice = new SalesInvoiceTable
            {
                DataAreaId = dataAreaId,
                CreatedBy = await _user.RequireEmployeeRecIdAsync(),
                CreatedDateTime = DateTime.UtcNow
            };
            Apply(invoice, input);
            _context.SalesInvoiceTables.Add(invoice);
            await _context.SaveChangesAsync();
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
            return RedirectToAction(nameof(Index));
        }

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
            target.InvoiceDate = input.InvoiceDate; target.DueDate = input.DueDate;
            target.PostingDate = input.PostingDate; target.DocumentDate = input.DocumentDate;
            target.CurrencyCode = input.CurrencyCode; target.ExchangeRate = input.ExchangeRate;
            target.SalesOrderId = input.SalesOrderId; target.SalesQuotationId = input.SalesQuotationId;
            target.SalesAgreementId = input.SalesAgreementId; target.DeliveryNoteId = input.DeliveryNoteId;
            target.CustId = input.CustId; target.ShipToId = input.ShipToId; target.ContactPersonId = input.ContactPersonId;
            target.NetAmount = input.NetAmount; target.TaxAmount = input.TaxAmount; target.GrossAmount = input.GrossAmount;
            target.PaidAmount = input.PaidAmount; target.OutstandingAmount = input.OutstandingAmount; target.DiscountTotal = input.DiscountTotal;
            target.InvoiceStatus = input.InvoiceStatus; target.PaymentStatus = input.PaymentStatus; target.ApprovalStatus = input.ApprovalStatus;
            target.ProjectId = input.ProjectId; target.CostCenterId = input.CostCenterId; target.IsElectronic = input.IsElectronic;
            target.TaxCompliance = input.TaxCompliance; target.Notes = input.Notes; target.InternalComments = input.InternalComments;
        }

        /// <summary>Referencje muszą należeć do bieżącej spółki; baza dodatkowo egzekwuje to złożonymi kluczami obcymi.</summary>
        private async Task ValidateAsync(SalesInvoiceTable input, string dataAreaId, SalesInvoiceTable? stored)
        {
            if (string.IsNullOrWhiteSpace(input.InvoiceId))
                ModelState.AddModelError(nameof(SalesInvoiceTable.InvoiceId), "Podaj numer faktury.");
            else if (await _context.SalesInvoiceTables.InCompany(dataAreaId)
                .AnyAsync(i => i.InvoiceId == input.InvoiceId && (stored == null || i.RecId != stored.RecId)))
                ModelState.AddModelError(nameof(SalesInvoiceTable.InvoiceId), "Faktura o tym numerze już istnieje w tej spółce.");

            var customer = await MasterDataReferences.CustomerErrorAsync(_context, dataAreaId, input.CustId, stored?.CustId);
            if (customer != null) ModelState.AddModelError(nameof(SalesInvoiceTable.CustId), customer);

            if (input.ProjectId != null && !await _context.ProjTables.InCompany(dataAreaId).AnyAsync(p => p.RecId == input.ProjectId))
                ModelState.AddModelError(nameof(SalesInvoiceTable.ProjectId), "Wybrany projekt nie istnieje w tej spółce.");

            if (input.SalesOrderId != null && !await _context.SalesOrders.InCompany(dataAreaId).AnyAsync(o => o.RecId == input.SalesOrderId))
                ModelState.AddModelError(nameof(SalesInvoiceTable.SalesOrderId), "Wybrane zamówienie nie istnieje w tej spółce.");
        }

        private async Task FillListsAsync(SalesInvoiceTable invoice)
        {
            var dataAreaId = await _company.CodeAsync();
            ViewData["CustId"] = new SelectList(await _context.CustTables.InCompany(dataAreaId).OrderBy(c => c.CustName).ToListAsync(), "RecId", "CustName", invoice.CustId);
            ViewData["InvoiceStatus"] = new SelectList(_context.InvoiceStatuses, "RecId", "RecId", invoice.InvoiceStatus);
            ViewData["InvoiceType"] = new SelectList(_context.InvoiceTypes, "RecId", "RecId", invoice.InvoiceType);
            ViewData["PaymentStatus"] = new SelectList(_context.PaymentStatuses, "RecId", "RecId", invoice.PaymentStatus);
            ViewData["ProjectId"] = new SelectList(await _context.ProjTables.InCompany(dataAreaId).OrderBy(p => p.ProjName).ToListAsync(), "RecId", "ProjName", invoice.ProjectId);
            ViewData["SalesOrderId"] = new SelectList(await _context.SalesOrders.InCompany(dataAreaId).OrderBy(o => o.SalesOrderId).ToListAsync(), "RecId", "SalesOrderId", invoice.SalesOrderId);
            ViewData["TaxCompliance"] = new SelectList(_context.TaxCompliances, "RecId", "RecId", invoice.TaxCompliance);
        }
    }
}
