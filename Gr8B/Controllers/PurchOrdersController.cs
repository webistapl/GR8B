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
    public class PurchOrdersController : Controller
    {
        private readonly AppDbContext _context;

        public PurchOrdersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: PurchOrders
        public async Task<IActionResult> Index()
        {
            return View(await _context.PurchOrders.ToListAsync());
        }

        // GET: PurchOrders/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var purchOrder = await _context.PurchOrders
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (purchOrder == null)
            {
                return NotFound();
            }

            return View(purchOrder);
        }

        // GET: PurchOrders/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: PurchOrders/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RecId,PurchOrderId,Description,VendId,CreatedDate,ConfirmedDeliveryDate,DeliveryDate,PurchOrderStatus,Memo,ProjId")] PurchOrder purchOrder)
        {
            if (ModelState.IsValid)
            {
                _context.Add(purchOrder);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(purchOrder);
        }

        // GET: PurchOrders/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var purchOrder = await _context.PurchOrders.FindAsync(id);
            if (purchOrder == null)
            {
                return NotFound();
            }
            return View(purchOrder);
        }

        // POST: PurchOrders/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,PurchOrderId,Description,VendId,CreatedDate,ConfirmedDeliveryDate,DeliveryDate,PurchOrderStatus,Memo,ProjId")] PurchOrder purchOrder)
        {
            if (id != purchOrder.RecId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(purchOrder);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PurchOrderExists(purchOrder.RecId))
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
            return View(purchOrder);
        }

        // GET: PurchOrders/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var purchOrder = await _context.PurchOrders
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (purchOrder == null)
            {
                return NotFound();
            }

            return View(purchOrder);
        }

        // POST: PurchOrders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var purchOrder = await _context.PurchOrders.FindAsync(id);
            if (purchOrder != null)
            {
                _context.PurchOrders.Remove(purchOrder);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PurchOrderExists(long id)
        {
            return _context.PurchOrders.Any(e => e.RecId == id);
        }
    }
}
