using Gr8B.Companies;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers
{
    /// <summary>
    /// Szanse sprzedaży (TSK-017): jedna kanoniczna szansa z etapem oddzielonym od wyniku, bez obowiązku projektu.
    /// Kontroler obsługuje HTTP i widoki; reguły, współbieżność i historia są w <see cref="ICrmOpportunityService"/>.
    /// Wszystkie odczyty są ograniczone do bieżącej spółki; listy wyboru pokazują nazwy, nie RecId.
    /// </summary>
    [RequireCompany]
    public class CrmOpportunityTablesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ICompanyContext _company;
        private readonly IUserContextService _user;
        private readonly ICrmOpportunityService _service;

        public CrmOpportunityTablesController(AppDbContext context, ICompanyContext company, IUserContextService user, ICrmOpportunityService service)
        {
            _context = context;
            _company = company;
            _user = user;
            _service = service;
        }

        private async Task<IQueryable<CrmOpportunityTable>> OwnAsync() => _context.CrmOpportunityTables.InCompany(await _company.CodeAsync());

        /// <param name="view">open (domyślnie), mine (moje otwarte), closed, all</param>
        public async Task<IActionResult> Index(string? view)
        {
            view = view is "mine" or "closed" or "all" ? view : "open";
            var query = (await OwnAsync()).AsNoTracking().Include(o => o.Cust).Include(o => o.Responsible).Include(o => o.Stage).Include(o => o.Currency).AsQueryable();
            switch (view)
            {
                case "open": query = query.Where(o => o.Outcome == OpportunityOutcome.Open); break;
                case "mine":
                    var employee = await _user.GetEmployeeRecIdAsync();
                    query = query.Where(o => o.Outcome == OpportunityOutcome.Open && employee != null && o.ResponsibleId == employee);
                    break;
                case "closed": query = query.Where(o => o.Outcome != OpportunityOutcome.Open); break;
            }
            ViewBag.View = view;
            return View(await query.OrderBy(o => o.ExpectedCloseDate == null).ThenBy(o => o.ExpectedCloseDate).ThenByDescending(o => o.RecId).ToListAsync());
        }

        public async Task<IActionResult> Details(long? id)
        {
            if (id == null) return NotFound();
            var opportunity = await LoadDetailsAsync(id.Value);
            if (opportunity == null) return NotFound();
            await FillStagesAsync(opportunity.StageId);
            // TSK-017: oferty szansy (także alternatywne) i zamówienie, które przyniosło wygraną.
            ViewBag.Quotations = await _context.SalesQuotationTables.AsNoTracking().InCompany(opportunity.DataAreaId)
                .Where(q => q.OpportunityId == opportunity.RecId).OrderBy(q => q.QuotationId)
                .Select(q => new OpportunityQuotationRow(q.RecId, q.QuotationId, q.QuotationDate, q.SalesQuotationStatusNavigation!.StatusName,
                    q.SalesOrderId, q.SalesOrder!.SalesOrderId)).ToListAsync();
            ViewBag.WonOrderNumber = opportunity.WonSalesOrderRecId == null ? null : await _context.SalesOrders.AsNoTracking()
                .InCompany(opportunity.DataAreaId).Where(o => o.RecId == opportunity.WonSalesOrderRecId).Select(o => o.SalesOrderId).FirstOrDefaultAsync();
            return View(opportunity);
        }

        public async Task<IActionResult> Create()
        {
            var model = new OpportunityFormVM { ResponsibleId = await _user.GetEmployeeRecIdAsync() ?? 0 };
            var stage = await _context.CrmOpportunityStageTables.AsNoTracking().InCompany(await _company.CodeAsync()).Where(s => s.IsActive)
                .OrderByDescending(s => s.IsDefault).ThenBy(s => s.Sequence).FirstOrDefaultAsync();
            model.StageId = stage?.RecId ?? 0;
            await FillListsAsync(model, creating: true);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,CustId,ContactPersonRecId,ResponsibleId,Source,ExpectedCloseDate,EstRevenue,CurrencyId,Probability,StageId")] OpportunityFormVM model)
        {
            // Błąd wiązania (np. nieparsowalna kwota) nie może zostać po cichu zamieniony na brak wartości.
            if (!ModelState.IsValid)
            {
                await FillListsAsync(model, creating: true);
                return View(model);
            }
            var result = await _service.CreateAsync(ToInput(model));
            if (result.Succeeded) return RedirectToAction(nameof(Details), new { id = result.RecId });
            AddErrors(result);
            await FillListsAsync(model, creating: true);
            return View(model);
        }

        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null) return NotFound();
            var opportunity = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(o => o.RecId == id);
            if (opportunity == null) return NotFound();
            if (!opportunity.IsOpen) return RedirectToAction(nameof(Details), new { id });
            var model = ToForm(opportunity);
            await FillListsAsync(model, creating: false);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,Title,CustId,ContactPersonRecId,ResponsibleId,Source,ExpectedCloseDate,EstRevenue,CurrencyId,Probability,Version")] OpportunityFormVM model)
        {
            if (id != model.RecId) return NotFound();
            if (!ModelState.IsValid)
            {
                await FillListsAsync(model, creating: false);
                return View(model);
            }
            var result = await _service.UpdateAsync(id, model.Version, ToInput(model));
            if (result.Succeeded) return RedirectToAction(nameof(Details), new { id });
            if (result.Failure == OpportunityFailure.NotFound) return NotFound();
            AddErrors(result);
            if (result.Failure == OpportunityFailure.Conflict)
            {
                // Pokaż aktualny stan z bazy, zamiast cichego nadpisania cudzej zmiany.
                var current = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(o => o.RecId == id);
                if (current == null) return NotFound();
                model = ToForm(current);
            }
            await FillListsAsync(model, creating: false);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStage(long id, uint version, long stageId)
        {
            var result = await _service.ChangeStageAsync(id, version, stageId);
            if (result.Failure == OpportunityFailure.NotFound) return NotFound();
            if (!result.Succeeded) TempData["OpportunityError"] = string.Join(" ", result.Errors.Values);
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Close(long? id)
        {
            if (id == null) return NotFound();
            var opportunity = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(o => o.RecId == id);
            if (opportunity == null) return NotFound();
            if (!opportunity.IsOpen) return RedirectToAction(nameof(Details), new { id });
            return View(new OpportunityCloseVM
            {
                RecId = opportunity.RecId, Version = opportunity.Version, Title = opportunity.Title,
                ClosedDate = DateOnly.FromDateTime(DateTime.UtcNow)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(long id, [Bind("RecId,Version,Outcome,Reason,ClosedDate")] OpportunityCloseVM model)
        {
            if (id != model.RecId) return NotFound();
            if (!ModelState.IsValid)
            {
                var existing = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(o => o.RecId == id);
                if (existing == null) return NotFound();
                model.Title = existing.Title;
                return View(model);
            }
            var result = await _service.CloseAsync(id, model.Version, model.Outcome, model.Reason, model.ClosedDate);
            if (result.Succeeded) return RedirectToAction(nameof(Details), new { id });
            if (result.Failure == OpportunityFailure.NotFound) return NotFound();
            foreach (var (field, message) in result.Errors)
                ModelState.AddModelError(field is "reason" ? nameof(OpportunityCloseVM.Reason) : field is "closedDate" ? nameof(OpportunityCloseVM.ClosedDate) : string.Empty, message);
            var current = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(o => o.RecId == id);
            model.Title = current?.Title;
            if (result.Failure == OpportunityFailure.Conflict && current != null) model.Version = current.Version;
            return View(model);
        }

        private async Task<CrmOpportunityTable?> LoadDetailsAsync(long id)
            => await (await OwnAsync()).AsNoTracking().AsSplitQuery()
                .Include(o => o.Cust).Include(o => o.ContactPersonRec).Include(o => o.Responsible).Include(o => o.Stage).Include(o => o.Currency)
                .Include(o => o.StageHistory).ThenInclude(h => h.FromStage).Include(o => o.StageHistory).ThenInclude(h => h.ToStage)
                .FirstOrDefaultAsync(o => o.RecId == id);

        private static OpportunityInput ToInput(OpportunityFormVM m) => new()
        {
            Title = m.Title, CustId = m.CustId, ContactPersonRecId = m.ContactPersonRecId, ResponsibleId = m.ResponsibleId,
            Source = m.Source, ExpectedCloseDate = m.ExpectedCloseDate, EstRevenue = m.EstRevenue, CurrencyId = m.CurrencyId,
            Probability = m.Probability, StageId = m.StageId
        };

        private static OpportunityFormVM ToForm(CrmOpportunityTable o) => new()
        {
            RecId = o.RecId, Title = o.Title, CustId = o.CustId, ContactPersonRecId = o.ContactPersonRecId, ResponsibleId = o.ResponsibleId,
            Source = o.Source, ExpectedCloseDate = o.ExpectedCloseDate, EstRevenue = o.EstRevenue, CurrencyId = o.CurrencyId,
            Probability = o.Probability, StageId = o.StageId, Version = o.Version
        };

        private void AddErrors(OpportunityResult result)
        {
            foreach (var (field, message) in result.Errors)
                ModelState.AddModelError(field, message);
        }

        private async Task FillStagesAsync(long currentStageId)
        {
            var stages = await _context.CrmOpportunityStageTables.AsNoTracking().InCompany(await _company.CodeAsync())
                .Where(s => s.IsActive && s.RecId != currentStageId)
                .OrderBy(s => s.Sequence).ToListAsync();
            ViewBag.Stages = new SelectList(stages, nameof(CrmOpportunityStageTable.RecId), nameof(CrmOpportunityStageTable.Name));
        }

        private async Task FillListsAsync(OpportunityFormVM model, bool creating)
        {
            var company = await _company.CodeAsync();
            var customers = await _context.CustTables.AsNoTracking().InCompany(company).Where(c => c.IsActive || c.RecId == model.CustId)
                .OrderBy(c => c.CustAlias).Select(c => new { c.RecId, Text = c.CustAlias + " - " + c.CustName }).ToListAsync();
            ViewBag.Customers = new SelectList(customers, "RecId", "Text", model.CustId);
            var contacts = await _context.CrmContactPeople.AsNoTracking().InCompany(company).Where(c => c.IsActive || c.RecId == model.ContactPersonRecId)
                .OrderBy(c => c.LastName).ThenBy(c => c.FirstName).Select(c => new { c.RecId, c.CustAccount, Text = c.LastName + " " + c.FirstName }).ToListAsync();
            ViewBag.Contacts = contacts.Select(c => (c.RecId, c.CustAccount, c.Text)).ToList();
            var employees = await _context.Employees.AsNoTracking().OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
                .Select(e => new { e.RecId, Text = e.LastName + " " + e.FirstName }).ToListAsync();
            ViewBag.Employees = new SelectList(employees, "RecId", "Text", model.ResponsibleId);
            var currencies = await _context.CurrencyTables.AsNoTracking().Where(c => c.IsActive || c.RecId == model.CurrencyId)
                .OrderBy(c => c.CurrencyCode).Select(c => new { c.RecId, Text = c.CurrencyCode }).ToListAsync();
            ViewBag.Currencies = new SelectList(currencies, "RecId", "Text", model.CurrencyId);
            var stages = await _context.CrmOpportunityStageTables.AsNoTracking().InCompany(company).Where(s => s.IsActive).OrderBy(s => s.Sequence).ToListAsync();
            ViewBag.StageList = new SelectList(stages, nameof(CrmOpportunityStageTable.RecId), nameof(CrmOpportunityStageTable.Name), model.StageId);
            ViewBag.Creating = creating;
            var warnings = new List<string>();
            if (customers.Count == 0) warnings.Add("Brak klientów w tej spółce. Najpierw dodaj klienta.");
            if (stages.Count == 0) warnings.Add("Brak aktywnych etapów szans. Uzupełnij słownik etapów przed dodaniem szansy.");
            if (employees.Count == 0) warnings.Add("Brak pracowników. Dodaj pracownika, który może być odpowiedzialny za szansę.");
            ViewBag.Warnings = warnings;
        }
    }
}
