using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using AutoMapper;
using Gr8B.Engine;
using Microsoft.AspNetCore.Authorization;

namespace Gr8B.Controllers
{
    public class SalesInvoiceTablesController : Controller
    {
        private readonly AppDbContext _context;

        private readonly IMapper _mapper;
        private readonly ISalesInvoiceService _salesInvoiceService;
        private readonly ILogger<SalesInvoiceTablesController> _logger;

        
        public SalesInvoiceTablesController(AppDbContext context, IMapper mapper, ILogger<SalesInvoiceTablesController> logger)
        {
            _context = context;
            _mapper = mapper;
            _logger = logger;
        }

        // GET: SalesInvoiceTables
        public async Task<IActionResult> Index(string search)
        {
            var query = _context.SalesInvoiceTables
                .Include(s => s.Cust)
                .Include(s => s.InvoiceStatusNavigation)
                .Include(s => s.InvoiceTypeNavigation)
                .Include(s => s.PaymentStatusNavigation)
                .Include(s => s.Project)
                .Include(s => s.SalesOrder)
                .Include(s => s.TaxComplianceNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => c.Cust.CustName.Contains(search));
            }

            var list = await query.ToListAsync();
            return View(list);
        }

        // GET: SalesInvoiceTables/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salesInvoiceTable = await _context.SalesInvoiceTables
                .Include(s => s.Cust)
                .Include(s => s.InvoiceStatusNavigation)
                .Include(s => s.InvoiceTypeNavigation)
                .Include(s => s.PaymentStatusNavigation)
                .Include(s => s.Project)
                .Include(s => s.SalesOrder)
                .Include(s => s.TaxComplianceNavigation)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (salesInvoiceTable == null)
            {
                return NotFound();
            }

