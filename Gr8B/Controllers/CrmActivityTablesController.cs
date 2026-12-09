using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using AutoMapper;
using Gr8B.Engine;
using Gr8B.Middleware;
using Gr8B.Extensions;
using X.PagedList.Extensions;
using Gr8B.ViewModels;
using System.Diagnostics;


namespace Gr8B.Controllers
{
    public class CrmActivityTablesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;
        private readonly ISalesInvoiceService _salesInvoiceService;
        private readonly ILogger<SalesOrdersController> _logger;

        public CrmActivityTablesController(
            AppDbContext context,
            IMapper mapper,
            ISalesInvoiceService salesInvoiceService,
            ILogger<SalesOrdersController> logger)
        {
            _context = context;
            _mapper = mapper;
            _salesInvoiceService = salesInvoiceService;
            _logger = logger;
        }

        // GET: CrmActivityTables
        public ActionResult Index(string sortOrder, int? page, long? activityTypeId, long? salesRepId, long? custId)
        {
            ViewBag.ActivityTypeList = new SelectList(_context.CrmActivityTypeTables, "RecId", "TypeName");
            ViewBag.SalesRepList = new SelectList(_context.Employees, "RecId", "FullName");
            ViewBag.CustomerList = new SelectList(_context.CustTables, "RecId", "CustName");

            ViewBag.CurrentSort = sortOrder;
            ViewBag.SubjectSortParm = string.IsNullOrEmpty(sortOrder) ? "subject_desc" : "";
            ViewBag.DateSortParm = sortOrder == "Date" ? "date_desc" : "Date";

            var list = _context.CrmActivityTables
                .Include("Cust")
                .Include("ContactPersonRec")
                .Include("ActivityType")
                //.Include("Owner")
                ;

            if (activityTypeId.HasValue)
                list = list.Where(a => a.ActivityTypeId == activityTypeId);

            if (salesRepId.HasValue)
                list = list.Where(a => a.OwnerId == salesRepId);

            if (custId.HasValue)
                list = list.Where(a => a.CustId == custId);

            switch (sortOrder)
            {
                case "subject_desc":
                    list = list.OrderByDescending(s => s.Subject);
                    break;
                case "Date":
                    list = list.OrderBy(s => s.ActivityDate);
                    break;
                case "date_desc":
                    list = list.OrderByDescending(s => s.ActivityDate);
                    break;
                default:
                    list = list.OrderBy(s => s.Subject);
                    break;
            }

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            return Request.IsAjaxRequest()
                ? (ActionResult)PartialView("_CrmActivityTable", list.ToPagedList(pageNumber, pageSize))
                : View(list.ToPagedList(pageNumber, pageSize));
        }


        // GET: CrmActivityTables/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var crmActivityTable = await _context.CrmActivityTables
                .Include(c => c.ActivityType)
                .Include(c => c.ContactPersonRec)
                .Include(c => c.Cust)
                .Include(c => c.OwnerId)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (crmActivityTable == null)
            {
                return NotFound();
            }

            return View(crmActivityTable);
        }

        // GET: CrmActivityTables/Create
        public IActionResult Create()
        {
            ViewData["ActivityTypeId"] = new SelectList(_context.CrmActivityTypeTables, "RecId", "Name");
            ViewData["ContactPersonRecId"] = new SelectList(_context.CrmContactPeople, "RecId", "FullName");
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "CustAlias");
            ViewData["OwnerId"] = new SelectList(_context.Employees, "RecId", "FullName");

            return View();
        }

        // POST: CrmActivityTables/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CrmActivityTable crmActivityTable)
        {
            ModelState.Remove("Cust");
            ModelState.Remove("ActivityType");
            ModelState.Remove("Owner");

            if (ModelState.IsValid)
            {
                _context.Add(crmActivityTable);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            ViewData["ActivityTypeId"] = new SelectList(_context.CrmActivityTypeTables, "RecId", "Name");
            ViewData["ContactPersonRecId"] = new SelectList(_context.CrmContactPeople, "RecId", "FullName");
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "CustAlias");
            ViewData["OwnerId"] = new SelectList(_context.Employees, "RecId", "FullName");

            return View(crmActivityTable);
        }

        // GET: CrmActivityTables/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var crmActivityTable = await _context.CrmActivityTables.FindAsync(id);
            if (crmActivityTable == null)
            {
                return NotFound();
            }
            ViewData["ActivityTypeId"] = new SelectList(_context.CrmActivityTypeTables, "RecId", "RecId", crmActivityTable.ActivityTypeId);
            ViewData["ContactPersonRecId"] = new SelectList(_context.CrmContactPeople, "RecId", "RecId", crmActivityTable.ContactPersonRecId);
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "RecId", crmActivityTable.CustId);
            return View(crmActivityTable);
        }

        // POST: CrmActivityTables/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,CustId,ActivityTypeId,Subject,Description,ActivityDate,OwnerId,CreatedDateTime,CreatedBy,ModifiedDateTime,ModifiedBy,ContactPersonRecId")] CrmActivityTable crmActivityTable)
        {
            if (id != crmActivityTable.RecId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(crmActivityTable);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CrmActivityTableExists(crmActivityTable.RecId))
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
            ViewData["ActivityTypeId"] = new SelectList(_context.CrmActivityTypeTables, "RecId", "RecId", crmActivityTable.ActivityTypeId);
            ViewData["ContactPersonRecId"] = new SelectList(_context.CrmContactPeople, "RecId", "RecId", crmActivityTable.ContactPersonRecId);
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "RecId", crmActivityTable.CustId);
            return View(crmActivityTable);
        }

        // GET: CrmActivityTables/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var crmActivityTable = await _context.CrmActivityTables
                .Include(c => c.ActivityType)
                .Include(c => c.ContactPersonRec)
                .Include(c => c.Cust)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (crmActivityTable == null)
            {
                return NotFound();
            }

            return View(crmActivityTable);
        }

        // POST: CrmActivityTables/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var crmActivityTable = await _context.CrmActivityTables.FindAsync(id);
            if (crmActivityTable != null)
            {
                _context.CrmActivityTables.Remove(crmActivityTable);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CrmActivityTableExists(long id)
        {
            return _context.CrmActivityTables.Any(e => e.RecId == id);
        }
    }
}
