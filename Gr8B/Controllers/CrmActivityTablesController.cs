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
    /// Aktywności CRM (TSK-018): powiązane z klientem, kontaktem tego klienta i opcjonalnie szansą tej samej spółki.
    /// Reguły i współbieżność są w <see cref="ICrmActivityService"/>; odczyty ograniczone do bieżącej spółki.
    /// </summary>
    [RequireCompany]
    public class CrmActivityTablesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ICompanyContext _company;
        private readonly IUserContextService _user;
        private readonly ICrmActivityService _service;

        public CrmActivityTablesController(AppDbContext context, ICompanyContext company, IUserContextService user, ICrmActivityService service)
        {
            _context = context;
            _company = company;
            _user = user;
            _service = service;
        }

        private async Task<IQueryable<CrmActivityTable>> OwnAsync() => _context.CrmActivityTables.InCompany(await _company.CodeAsync());

        /// <param name="view">open (domyślnie), mine (moje otwarte), overdue (zaległe), done, cancelled, all</param>
        public async Task<IActionResult> Index(string? view, long? activityTypeId, long? ownerId, long? custId)
        {
            view = view is "mine" or "overdue" or "done" or "cancelled" or "all" ? view : "open";
            var today = DateTime.UtcNow.Date;
            var query = (await OwnAsync()).AsNoTracking().Include(a => a.Cust).Include(a => a.ContactPersonRec)
                .Include(a => a.ActivityType).Include(a => a.Owner).Include(a => a.Opportunity).AsQueryable();
            switch (view)
            {
                case "open": query = query.Where(a => a.Status == ActivityStatus.Planned || a.Status == ActivityStatus.InProgress); break;
                case "mine":
                    var employee = await _user.GetEmployeeRecIdAsync();
                    query = query.Where(a => (a.Status == ActivityStatus.Planned || a.Status == ActivityStatus.InProgress) && employee != null && a.OwnerId == employee);
                    break;
                case "overdue": query = query.Where(a => (a.Status == ActivityStatus.Planned || a.Status == ActivityStatus.InProgress) && a.ActivityDate < today); break;
                case "done": query = query.Where(a => a.Status == ActivityStatus.Done); break;
                case "cancelled": query = query.Where(a => a.Status == ActivityStatus.Cancelled); break;
            }
            if (activityTypeId.HasValue) query = query.Where(a => a.ActivityTypeId == activityTypeId);
            if (ownerId.HasValue) query = query.Where(a => a.OwnerId == ownerId);
            if (custId.HasValue) query = query.Where(a => a.CustId == custId);

            var company = await _company.CodeAsync();
            ViewBag.View = view;
            ViewBag.Today = today;
            ViewBag.ActivityTypeList = new SelectList(await _context.CrmActivityTypeTables.AsNoTracking().OrderBy(t => t.Name).ToListAsync(), "RecId", "Name", activityTypeId);
            ViewBag.OwnerList = new SelectList(await _context.Employees.AsNoTracking().OrderBy(e => e.LastName).Select(e => new { e.RecId, Text = e.LastName + " " + e.FirstName }).ToListAsync(), "RecId", "Text", ownerId);
            ViewBag.CustomerList = new SelectList(await _context.CustTables.AsNoTracking().InCompany(company).OrderBy(c => c.CustAlias).Select(c => new { c.RecId, Text = c.CustAlias + " - " + c.CustName }).ToListAsync(), "RecId", "Text", custId);
            return View(await query.OrderBy(a => a.ActivityDate).ThenBy(a => a.RecId).ToListAsync());
        }

        public async Task<IActionResult> Details(long? id)
        {
            if (id == null) return NotFound();
            var activity = await (await OwnAsync()).AsNoTracking().Include(a => a.Cust).Include(a => a.ContactPersonRec)
                .Include(a => a.ActivityType).Include(a => a.Owner).Include(a => a.Opportunity)
                .FirstOrDefaultAsync(a => a.RecId == id);
            return activity == null ? NotFound() : View(activity);
        }

        public async Task<IActionResult> Create(long? custId, long? opportunityId)
        {
            var model = new ActivityFormVM { OwnerId = await _user.GetEmployeeRecIdAsync() ?? 0, ActivityDate = DateTime.UtcNow.Date, CustId = custId ?? 0, OpportunityId = opportunityId };
            if (opportunityId != null)
            {
                // Aktywność z karty szansy dziedziczy klienta szansy.
                var opportunity = await _context.CrmOpportunityTables.AsNoTracking().InCompany(await _company.CodeAsync()).FirstOrDefaultAsync(o => o.RecId == opportunityId);
                if (opportunity == null) return NotFound();
                model.CustId = opportunity.CustId;
            }
            await FillListsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CustId,OpportunityId,ContactPersonRecId,ActivityTypeId,Subject,Description,ActivityDate,OwnerId")] ActivityFormVM model)
        {
            if (!ModelState.IsValid)
            {
                await FillListsAsync(model);
                return View(model);
            }
            var result = await _service.CreateAsync(ToInput(model));
            if (result.Succeeded) return RedirectToAction(nameof(Details), new { id = result.RecId, company = await _company.CodeAsync() });
            AddErrors(result);
            await FillListsAsync(model);
            return View(model);
        }

        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null) return NotFound();
            var activity = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(a => a.RecId == id);
            if (activity == null) return NotFound();
            if (!ActivityStatus.IsOpen(activity.Status)) return RedirectToAction(nameof(Details), new { id, company = await _company.CodeAsync() });
            var model = ToForm(activity);
            await FillListsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,Version,CustId,OpportunityId,ContactPersonRecId,ActivityTypeId,Subject,Description,ActivityDate,OwnerId")] ActivityFormVM model)
        {
            if (id != model.RecId) return NotFound();
            if (!ModelState.IsValid)
            {
                await FillListsAsync(model);
                return View(model);
            }
            var result = await _service.UpdateAsync(id, model.Version, ToInput(model));
            if (result.Succeeded) return RedirectToAction(nameof(Details), new { id, company = await _company.CodeAsync() });
            if (result.Failure == ActivityFailure.NotFound) return NotFound();
            AddErrors(result);
            if (result.Failure == ActivityFailure.Conflict)
            {
                var current = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(a => a.RecId == id);
                if (current == null) return NotFound();
                model = ToForm(current);
            }
            await FillListsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(long id, uint version)
        {
            var result = await _service.StartAsync(id, version);
            if (result.Failure == ActivityFailure.NotFound) return NotFound();
            if (!result.Succeeded) TempData["ActivityError"] = string.Join(" ", result.Errors.Values);
            return RedirectToAction(nameof(Details), new { id, company = await _company.CodeAsync() });
        }

        public async Task<IActionResult> Close(long? id, bool cancel)
        {
            if (id == null) return NotFound();
            var activity = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(a => a.RecId == id);
            if (activity == null) return NotFound();
            if (!ActivityStatus.IsOpen(activity.Status)) return RedirectToAction(nameof(Details), new { id, company = await _company.CodeAsync() });
            return View(new ActivityCloseVM { RecId = activity.RecId, Version = activity.Version, Cancel = cancel, Subject = activity.Subject, ClosedDate = DateOnly.FromDateTime(DateTime.UtcNow) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(long id, [Bind("RecId,Version,Cancel,Reason,ClosedDate")] ActivityCloseVM model)
        {
            if (id != model.RecId) return NotFound();
            var result = model.Cancel
                ? await _service.CancelAsync(id, model.Version, model.Reason, model.ClosedDate)
                : await _service.CompleteAsync(id, model.Version, model.Reason, model.ClosedDate);
            if (result.Succeeded) return RedirectToAction(nameof(Details), new { id, company = await _company.CodeAsync() });
            if (result.Failure == ActivityFailure.NotFound) return NotFound();
            foreach (var (field, message) in result.Errors)
                ModelState.AddModelError(field is "reason" ? nameof(ActivityCloseVM.Reason) : field is "closedDate" ? nameof(ActivityCloseVM.ClosedDate) : string.Empty, message);
            var current = await (await OwnAsync()).AsNoTracking().FirstOrDefaultAsync(a => a.RecId == id);
            model.Subject = current?.Subject;
            if (result.Failure == ActivityFailure.Conflict && current != null) model.Version = current.Version;
            return View(model);
        }

        private static ActivityInput ToInput(ActivityFormVM m) => new()
        {
            CustId = m.CustId, OpportunityId = m.OpportunityId, ContactPersonRecId = m.ContactPersonRecId, ActivityTypeId = m.ActivityTypeId,
            Subject = m.Subject, Description = m.Description, ActivityDate = m.ActivityDate, OwnerId = m.OwnerId
        };

        private static ActivityFormVM ToForm(CrmActivityTable a) => new()
        {
            RecId = a.RecId, Version = a.Version, CustId = a.CustId, OpportunityId = a.OpportunityId, ContactPersonRecId = a.ContactPersonRecId,
            ActivityTypeId = a.ActivityTypeId, Subject = a.Subject, Description = a.Description, ActivityDate = a.ActivityDate, OwnerId = a.OwnerId ?? 0
        };

        private void AddErrors(ActivityResult result)
        {
            foreach (var (field, message) in result.Errors)
                ModelState.AddModelError(field, message);
        }

        private async Task FillListsAsync(ActivityFormVM model)
        {
            var company = await _company.CodeAsync();
            var customers = await _context.CustTables.AsNoTracking().InCompany(company).Where(c => c.IsActive || c.RecId == model.CustId)
                .OrderBy(c => c.CustAlias).Select(c => new { c.RecId, Text = c.CustAlias + " - " + c.CustName }).ToListAsync();
            ViewBag.Customers = new SelectList(customers, "RecId", "Text", model.CustId);
            var contacts = await _context.CrmContactPeople.AsNoTracking().InCompany(company).Where(c => c.IsActive || c.RecId == model.ContactPersonRecId)
                .OrderBy(c => c.LastName).ThenBy(c => c.FirstName).Select(c => new { c.RecId, c.CustAccount, Text = c.LastName + " " + c.FirstName }).ToListAsync();
            ViewBag.Contacts = contacts.Select(c => (c.RecId, c.CustAccount, c.Text)).ToList();
            var opportunities = await _context.CrmOpportunityTables.AsNoTracking().InCompany(company)
                .Where(o => o.Outcome == OpportunityOutcome.Open || o.RecId == model.OpportunityId)
                .OrderBy(o => o.Title).Select(o => new { o.RecId, o.CustId, o.Title }).ToListAsync();
            ViewBag.Opportunities = opportunities.Select(o => (o.RecId, o.CustId, o.Title)).ToList();
            var types = await _context.CrmActivityTypeTables.AsNoTracking().Where(t => t.IsActive || t.RecId == model.ActivityTypeId).OrderBy(t => t.Name).ToListAsync();
            ViewBag.ActivityTypes = new SelectList(types, "RecId", "Name", model.ActivityTypeId);
            var employees = await _context.Employees.AsNoTracking().OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
                .Select(e => new { e.RecId, Text = e.LastName + " " + e.FirstName }).ToListAsync();
            ViewBag.Employees = new SelectList(employees, "RecId", "Text", model.OwnerId);
            ViewBag.MissingTypes = types.Count == 0;
        }
    }
}