            return View(salesInvoiceTable);
        }

        // GET: SalesInvoiceTables/Create
        public IActionResult Create()
        {
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "RecId");
            ViewData["InvoiceStatus"] = new SelectList(_context.InvoiceStatuses, "RecId", "RecId");
            ViewData["InvoiceType"] = new SelectList(_context.InvoiceTypes, "RecId", "RecId");
            ViewData["PaymentStatus"] = new SelectList(_context.PaymentStatuses, "RecId", "RecId");
            ViewData["ProjectId"] = new SelectList(_context.ProjTables, "RecId", "RecId");
            ViewData["SalesOrderId"] = new SelectList(_context.SalesOrders, "RecId", "RecId");
            ViewData["TaxCompliance"] = new SelectList(_context.TaxCompliances, "RecId", "RecId");
            return View();
        }

        // POST: SalesInvoiceTables/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RecId,InvoiceId,InvoiceType,InvoiceDate,DueDate,PostingDate,DocumentDate,CurrencyCode,ExchangeRate,SalesOrderId,SalesQuotationId,SalesAgreementId,DeliveryNoteId,CustId,ShipToId,ContactPersonId,NetAmount,TaxAmount,GrossAmount,PaidAmount,OutstandingAmount,DiscountTotal,InvoiceStatus,PaymentStatus,ApprovalStatus,IsPosted,IsExported,ProjectId,CostCenterId,IsElectronic,EinvoiceGuid,FiscalizationId,TaxCompliance,CreatedBy,CreatedDateTime,ModifiedBy,ModifiedDateTime,PostedBy,PostedDateTime,Notes,InternalComments,AttachmentsCount")] SalesInvoiceTable salesInvoiceTable)
        {
            if (ModelState.IsValid)
            {
                _context.Add(salesInvoiceTable);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "RecId", salesInvoiceTable.CustId);
            ViewData["InvoiceStatus"] = new SelectList(_context.InvoiceStatuses, "RecId", "RecId", salesInvoiceTable.InvoiceStatus);
            ViewData["InvoiceType"] = new SelectList(_context.InvoiceTypes, "RecId", "RecId", salesInvoiceTable.InvoiceType);
            ViewData["PaymentStatus"] = new SelectList(_context.PaymentStatuses, "RecId", "RecId", salesInvoiceTable.PaymentStatus);
            ViewData["ProjectId"] = new SelectList(_context.ProjTables, "RecId", "RecId", salesInvoiceTable.ProjectId);
            ViewData["SalesOrderId"] = new SelectList(_context.SalesOrders, "RecId", "RecId", salesInvoiceTable.SalesOrderId);
            ViewData["TaxCompliance"] = new SelectList(_context.TaxCompliances, "RecId", "RecId", salesInvoiceTable.TaxCompliance);
            return View(salesInvoiceTable);
        }

        // GET: SalesInvoiceTables/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salesInvoiceTable = await _context.SalesInvoiceTables.FindAsync(id);
            if (salesInvoiceTable == null)
            {
                return NotFound();
            }
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "RecId", salesInvoiceTable.CustId);
            ViewData["InvoiceStatus"] = new SelectList(_context.InvoiceStatuses, "RecId", "RecId", salesInvoiceTable.InvoiceStatus);
            ViewData["InvoiceType"] = new SelectList(_context.InvoiceTypes, "RecId", "RecId", salesInvoiceTable.InvoiceType);
            ViewData["PaymentStatus"] = new SelectList(_context.PaymentStatuses, "RecId", "RecId", salesInvoiceTable.PaymentStatus);
            ViewData["ProjectId"] = new SelectList(_context.ProjTables, "RecId", "RecId", salesInvoiceTable.ProjectId);
            ViewData["SalesOrderId"] = new SelectList(_context.SalesOrders, "RecId", "RecId", salesInvoiceTable.SalesOrderId);
            ViewData["TaxCompliance"] = new SelectList(_context.TaxCompliances, "RecId", "RecId", salesInvoiceTable.TaxCompliance);
            return View(salesInvoiceTable);
        }

        // POST: SalesInvoiceTables/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,InvoiceId,InvoiceType,InvoiceDate,DueDate,PostingDate,DocumentDate,CurrencyCode,ExchangeRate,SalesOrderId,SalesQuotationId,SalesAgreementId,DeliveryNoteId,CustId,ShipToId,ContactPersonId,NetAmount,TaxAmount,GrossAmount,PaidAmount,OutstandingAmount,DiscountTotal,InvoiceStatus,PaymentStatus,ApprovalStatus,IsPosted,IsExported,ProjectId,CostCenterId,IsElectronic,EinvoiceGuid,FiscalizationId,TaxCompliance,CreatedBy,CreatedDateTime,ModifiedBy,ModifiedDateTime,PostedBy,PostedDateTime,Notes,InternalComments,AttachmentsCount")] SalesInvoiceTable salesInvoiceTable)
        {
            if (id != salesInvoiceTable.RecId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(salesInvoiceTable);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SalesInvoiceTableExists(salesInvoiceTable.RecId))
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
            ViewData["CustId"] = new SelectList(_context.CustTables, "RecId", "RecId", salesInvoiceTable.CustId);
            ViewData["InvoiceStatus"] = new SelectList(_context.InvoiceStatuses, "RecId", "RecId", salesInvoiceTable.InvoiceStatus);
            ViewData["InvoiceType"] = new SelectList(_context.InvoiceTypes, "RecId", "RecId", salesInvoiceTable.InvoiceType);
            ViewData["PaymentStatus"] = new SelectList(_context.PaymentStatuses, "RecId", "RecId", salesInvoiceTable.PaymentStatus);
            ViewData["ProjectId"] = new SelectList(_context.ProjTables, "RecId", "RecId", salesInvoiceTable.ProjectId);
            ViewData["SalesOrderId"] = new SelectList(_context.SalesOrders, "RecId", "RecId", salesInvoiceTable.SalesOrderId);
            ViewData["TaxCompliance"] = new SelectList(_context.TaxCompliances, "RecId", "RecId", salesInvoiceTable.TaxCompliance);
            return View(salesInvoiceTable);
        }

        // GET: SalesInvoiceTables/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salesInvoiceTable = await _context.SalesInvoiceTables
                .Include(s => s.Cust)
                .Include(s => s.InvoiceStatusNavigation)
                .Include(s => s.InvoiceTypeNavigation)
                .Include(s => s.PaymentStatusNavigation)
                .Include(s => s.Project)
                .Include(s => s.SalesOrder)
                .Include(s => s.TaxComplianceNavigation)
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (salesInvoiceTable == null)
            {
                return NotFound();
            }

            return View(salesInvoiceTable);
        }

        // POST: SalesInvoiceTables/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var salesInvoiceTable = await _context.SalesInvoiceTables.FindAsync(id);
            if (salesInvoiceTable != null)
            {
                _context.SalesInvoiceTables.Remove(salesInvoiceTable);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SalesInvoiceTableExists(long id)
        {
            return _context.SalesInvoiceTables.Any(e => e.RecId == id);
        }



    }
}
