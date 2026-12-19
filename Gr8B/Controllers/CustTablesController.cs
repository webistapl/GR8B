using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.EntityFrameworkCore.Metadata;
using Gr8B.Mapping;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Gr8B.Companies;
using Gr8B.Engine;
using Npgsql;

namespace Gr8B.Controllers
{
    // Klienci należą do spółki (TSK-011): odczyty i zapisy działają w zweryfikowanym kontekście spółki.
    [RequireCompany]
    public class CustTablesController : Controller
    {
        private readonly AppDbContext _context;

        private readonly IMapper _mapper;
        private readonly ICompanyContext _company;


        public CustTablesController(AppDbContext context, IMapper mapper, ICompanyContext company)
        {
            _context = context;
            _company = company;
            _mapper = mapper;
        }

        private async Task<IQueryable<CustTable>> OwnAsync() => _context.CustTables.InCompany(await _company.CodeAsync());

        // GET: CustTables
        public async Task<IActionResult> Index(string search)
        {
            var query = (await OwnAsync())
                .Include(c => c.CustomerType)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => c.CustName.Contains(search));
            }

            var list = await query.ToListAsync();
            return View(list);
        }



        // GET: CustTables/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(long id)
        {
            var custTable = await (await OwnAsync())
                .Include(c => c.CustomerType)
                .Include(c => c.SalesOrders)
                .Include(c => c.CrmContactPeople)
                //.Include(c => c.SalesInteractions)
                .FirstOrDefaultAsync(c => c.RecId == id);

            if (custTable == null)
            {
                return NotFound();
            }

            var custTableVM = _mapper.Map<CustTableVM>(custTable);

            return View(custTableVM);
        }


        /// <summary>Pusty słownik daje czytelną informację na formularzu zamiast domyślnego RecId=1.</summary>
        private static void AddDictionaryWarnings(CustTableVM vm)
        {
            vm.DictionaryWarnings.Clear();
            if (vm.CountryOptions.Count == 0)
                vm.DictionaryWarnings.Add("Brak słownika krajów. Poproś administratora o jego uzupełnienie.");
            if (vm.CustTypeOptions.Count == 0)
                vm.DictionaryWarnings.Add("Brak słownika rodzajów odbiorców. Nie można zapisać klienta, dopóki administrator go nie uzupełni.");
        }

        /// <summary>
        /// TSK-015: przed zapisem pokazuje kartoteki spółki z tym samym NIP-em lub nazwą. Zwraca true, gdy formularz trzeba
        /// pokazać ponownie (są podobne kartoteki, a użytkownik nie potwierdził zapisu mimo to).
        /// </summary>
        private async Task<bool> NeedsDuplicateDecisionAsync(CustTableVM vm, long? excludeRecId)
        {
            vm.Duplicates = (await CustomerDuplicateFinder.FindAsync(_context, await _company.CodeAsync(), vm.CustName, vm.Nip, excludeRecId)).ToList();
            return vm.Duplicates.Count > 0 && !vm.ConfirmDuplicate;
        }

        private async Task FillOptionsAsync(CustTableVM vm)
        {
            vm.CountryOptions = await _context.CountryTables.OrderBy(c => c.CountryName)
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CountryName }).ToListAsync();
            vm.CustTypeOptions = await _context.CustomerTypeTables.OrderBy(c => c.TypeCode)
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.TypeName }).ToListAsync();
        }

        // GET: CustTables/Create
        public async Task<IActionResult> Create()
        {
            var countryTable = await _context.CountryTables.ToListAsync();
            if (countryTable != null && countryTable.Any())
            {
                ViewBag.Countries = new MultiSelectList(countryTable, "RecId", "Name");
            }
            else
            {
                ViewBag.Countries = new MultiSelectList(new List<CountryTable>());
            }

            var typeTable = await _context.CustomerTypeTables.ToListAsync();
            if (typeTable != null && typeTable.Any())
            {
                ViewBag.CustomerTypes = new MultiSelectList(typeTable, "RecId", "TypeName");
            }
            else
            {
                ViewBag.CustomerTypes = new MultiSelectList(new List<CustomerTypeTable>());
            }


            var model = new CustTableVM
            {
                CountryOptions = _context.CountryTables
                    .OrderBy(c => c.CountryName)
                    .Select(c => new SelectListItem
                    {
                        Value = c.RecId.ToString(),
                        Text = c.CountryName
                    })
                    .ToList(),
                CustTypeOptions = _context.CustomerTypeTables
                    .OrderBy(c => c.TypeCode)
                    .Select(c => new SelectListItem
                    {
                        Value = c.RecId.ToString(),
                        Text = c.TypeName
                    })
                    .ToList()
            };

            // Brak wartości domyślnych RecId (np. 1): użytkownik wybiera z listy, a brak słownika jest jawnie zgłoszony.
            model.IsActive = true;
            AddDictionaryWarnings(model);

            return View(model);
        }


        // POST: CustTables/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CustTableVM custTableVM)
        {
            if (custTableVM.CustomerTypeId <= 0)
                ModelState.AddModelError(nameof(CustTableVM.CustomerTypeId), "Wybierz rodzaj odbiorcy.");
            if (!ModelState.IsValid)
            {
                // Jeśli model nie jest poprawny, odśwież dropdowny
                custTableVM.CountryOptions = _context.CountryTables
                    .OrderBy(c => c.CountryName)
                    .Select(c => new SelectListItem
                    {
                        Value = c.RecId.ToString(),
                        Text = c.CountryName
                    })
                    .ToList();

                custTableVM.CustTypeOptions = _context.CustomerTypeTables
                    .OrderBy(c => c.TypeCode)
                    .Select(c => new SelectListItem
                    {
                        Value = c.RecId.ToString(),
                        Text = c.TypeName
                    })
                    .ToList();
                AddDictionaryWarnings(custTableVM);

                return View(custTableVM);
            }
            if (await NeedsDuplicateDecisionAsync(custTableVM, null))
            {
                await FillOptionsAsync(custTableVM);
                AddDictionaryWarnings(custTableVM);
                return View(custTableVM);
            }
            CustTable custTable = new CustTable();

            custTableVM.CustomerType = await _context.CustomerTypeTables.FirstOrDefaultAsync(c => c.RecId == custTableVM.CustomerTypeId);
            // Mapowanie obiektu
            try
            {
                custTable = _mapper.Map<CustTable>(custTableVM);
                custTable.DataAreaId = await _company.CodeAsync();
            }
            catch (AutoMapperMappingException ex)
            {
                Console.WriteLine($"Błąd mapowania: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Szczegóły: {ex.InnerException.Message}");
                }
                throw; // Możesz obsłużyć błąd lub ponownie go zgłosić
            }

            // Pobranie encji CustomerType


            if (custTable.CustomerType == null)
            {
                ModelState.AddModelError("CustomerTypeId", "Nie znaleziono typu klienta.");
                return View(custTableVM);
            }

            _context.Add(custTable);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }



        // GET: CustTables/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var custTable = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);

            if (custTable == null)
            {
                return NotFound();
            }

            var custTableVM = _mapper.Map<CustTableVM>(custTable);

            // Załaduj listy wyboru dla dropdownów
            custTableVM.CountryOptions = await _context.CountryTables
                .OrderBy(c => c.CountryName)
                .Select(c => new SelectListItem
                {
                    Value = c.RecId.ToString(),
                    Text = c.CountryName
                })
                .ToListAsync();

            custTableVM.CustTypeOptions = await _context.CustomerTypeTables
                .OrderBy(c => c.TypeCode)
                .Select(c => new SelectListItem
                {
                    Value = c.RecId.ToString(),
                    Text = c.TypeName
                })
                .ToListAsync();

            return View(custTableVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, CustTableVM custTableVM)
        {
            if (id != custTableVM.RecId)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                // Odśwież dropdowny, jeśli model ma błędy walidacji
                custTableVM.CountryOptions = await _context.CountryTables
                    .OrderBy(c => c.CountryName)
                    .Select(c => new SelectListItem
                    {
                        Value = c.RecId.ToString(),
                        Text = c.CountryName
                    })
                    .ToListAsync();

                custTableVM.CustTypeOptions = await _context.CustomerTypeTables
                    .OrderBy(c => c.TypeCode)
                    .Select(c => new SelectListItem
                    {
                        Value = c.RecId.ToString(),
                        Text = c.TypeName
                    })
                    .ToListAsync();

                return View(custTableVM);
            }

            // Encja jest ładowana w obrębie spółki; DataAreaId nie pochodzi z formularza i się nie zmienia.
            var custTable = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);
            if (custTable == null)
                return NotFound();
            // Ostrzeżenie tylko wtedy, gdy zmiana nazwy lub NIP-u czyni kartotekę podobną do innej tej samej spółki.
            var identityChanged = CustomerDuplicateFinder.NormalizeName(custTable.CustName) != CustomerDuplicateFinder.NormalizeName(custTableVM.CustName)
                || CustomerDuplicateFinder.NormalizeNip(custTable.Nip) != CustomerDuplicateFinder.NormalizeNip(custTableVM.Nip);
            if (identityChanged && await NeedsDuplicateDecisionAsync(custTableVM, custTable.RecId))
            {
                await FillOptionsAsync(custTableVM);
                return View(custTableVM);
            }
            _mapper.Map(custTableVM, custTable);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        // GET: CustTables/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var custTable = await (await OwnAsync())
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (custTable == null)
            {
                return NotFound();
            }

            return View(custTable);
        }

        /// <summary>
        /// Wycofanie klienta (TSK-016): klient użyty w dokumentach, kontaktach lub aktywnościach jest tylko dezaktywowany,
        /// więc historia pozostaje czytelna; usunięcie wiersza dotyczy wyłącznie klienta bez żadnych powiązań.
        /// Wersja z formularza chroni przed działaniem na nieaktualnych danych.
        /// </summary>
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id, uint version)
        {
            var custTable = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);
            if (custTable == null)
                return NotFound();
            if (custTable.Version != version)
                return Conflict("Klient został zmieniony przez inną osobę. Odśwież stronę i sprawdź go przed wycofaniem.");

            _context.Entry(custTable).Property(c => c.Version).OriginalValue = version;
            var wasUsed = await MasterDataReferences.CustomerIsUsedAsync(_context, custTable.DataAreaId, custTable.RecId);
            if (wasUsed)
                custTable.IsActive = false;
            else
                _context.CustTables.Remove(custTable);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return Conflict("Klient został zmieniony przez inną osobę. Odśwież stronę i sprawdź go przed wycofaniem.");
            }
            catch (DbUpdateException ex) when (!wasUsed &&
                ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                _context.ChangeTracker.Clear();
                var again = await (await OwnAsync()).FirstOrDefaultAsync(c => c.RecId == id);
                if (again == null) return NotFound();
                if (again.Version != version)
                    return Conflict("Klient został zmieniony przez inną osobę. Odśwież stronę i sprawdź go przed wycofaniem.");
                if (!await MasterDataReferences.CustomerIsUsedAsync(_context, again.DataAreaId, again.RecId))
                    throw;

                again.IsActive = false;
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    _context.ChangeTracker.Clear();
                    return Conflict("Klient został zmieniony przez inną osobę. Odśwież stronę i sprawdź go przed wycofaniem.");
                }
            }
            return RedirectToAction(nameof(Index));
        }


        private bool CustTableExists(long id)
        {
            return false;// _context.CustTable.Any(e => e.RecId == id);
        }
    }
}
