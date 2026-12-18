using Gr8B.Companies;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Controllers
{
    /// <summary>
    /// Kontakty klientów (TSK-015). Kontakt należy do spółki i do klienta tej samej spółki (złożony FK w bazie);
    /// listy wyboru pokazują nazwy, nie RecId; formularz przyjmuje tylko pola edytowalne, a wycofanie kontaktu to
    /// dezaktywacja (historia zostaje, brak usunięcia).
    /// </summary>
    [RequireCompany]
    public class CrmContactPersonsController : Controller
    {
        private const string ConflictMessage = "Kontakt został zmieniony przez inną osobę. Odśwież stronę i ponów zmianę.";

        private readonly AppDbContext _context;
        private readonly ICompanyContext _company;
        private readonly IUserContextService _user;

        public CrmContactPersonsController(AppDbContext context, ICompanyContext company, IUserContextService user)
        {
            _context = context;
            _company = company;
            _user = user;
        }

        private async Task<IQueryable<CrmContactPerson>> OwnAsync() => _context.CrmContactPeople.InCompany(await _company.CodeAsync());

        private async Task<IQueryable<CrmContactPerson>> OwnWithNamesAsync() => (await OwnAsync())
            .Include(c => c.CustAccountNavigation).Include(c => c.DepartmentNavigation).Include(c => c.PositionNavigation);

        public async Task<IActionResult> Index()
            => View(await (await OwnWithNamesAsync()).OrderBy(c => c.LastName).ThenBy(c => c.FirstName).ToListAsync());

        public async Task<IActionResult> Details(long? id)
        {
            if (id == null) return NotFound();
            var contact = await (await OwnWithNamesAsync()).FirstOrDefaultAsync(m => m.RecId == id);
            return contact == null ? NotFound() : View(contact);
        }

        public async Task<IActionResult> Create()
        {
            var contact = new CrmContactPerson { IsActive = true };
            await FillListsAsync(contact);
            return View(contact);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CustAccount,FirstName,LastName,Email,Phone,Position,Department,IsMainContact")] CrmContactPerson input)
        {
            await ValidateReferencesAsync(input);
            if (!ModelState.IsValid)
            {
                await FillListsAsync(input);
                return View(input);
            }

            var employee = await _user.RequireEmployeeRecIdAsync();
            var contact = new CrmContactPerson
            {
                DataAreaId = await _company.CodeAsync(),
                CustAccount = input.CustAccount, FirstName = input.FirstName.Trim(), LastName = input.LastName.Trim(),
                Email = input.Email, Phone = input.Phone, Position = input.Position, Department = input.Department,
                IsMainContact = input.IsMainContact, IsActive = true,
                CreatedDateTime = DateTime.UtcNow, CreatedBy = employee
            };
            _context.CrmContactPeople.Add(contact);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null) return NotFound();
            var contact = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);
            if (contact == null) return NotFound();
            await FillListsAsync(contact);
            return View(contact);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,CustAccount,FirstName,LastName,Email,Phone,Position,Department,IsActive,IsMainContact,Version")] CrmContactPerson input)
        {
            if (id != input.RecId) return NotFound();
            var contact = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);
            if (contact == null) return NotFound();

            await ValidateReferencesAsync(input, contact.CustAccount);
            if (!ModelState.IsValid)
            {
                await FillListsAsync(input);
                return View(input);
            }

            var employee = await _user.RequireEmployeeRecIdAsync();
            // Token ze strony jest wartością oryginalną: zmiana w międzyczasie kończy się konfliktem, nie cichym nadpisaniem.
            _context.Entry(contact).Property(c => c.Version).OriginalValue = input.Version;
            contact.CustAccount = input.CustAccount; contact.FirstName = input.FirstName.Trim(); contact.LastName = input.LastName.Trim();
            contact.Email = input.Email; contact.Phone = input.Phone; contact.Position = input.Position; contact.Department = input.Department;
            contact.IsActive = input.IsActive; contact.IsMainContact = input.IsMainContact;
            contact.ModifiedDateTime = DateTime.UtcNow; contact.ModifiedBy = employee;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                var current = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);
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
            var contact = await (await OwnWithNamesAsync()).FirstOrDefaultAsync(m => m.RecId == id);
            return contact == null ? NotFound() : View(contact);
        }

        /// <summary>Wycofanie kontaktu: dezaktywacja z zachowaniem historii (aktywności, szans), nigdy usunięcie wiersza.</summary>
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id, uint version)
        {
            var contact = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);
            if (contact == null) return NotFound();
            if (contact.Version != version) return Conflict(ConflictMessage);
            var employee = await _user.RequireEmployeeRecIdAsync();
            _context.Entry(contact).Property(c => c.Version).OriginalValue = version;
            contact.IsActive = false;
            contact.IsMainContact = false;
            contact.ModifiedDateTime = DateTime.UtcNow;
            contact.ModifiedBy = employee;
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

        /// <summary>Klient musi istnieć w bieżącej spółce, a stanowisko i dział w słownikach (bez ukrytego RecId).</summary>
        private async Task ValidateReferencesAsync(CrmContactPerson input, long? unchangedCustId = null)
        {
            ModelState.Remove(nameof(CrmContactPerson.DataAreaId));
            ModelState.Remove(nameof(CrmContactPerson.FullName));
            ModelState.Remove(nameof(CrmContactPerson.CustAccountNavigation)); // niezwiązane nawigacje nie są wejściem formularza
            var customerError = input.CustAccount <= 0 ? MasterDataReferences.CustomerMissing
                : await MasterDataReferences.CustomerErrorAsync(_context, await _company.CodeAsync(), input.CustAccount, unchangedCustId);
            if (customerError != null)
                ModelState.AddModelError(nameof(CrmContactPerson.CustAccount), customerError);
            if (input.Position != null && !await _context.CrmPositionTables.AnyAsync(p => p.RecId == input.Position))
                ModelState.AddModelError(nameof(CrmContactPerson.Position), "Wybrane stanowisko nie istnieje.");
            if (input.Department != null && !await _context.CrmDepartmentTables.AnyAsync(d => d.RecId == input.Department))
                ModelState.AddModelError(nameof(CrmContactPerson.Department), "Wybrany dział nie istnieje.");
        }

        private async Task FillListsAsync(CrmContactPerson contact)
        {
            var company = await _company.CodeAsync();
            var customers = await _context.CustTables.AsNoTracking().InCompany(company).Where(c => c.IsActive || c.RecId == contact.CustAccount)
                .OrderBy(c => c.CustAlias).Select(c => new { c.RecId, Text = c.CustAlias + " - " + c.CustName }).ToListAsync();
            ViewBag.CustAccount = new SelectList(customers, "RecId", "Text", contact.CustAccount);
            ViewBag.Position = new SelectList(await _context.CrmPositionTables.AsNoTracking().OrderBy(p => p.PositionName).ToListAsync(), "RecId", "PositionName", contact.Position);
            ViewBag.Department = new SelectList(await _context.CrmDepartmentTables.AsNoTracking().OrderBy(d => d.DepartmentName).ToListAsync(), "RecId", "DepartmentName", contact.Department);
            ViewBag.MissingCustomers = customers.Count == 0;
        }
    }
}