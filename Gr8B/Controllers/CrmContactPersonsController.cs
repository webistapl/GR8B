using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;

namespace Gr8B.Controllers
{
    public class CrmContactPersonsController : Controller
    {
        private readonly AppDbContext _context;

        public CrmContactPersonsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: CrmContactPersons
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.CrmContactPeople.Include(c => c.CustAccountNavigation).Include(c => c.DepartmentNavigation).Include(c => c.PositionNavigation);
            return View(await appDbContext.ToListAsync());
        }

        // GET: CrmContactPersons/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var crmContactPerson = await _context.CrmContactPeople
                .Include(c => c.CustAccountNavigation)
                .Include(c => c.DepartmentNavigation)
                .Include(c => c.PositionNavigation)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (crmContactPerson == null)
            {
                return NotFound();
            }

            return View(crmContactPerson);
        }

        // GET: CrmContactPersons/Create
        public IActionResult Create()
        {
            ViewData["CustAccount"] = new SelectList(_context.CustTables, "RecId", "RecId");
            ViewData["Department"] = new SelectList(_context.CrmDepartmentTables, "RecId", "RecId");
            ViewData["Position"] = new SelectList(_context.CrmPositionTables, "RecId", "RecId");
            return View();
        }

        // POST: CrmContactPersons/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RecId,CustAccount,FirstName,LastName,FullName,Email,Phone,Position,Department,IsActive,IsMainContact,CreatedDateTime,CreatedBy,ModifiedDateTime,ModifiedBy")] CrmContactPerson crmContactPerson)
        {
            if (ModelState.IsValid)
            {
                _context.Add(crmContactPerson);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CustAccount"] = new SelectList(_context.CustTables, "RecId", "RecId", crmContactPerson.CustAccount);
            ViewData["Department"] = new SelectList(_context.CrmDepartmentTables, "RecId", "RecId", crmContactPerson.Department);
            ViewData["Position"] = new SelectList(_context.CrmPositionTables, "RecId", "RecId", crmContactPerson.Position);
            return View(crmContactPerson);
        }

        // GET: CrmContactPersons/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var crmContactPerson = await _context.CrmContactPeople.FindAsync(id);
            if (crmContactPerson == null)
            {
                return NotFound();
            }
            ViewData["CustAccount"] = new SelectList(_context.CustTables, "RecId", "RecId", crmContactPerson.CustAccount);
            ViewData["Department"] = new SelectList(_context.CrmDepartmentTables, "RecId", "RecId", crmContactPerson.Department);
            ViewData["Position"] = new SelectList(_context.CrmPositionTables, "RecId", "RecId", crmContactPerson.Position);
            return View(crmContactPerson);
        }

        // POST: CrmContactPersons/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,CustAccount,FirstName,LastName,FullName,Email,Phone,Position,Department,IsActive,IsMainContact,CreatedDateTime,CreatedBy,ModifiedDateTime,ModifiedBy")] CrmContactPerson crmContactPerson)
        {
            if (id != crmContactPerson.RecId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(crmContactPerson);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CrmContactPersonExists(crmContactPerson.RecId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CustAccount"] = new SelectList(_context.CustTables, "RecId", "RecId", crmContactPerson.CustAccount);
            ViewData["Department"] = new SelectList(_context.CrmDepartmentTables, "RecId", "RecId", crmContactPerson.Department);
            ViewData["Position"] = new SelectList(_context.CrmPositionTables, "RecId", "RecId", crmContactPerson.Position);
            return View(crmContactPerson);
        }

        // GET: CrmContactPersons/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var crmContactPerson = await _context.CrmContactPeople
                .Include(c => c.CustAccountNavigation)
                .Include(c => c.DepartmentNavigation)
                .Include(c => c.PositionNavigation)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (crmContactPerson == null)
            {
                return NotFound();
            }

            return View(crmContactPerson);
        }

        // POST: CrmContactPersons/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var crmContactPerson = await _context.CrmContactPeople.FindAsync(id);
            if (crmContactPerson != null)
            {
                _context.CrmContactPeople.Remove(crmContactPerson);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CrmContactPersonExists(long id)
        {
            return _context.CrmContactPeople.Any(e => e.RecId == id);
        }
    }
}
