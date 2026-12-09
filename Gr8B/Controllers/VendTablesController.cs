using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using Gr8B.Engine;
using System.Text.Json;

namespace Gr8B.Controllers
{
    public class VendTablesController : Controller
    {
        private readonly AppDbContext _context;

        public VendTablesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: VendTables
        public async Task<IActionResult> Index()
        {
            return View(_context.VendTables.ToList());
        }


        [HttpPost]
        public IActionResult LoadData([FromBody] DataTableRequest request)
        {
            var query = _context.VendTables.AsQueryable();

            // Filtrowanie (Search)
            if (!string.IsNullOrEmpty(request.Search.Value))
            {
                var term = request.Search.Value.ToLower();
                query = query.Where(x =>
                    x.VendName.ToLower().Contains(term) ||
                    x.Nip.ToString().Contains(term) ||
                    x.VendAlias.ToString().Contains(term)
                    );
                //x.CreatedDate.ToString("yyyy-MM-dd").Contains(term));
            }

            // Sortowanie
            if (request.Order.Any())
            {
                var columnName = request.Columns[request.Order[0].Column].Data;
                var sortDir = request.Order[0].Dir == "asc" ? "OrderBy" : "OrderByDescending";
                query = query.OrderByDynamic(columnName, sortDir);
            }


            var totalRecords = query.Count();

            // Stronicowanie
            var data = query
                .Skip(request.Start)
                .Take(request.Length)
                .ToList();

            return Json(new
            {
                draw = request.Draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data
            });

            return new JsonResult(new
            {
                draw = request.Draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data
            }, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }




        // GET: VendTables/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vendTable = await _context.VendTables
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (vendTable == null)
            {
                return NotFound();
            }

            return View(vendTable);
        }

        // GET: VendTables/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: VendTables/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RecId,VendAlias,VendName,Nip,Zip,Street,City,Country")] VendTable vendTable)
        {
            if (ModelState.IsValid)
            {
                _context.Add(vendTable);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(vendTable);
        }

        // GET: VendTables/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vendTable = await _context.VendTables.FindAsync(id);
            if (vendTable == null)
            {
                return NotFound();
            }
            return View(vendTable);
        }

        // POST: VendTables/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RecId,VendAlias,VendName,Nip,Zip,Street,City,Country")] VendTable vendTable)
        {
            if (id != vendTable.RecId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(vendTable);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VendTableExists(vendTable.RecId))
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
            return View(vendTable);
        }

        // GET: VendTables/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vendTable = await _context.VendTables
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (vendTable == null)
            {
                return NotFound();
            }

            return View(vendTable);
        }

        // POST: VendTables/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var vendTable = await _context.VendTables.FindAsync(id);
            if (vendTable != null)
            {
                _context.VendTables.Remove(vendTable);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool VendTableExists(long id)
        {
            return _context.VendTables.Any(e => e.RecId == id);
        }
    }
}
