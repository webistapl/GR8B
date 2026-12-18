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
using Gr8B.ViewModels;
using AutoMapper;
using Gr8B.DTO;
using Microsoft.AspNetCore.Authorization;
using Gr8B.Companies;

namespace Gr8B.Controllers
{
    // Zamówienia są dokumentami spółki (TSK-025): każdy odczyt i zapis działa w zweryfikowanym kontekście spółki.
    [Authorize(Roles = "Sprzedaż,Admin")]
    [RequireCompany]
    public class SalesOrdersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;
        private readonly ISalesInvoiceService _salesInvoiceService;
        private readonly ILogger<SalesOrdersController> _logger;
        private readonly IUserContextService _userContext;
        private readonly Gr8B.Companies.ICompanyContext _company;
        private readonly INumberSequenceService _numbers;

        /// <summary>Kod numeratora zamówień sprzedaży w spółce (COM-02, TSK-013).</summary>
        public const string NumberSequenceCode = "SO";

        /// <summary>Stały kod rodzaju dokumentu w operacjach tworzenia (US-007).</summary>
        public const string CreateOperationDocumentType = "SalesOrder";

        public SalesOrdersController(
            AppDbContext context,
            IMapper mapper,
            ISalesInvoiceService salesInvoiceService,
            ILogger<SalesOrdersController> logger,
            IUserContextService userContext,
            Gr8B.Companies.ICompanyContext company,
            INumberSequenceService numbers)
        {
            _numbers = numbers;
            _company = company;
            _userContext = userContext;
            _context = context;
            _mapper = mapper;
            _salesInvoiceService = salesInvoiceService;
            _logger = logger;
        }

        private async Task<IQueryable<SalesOrder>> OwnAsync() => _context.SalesOrders.InCompany(await _company.CodeAsync());

        /// <summary>Klient i projekt należą do spółki zamówienia, a projekt klienta - do klienta zamówienia (D7.3: jeden klient rozliczeniowy).</summary>
        private async Task<string?> ValidateReferencesAsync(string dataAreaId, long? custId, long? projId)
        {
            if (custId != null && !await _context.CustTables.AnyAsync(c => c.RecId == custId && c.DataAreaId == dataAreaId))
                return "Wybrany klient nie istnieje w tej spółce.";
            if (projId != null)
            {
                var project = await _context.ProjTables.Where(p => p.RecId == projId && p.DataAreaId == dataAreaId).Select(p => new { p.CustId }).FirstOrDefaultAsync();
                if (project == null)
                    return "Wybrany projekt nie istnieje w tej spółce.";
                if (project.CustId != null && project.CustId != custId)
                    return "Projekt należy do innego klienta niż zamówienie.";
            }
            return null;
        }

        // GET: SalesOrders
        public async Task<IActionResult> Index(long? salesRepId)
        {
            var query = (await OwnAsync())
                .Include(o => o.Cust)
                .Include(o => o.SalesRep)
                .Include(o => o.OrderType)
                .Include(o => o.SalesOrderStatusNavigation)
                .AsQueryable();

            if (salesRepId.HasValue)
                query = query.Where(o => o.SalesRepId == salesRepId.Value);

            var list = await query.OrderByDescending(o => o.ModifiedDateTime ?? o.CreatedDate).ToListAsync();


            return View(list);
        }


        // GET: SalesOrders/Details/5
        public async Task<IActionResult> Details(long id)
        {
            var header = await (await OwnAsync())
                .Include(o => o.Cust)
                //.Include(o => o.SalesRep)
                .Include(o => o.CurrencyCodeNavigation)
                .Include(o => o.Proj)
                //.Include(o => o.CreatedUserNavigation)
                //.Include(o => o.ModifiedByNavigation)
                .Include(o => o.OrderType)
                .Include(o => o.SalesOrderStatusNavigation)
                .FirstOrDefaultAsync(o => o.RecId == id);

            if (header == null)
                return NotFound();

            var vm = _mapper.Map<SalesOrderVM>(header);

            // Zmapuj linie powiązane z zamówieniem
            var lines = await _context.SalesOrderLines
                .Include(l => l.Item)
                .Where(l => l.SalesOrderId == id)
                .OrderBy(l => l.LineNumber)
                .Select(l => _mapper.Map<SalesOrderLineVM>(l))
                .ToListAsync();

            vm.SalesOrderLines = lines.ToList();

            // Sprawdź czy można utworzyć fakturę
            ViewBag.CanCreateInvoice = await CanCreateInvoiceAsync(id);
            ViewBag.CanEditLines = await IsEditableAsync(header);
            ViewBag.Items = await _context.InventTables.AsNoTracking().Where(i => i.IsActive).OrderBy(i => i.ItemName)
                .Select(i => new { i.RecId, Text = i.ItemId + " - " + i.ItemName }).ToListAsync();

            return View(vm);
        }


        // GET: SalesOrders/Create
        [HttpGet]
        public async Task<IActionResult> Create(long id)
        {
            var order = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            var vm = order != null ? _mapper.Map<SalesOrderVM>(order) : new SalesOrderVM();
            vm.RecId = 0;
            vm.Version = 0;
            vm.SalesOrderId = null; // numer nadaje serwer przy zapisie
            vm.CreateToken = Guid.NewGuid(); // jedna operacja utworzenia na otwarty formularz (US-007)
            await LoadSelectListsAsync(vm);
            return View(vm);
        }

        // POST: SalesOrders/Create
        // Wejście to SalesOrderInput (tylko pola edytowalne). Numer, stan roboczy i suma pochodzą z serwera, nie z formularza.
        // Ponowienie tego samego formularza (ten sam token) zwraca wcześniej utworzone zamówienie zamiast duplikatu (US-007).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SalesOrderInput input)
        {
            var dataAreaId = await _company.CodeAsync();
            var accountId = _userContext.RequireActor().AccountId;
            if (input.CreateToken == Guid.Empty)
            {
                // Formularz bez tokenu (np. otwarty przed wdrożeniem): nowy token, a zapis wymaga świadomego ponowienia.
                ModelState.AddModelError(string.Empty, "Formularz nie ma identyfikatora operacji. Sprawdź dane i zapisz ponownie.");
                ModelState.Remove(nameof(SalesOrderInput.CreateToken));
                input.CreateToken = Guid.NewGuid();
                return await FormViewAsync(input, null);
            }

            var operations = new DocumentCreateOperations(_context);
            var requestHash = CreateRequestHash(input);
            // Udana operacja jest rozpoznawana przed walidacją i rezerwacją numeru: ponowienie nie zależy od zmian słowników.
            var completed = await operations.FindAsync(dataAreaId, CreateOperationDocumentType, accountId, input.CreateToken);
            if (completed != null)
                return await CompletedCreateAsync(completed, requestHash, input);

            await ValidateInputAsync(input, dataAreaId, null);
            long? initialStatus = null;
            if (ModelState.IsValid)
            {
                initialStatus = await ResolveInitialStatusAsync();
                if (initialStatus == null)
                    ModelState.AddModelError(string.Empty, "Brak jednego aktywnego domyślnego statusu zamówienia roboczego w słowniku statusów; uzupełnij słownik.");
            }
            if (!ModelState.IsValid)
                return await FormViewAsync(input, null);

            var userId = await GetCurrentEmployeeIdAsync();
            long orderRecId;
            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                // Zajęcie operacji przed numerem: równoległe żądanie z tym samym tokenem czeka tutaj i nie rezerwuje numeru.
                var claim = await operations.TryClaimAsync(dataAreaId, CreateOperationDocumentType, accountId, input.CreateToken, requestHash);
                if (claim == null)
                {
                    await transaction.RollbackAsync();
                    completed = await operations.FindAsync(dataAreaId, CreateOperationDocumentType, accountId, input.CreateToken);
                    if (completed != null)
                        return await CompletedCreateAsync(completed, requestHash, input);
                    ModelState.AddModelError(string.Empty, "Nie udało się zapisać zamówienia. Sprawdź dane i ponów zapis.");
                    return await FormViewAsync(input, null);
                }

                // Numer nadaje serwer w numeracji spółki (własna, krótka transakcja numeratora); użytkownik go nie podaje.
                var number = await _numbers.GetNextNumberAsync(NumberSequenceCode, dataAreaId, userId, HttpContext.RequestAborted);
                var entity = new SalesOrder
                {
                    DataAreaId = dataAreaId,
                    SalesOrderId = number,
                    Description = input.Description,
                    CustId = input.CustId,
                    ExtSalesOrderId = input.ExtSalesOrderId,
                    SalesOrderStatus = initialStatus!.Value,
                    OrderTypeId = input.OrderTypeId,
                    ProjId = input.ProjId,
                    SalesRepId = input.SalesRepId ?? userId,
                    ExpectedShipDate = AsUtc(input.ExpectedShipDate),
                    TotalAmount = 0m, // nowe zamówienie nie ma pozycji; suma powstaje z pozycji
                    CurrencyCode = input.CurrencyCode,
                    PaymentTermsId = input.PaymentTermsId,
                    ShippingMethodId = input.ShippingMethodId,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = userId
                };
                _context.SalesOrders.Add(entity);
                try
                {
                    await _context.SaveChangesAsync();
                    await operations.CompleteAsync(claim.Value, entity.RecId);
                    await transaction.CommitAsync();
                }
                catch (DbUpdateException)
                {
                    // Klucz obcy lub unikalny numer odrzucone przez bazę: wycofanie usuwa też zajęcie operacji, bez cichego sukcesu.
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    ModelState.AddModelError(string.Empty, "Nie udało się zapisać zamówienia. Sprawdź dane i ponów zapis.");
                    return await FormViewAsync(input, null);
                }
                orderRecId = entity.RecId;
            }
            return RedirectToAction(nameof(Details), new { id = orderRecId });
        }

        /// <summary>
        /// Wynik zatwierdzonej operacji: ta sama treść zwraca odnośnik do tego samego zamówienia, inna treść to jawny konflikt.
        /// Kontrola członkostwa spółki już się odbyła (filtr), a zamówienie jest czytane wyłącznie w bieżącej spółce.
        /// </summary>
        private async Task<IActionResult> CompletedCreateAsync(DocumentCreateOperation completed, string requestHash, SalesOrderInput input)
        {
            var order = completed.DocumentRecId == null ? null
                : await (await OwnAsync()).AsNoTracking().Where(o => o.RecId == completed.DocumentRecId)
                    .Select(o => new { o.RecId, o.SalesOrderId }).FirstOrDefaultAsync();
            if (order != null && string.Equals(completed.RequestHash, requestHash, StringComparison.Ordinal))
                return RedirectToAction(nameof(Details), new { id = order.RecId });

            ModelState.AddModelError(string.Empty, order == null
                ? "Ta operacja została już zakończona, ale jej zamówienie nie jest dostępne. Otwórz nowy formularz."
                : $"Ten formularz utworzył już zamówienie {order.SalesOrderId} z innymi danymi. Otwórz zamówienie albo nowy formularz.");
            var conflict = (ViewResult)await FormViewAsync(input, null);
            conflict.StatusCode = StatusCodes.Status409Conflict;
            return conflict;
        }

        /// <summary>Treść żądania utworzenia w postaci znormalizowanej (daty bez czasu); kolejność pól jest częścią kontraktu.</summary>
        private static string CreateRequestHash(SalesOrderInput input) => DocumentCreateOperations.Hash(
            "v1", input.Description, input.CustId, input.ExtSalesOrderId, input.OrderTypeId, input.ProjId, input.SalesRepId,
            input.ExpectedShipDate?.Date, input.CurrencyCode, input.PaymentTermsId, input.ShippingMethodId);

        // GET: SalesOrders/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var order = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            if (order == null) return NotFound();

            var vm = _mapper.Map<SalesOrderVM>(order);
            await LoadSelectListsAsync(vm);
            return View(vm);
        }

        // POST: SalesOrders/Edit/5
        // Status dokumentu pozostaje bez zmian; suma jest przeliczana z pozycji. Pola statusu i sumy z formularza nie istnieją.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, SalesOrderInput input)
        {
            if (id != input.RecId) return BadRequest();

            var entity = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            if (entity == null) return NotFound();

            await ValidateInputAsync(input, entity.DataAreaId, id);
            if (!ModelState.IsValid)
                return await FormViewAsync(input, entity);

            var userId = await GetCurrentEmployeeIdAsync();
            // Wersja z formularza jest wartością oryginalną: zapis zmienionego w międzyczasie zamówienia kończy się konfliktem.
            _context.Entry(entity).Property(e => e.Version).OriginalValue = input.Version;

            entity.Description = input.Description;
            entity.CustId = input.CustId;
            entity.ExtSalesOrderId = input.ExtSalesOrderId;
            entity.OrderTypeId = input.OrderTypeId;
            entity.ProjId = input.ProjId;
            if (input.SalesRepId != null) entity.SalesRepId = input.SalesRepId.Value;
            entity.ExpectedShipDate = AsUtc(input.ExpectedShipDate);
            entity.CurrencyCode = input.CurrencyCode;
            entity.PaymentTermsId = input.PaymentTermsId;
            entity.ShippingMethodId = input.ShippingMethodId;
            entity.TotalAmount = await SumLinesAsync(entity.RecId);

            entity.ModifiedDateTime = DateTime.UtcNow;
            entity.ModifiedBy = userId;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                var current = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
                if (current == null) return NotFound();
                var currentVm = _mapper.Map<SalesOrderVM>(current);
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, "Zamówienie zostało zmienione przez inną osobę. Poniżej są aktualne dane; sprawdź je i ponów edycję.");
                await LoadSelectListsAsync(currentVm);
                return View(currentVm);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Status linii anulowanej (jak w <see cref="CanCreateInvoiceAsync"/>); nie wlicza się do sumy zamówienia.</summary>
        private const int CancelledLineStatus = 7;

        private async Task<decimal> SumLinesAsync(long orderId)
            => await _context.SalesOrderLines
                .Where(l => l.SalesOrderId == orderId && l.SalesLineStatus != CancelledLineStatus)
                .SumAsync(l => l.TotalLineAmount ?? 0m);

        /// <summary>Data wysyłki jest datą kalendarzową z formularza zapisywaną jako moment UTC (kolumna timestamptz).</summary>
        private static DateTime? AsUtc(DateTime? value)
            => value == null ? null : DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Utc);

        /// <summary>Stan roboczy nowego zamówienia: jedyny aktywny status oznaczony jako domyślny (bez RecId z formularza).</summary>
        private async Task<long?> ResolveInitialStatusAsync()
        {
            var defaults = await _context.SalesOrderStatuses.Where(s => s.IsActive && s.IsDefault).Select(s => s.RecId).Take(2).ToListAsync();
            return defaults.Count == 1 ? defaults[0] : null;
        }

        /// <summary>Pola formularza, klient/projekt spółki oraz słowniki; błędy trafiają do ModelState. Numer nadaje serwer.</summary>
        private async Task ValidateInputAsync(SalesOrderInput input, string dataAreaId, long? existingId)
        {
            if (input.Description?.Length > 50)
                ModelState.AddModelError(nameof(SalesOrderInput.Description), "Opis może mieć najwyżej 50 znaków.");
            if (input.ExtSalesOrderId?.Length > 50)
                ModelState.AddModelError(nameof(SalesOrderInput.ExtSalesOrderId), "Numer zewnętrzny może mieć najwyżej 50 znaków.");
            if (input.OrderTypeId <= 0 || !await _context.OrderTypeTables.AnyAsync(t => t.RecId == input.OrderTypeId))
                ModelState.AddModelError(nameof(SalesOrderInput.OrderTypeId), "Wybierz typ zamówienia.");
            if (input.SalesRepId != null && !await _context.Employees.AnyAsync(e => e.RecId == input.SalesRepId))
                ModelState.AddModelError(nameof(SalesOrderInput.SalesRepId), "Wybierz handlowca z listy.");
            if (input.CurrencyCode != null && !await _context.CurrencyTables.AnyAsync(c => c.RecId == input.CurrencyCode))
                ModelState.AddModelError(nameof(SalesOrderInput.CurrencyCode), "Wybierz walutę z listy.");
            if (input.PaymentTermsId != null && !await _context.PaymentTermsTables.AnyAsync(p => p.RecId == input.PaymentTermsId))
                ModelState.AddModelError(nameof(SalesOrderInput.PaymentTermsId), "Wybierz warunki płatności z listy.");
            if (input.ShippingMethodId != null && !await _context.ShippingMethodTables.AnyAsync(m => m.RecId == input.ShippingMethodId))
                ModelState.AddModelError(nameof(SalesOrderInput.ShippingMethodId), "Wybierz metodę wysyłki z listy.");

            if (!ModelState.IsValid) return;
            var referenceError = await ValidateReferencesAsync(dataAreaId, input.CustId, input.ProjId);
            if (referenceError != null)
                ModelState.AddModelError(string.Empty, referenceError);
        }

        /// <summary>Widok z błędami: wartości wpisane przez użytkownika, a status i suma z zapisanego zamówienia (tylko do odczytu).</summary>
        private async Task<IActionResult> FormViewAsync(SalesOrderInput input, SalesOrder? existing)
        {
            var vm = new SalesOrderVM
            {
                RecId = input.RecId, Version = input.Version, SalesOrderId = existing?.SalesOrderId, CreateToken = input.CreateToken, Description = input.Description,
                CustId = input.CustId, ExtSalesOrderId = input.ExtSalesOrderId, OrderTypeId = input.OrderTypeId, ProjId = input.ProjId,
                SalesRepId = input.SalesRepId ?? existing?.SalesRepId ?? 0, ExpectedShipDate = input.ExpectedShipDate,
                CurrencyCode = input.CurrencyCode, PaymentTermsId = input.PaymentTermsId, ShippingMethodId = input.ShippingMethodId,
                SalesOrderStatus = existing?.SalesOrderStatus ?? 0, TotalAmount = existing?.TotalAmount
            };
            await LoadSelectListsAsync(vm);
            return View(existing == null ? nameof(Create) : nameof(Edit), vm);
        }

        private async Task LoadSelectListsAsync(SalesOrderVM vm)
        {
            var code = await _company.CodeAsync();
            vm.CustomerOptions = await _context.CustTables.InCompany(code).Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustAlias }).ToListAsync();
            vm.SalesRepOptions = await _context.Employees.OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
                .Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.LastName + " " + e.FirstName }).ToListAsync();
            vm.CurrencyOptions = await _context.CurrencyTables.Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CurrencyName }).ToListAsync();
            vm.ProjectOptions = await _context.ProjTables.InCompany(code).Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.ProjName }).ToListAsync();
            vm.OrderTypeOptions = await _context.OrderTypeTables.Select(t => new SelectListItem { Value = t.RecId.ToString(), Text = t.TypeName }).ToListAsync();
            vm.PaymentTermsOptions = await _context.PaymentTermsTables.Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name }).ToListAsync();
            vm.ShippingMethodOptions = await _context.ShippingMethodTables.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.Name }).ToListAsync();
            vm.SalesOrderStatuses = await _context.SalesOrderStatuses.Select(s => new SelectListItem { Value = s.RecId.ToString(), Text = s.StatusName }).ToListAsync();
        }

        /// <summary>Pracownik powiązany z kontem; bez powiązania odmowa (403), bez wartości zastępczej.</summary>
        private Task<long> GetCurrentEmployeeIdAsync() => _userContext.RequireEmployeeRecIdAsync(HttpContext.RequestAborted);

        // GET: SalesOrders/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var salesOrder = await (await OwnAsync())
                .FirstOrDefaultAsync(m => m.RecId == id);
            if (salesOrder == null)
            {
                return NotFound();
            }

            return View(salesOrder);
        }

        // POST: SalesOrders/Delete/5
        // Wersja widziana w formularzu musi zgadzać się z zapisaną: zmiana w międzyczasie chroni dokument przed usunięciem.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id, uint version)
        {
            var salesOrder = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == id);
            if (salesOrder == null) return NotFound();
            if (salesOrder.Version != version)
                return Conflict("Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź je przed usunięciem.");

            _context.Entry(salesOrder).Property(o => o.Version).OriginalValue = version;
            _context.SalesOrders.Remove(salesOrder);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return Conflict("Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź je przed usunięciem.");
            }
            return RedirectToAction(nameof(Index));
        }

        private bool SalesOrderExists(long id)
        {
            return _context.SalesOrders.Any(e => e.RecId == id);
        }

        [HttpPost]
        public async Task<JsonResult> LoadData()
        {
            var salesOrders = (await OwnAsync())
                .Include(s => s.Cust)
                .Include(s => s.SalesRep)
                .Include(s => s.CurrencyCodeNavigation)
                .Include(s => s.OrderType)
                .Select(s => new
                {
                    s.SalesOrderId,
                    s.Description,
                    CustAlias = s.Cust.CustAlias,
                    s.CreatedDate,
                    s.ExtSalesOrderId,
                    CreatedUser = s.CreatedUserNavigation.FullName,
                    s.SalesOrderStatus,
                    SalesRep = s.SalesRep.FullName,
                    ProjName = s.Proj.ProjName,
                    s.ExpectedShipDate,
                    s.PaymentTermsId,
                    s.ShippingMethodId,
                    s.TotalAmount,
                    s.ModifiedDateTime,
                    ModifiedBy = s.ModifiedByNavigation.FullName,
                    Currency = s.CurrencyCodeNavigation.CurrencyName,
                    OrderType = s.OrderType.TypeName
                }).ToList();

            return Json(new { data = salesOrders });
        }

        [HttpGet]
        public async Task<PartialViewResult> EditLine(long id)
        {
            var code = await _company.CodeAsync();
            var entity = await _context.SalesOrderLines
                .Include(l => l.Item)
                .Where(l => _context.SalesOrders.Any(o => o.RecId == l.SalesOrderId && o.DataAreaId == code))
                .FirstOrDefaultAsync(l => l.RecId == id);

            if (entity == null) return PartialView("_LineEditError");

            var dto = new SalesOrderLineEditDto
            {
                RecId = entity.RecId,
                Qty = entity.Qty,
                SalesPrice = entity.SalesPrice,
                DiscountPercentage = entity.DiscountPercentage,
                Description = entity.Description
            };

            return PartialView("_EditSalesLine", dto);
        }

        private const string LineConflictMessage = "Pozycja została zmieniona przez inną osobę. Odśwież stronę i sprawdź ją przed ponowieniem zmiany.";

        /// <summary>Pozycje można zmieniać tylko w zamówieniu roboczym (status domyślny); dalsze stany obsługują osobne zadania.</summary>
        private async Task<bool> IsEditableAsync(SalesOrder order)
            => await _context.SalesOrderStatuses.AnyAsync(s => s.RecId == order.SalesOrderStatus && s.IsDefault);

        private static decimal LineTotal(decimal qty, decimal price, decimal discountPercentage)
            => decimal.Round(qty * price * (1 - discountPercentage / 100m), 2, MidpointRounding.AwayFromZero);

        private async Task RecalculateTotalAsync(SalesOrder header, SalesOrderLine? pending)
        {
            // Suma zamówienia pochodzi z pozycji i jest zapisywana w tej samej transakcji co zmiana pozycji.
            var others = await _context.SalesOrderLines
                .Where(l => l.SalesOrderId == header.RecId && (pending == null || l.RecId != pending.RecId || pending.RecId == 0) && l.SalesLineStatus != CancelledLineStatus)
                .SumAsync(l => l.TotalLineAmount ?? 0m);
            var own = pending != null && pending.SalesLineStatus != CancelledLineStatus ? pending.TotalLineAmount ?? 0m : 0m;
            header.TotalAmount = others + own;
            // Zmiana pozycji musi sprawdzić xmin nagłówka również przy tej samej sumie.
            _context.Entry(header).Property(o => o.TotalAmount).IsModified = true;
        }

        private object LineResult(SalesOrderLine line, SalesOrder header) => new
        {
            id = line.RecId,
            version = line.Version,
            lineNumber = line.LineNumber,
            total = line.TotalLineAmount?.ToString("N2"),
            formattedTotal = line.TotalLineAmount?.ToString("N2"),
            formattedLineTotal = line.TotalLineAmount?.ToString("N2"),
            orderTotal = header.TotalAmount?.ToString("N2"),
            qty = line.Qty,
            price = line.SalesPrice,
            discount = line.DiscountPercentage
        };

        private IActionResult? ValidateAmounts(decimal qty, decimal price, bool confirmZero, decimal discount)
        {
            if (decimal.Round(qty, 4) != qty) return BadRequest(new { error = "Ilość może mieć najwyżej 4 miejsca po przecinku." });
            if (decimal.Round(price, 4) != price) return BadRequest(new { error = "Cena może mieć najwyżej 4 miejsca po przecinku." });
            if (decimal.Round(discount, 2) != discount) return BadRequest(new { error = "Rabat może mieć najwyżej 2 miejsca po przecinku." });
            if (price == 0m && !confirmZero) return BadRequest(new { error = "Cena zero wymaga potwierdzenia.", requiresZeroPriceConfirmation = true });
            return null;
        }

        /// <summary>Dodanie pozycji do zamówienia roboczego bieżącej spółki: rodzic, jednostka, numer i suma po stronie serwera.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLine(Gr8B.DTO.SalesOrderLineInput input)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)) });
            var invalid = ValidateAmounts(input.Qty!.Value, input.SalesPrice!.Value, input.ConfirmZeroPrice, input.DiscountPercentage);
            if (invalid != null) return invalid;

            var header = await (await OwnAsync()).FirstOrDefaultAsync(o => o.RecId == input.SalesOrderId);
            if (header == null) return NotFound();
            if (!await IsEditableAsync(header))
                return Conflict(new { error = "Pozycje można dodawać tylko do zamówienia roboczego." });
            var item = await _context.InventTables.AsNoTracking().Where(i => i.RecId == input.ItemId && i.IsActive)
                .Select(i => new { i.RecId, i.UnitId }).FirstOrDefaultAsync();
            if (item == null)
                return BadRequest(new { error = "Wybrany towar nie istnieje lub jest nieaktywny." });

            var employee = await GetCurrentEmployeeIdAsync();
            var nextNumber = (await _context.SalesOrderLines.Where(l => l.SalesOrderId == header.RecId).MaxAsync(l => (int?)l.LineNumber) ?? 0) + 1;
            var line = new SalesOrderLine
            {
                SalesOrderId = header.RecId, ItemId = item.RecId, UnitId = item.UnitId, LineNumber = nextNumber,
                Qty = input.Qty.Value, QtyOrdered = input.Qty.Value, SalesPrice = input.SalesPrice.Value,
                DiscountPercentage = input.DiscountPercentage, Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
                TotalLineAmount = LineTotal(input.Qty.Value, input.SalesPrice.Value, input.DiscountPercentage),
                CreatedDateTime = DateTime.UtcNow, CreatedBy = employee
            };
            _context.SalesOrderLines.Add(line);
            await RecalculateTotalAsync(header, line);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Równoległe dodanie pozycji (ten sam numer) albo zmiana zamówienia: bez cichego sukcesu.
                _context.ChangeTracker.Clear();
                return Conflict(new { error = "Nie udało się dodać pozycji. Odśwież stronę i ponów próbę." });
            }
            return Ok(LineResult(line, header));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLine(SalesOrderLineEditDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            var invalid = ValidateAmounts(dto.Qty, dto.SalesPrice, dto.ConfirmZeroPrice, dto.DiscountPercentage);
            if (invalid != null) return invalid;

            var code = await _company.CodeAsync();
            var entity = await _context.SalesOrderLines
                .Where(l => _context.SalesOrders.Any(o => o.RecId == l.SalesOrderId && o.DataAreaId == code))
                .FirstOrDefaultAsync(l => l.RecId == dto.RecId);
            if (entity == null) return NotFound();
            var header = await _context.SalesOrders.FirstAsync(o => o.RecId == entity.SalesOrderId);
            if (!await IsEditableAsync(header))
                return Conflict(new { error = "Pozycje można zmieniać tylko w zamówieniu roboczym." });
            if (entity.SalesLineStatus == CancelledLineStatus)
                return Conflict(new { error = "Pozycja jest anulowana i nie można jej zmieniać." });
            if (entity.Version != dto.Version)
                return Conflict(new { error = LineConflictMessage });

            _context.Entry(entity).Property(l => l.Version).OriginalValue = dto.Version;
            entity.Qty = dto.Qty;
            entity.QtyOrdered = dto.Qty;
            entity.SalesPrice = dto.SalesPrice;
            entity.DiscountPercentage = dto.DiscountPercentage;
            entity.Description = dto.Description ?? entity.Description;
            entity.TotalLineAmount = LineTotal(dto.Qty, dto.SalesPrice, dto.DiscountPercentage);
            entity.ModifiedDateTime = DateTime.UtcNow;
            entity.ModifiedBy = await GetCurrentEmployeeIdAsync();
            await RecalculateTotalAsync(header, entity);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return Conflict(new { error = LineConflictMessage });
            }
            return Ok(LineResult(entity, header));
        }

        /// <summary>Anulowanie pozycji zamiast usunięcia: wiersz zostaje, nie wlicza się do sumy.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelLine(long id, uint version)
        {
            var code = await _company.CodeAsync();
            var entity = await _context.SalesOrderLines
                .Where(l => _context.SalesOrders.Any(o => o.RecId == l.SalesOrderId && o.DataAreaId == code))
                .FirstOrDefaultAsync(l => l.RecId == id);
            if (entity == null) return NotFound();
            var header = await _context.SalesOrders.FirstAsync(o => o.RecId == entity.SalesOrderId);
            if (!await IsEditableAsync(header))
                return Conflict(new { error = "Pozycje można anulować tylko w zamówieniu roboczym." });
            if (entity.SalesLineStatus == CancelledLineStatus)
                return Conflict(new { error = "Pozycja jest już anulowana." });
            if (entity.Version != version)
                return Conflict(new { error = LineConflictMessage });

            _context.Entry(entity).Property(l => l.Version).OriginalValue = version;
            entity.SalesLineStatus = CancelledLineStatus;
            entity.ModifiedDateTime = DateTime.UtcNow;
            entity.ModifiedBy = await GetCurrentEmployeeIdAsync();
            await RecalculateTotalAsync(header, entity);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return Conflict(new { error = LineConflictMessage });
            }
            return Ok(LineResult(entity, header));
        }


        // Starsze trasy korzystaj? z tej samej walidacji i filtra w?a?ciciela pozycji.
        // DTO nie zawiera zam?wienia/towaru nowej pozycji, wi?c nie mo?e s?u?y? do jej tworzenia.
        [HttpPost]
        public Task<IActionResult> UpdateLineInline(SalesOrderLineEditDto dto) => EditLine(dto);

        [HttpPost]
        public Task<IActionResult> SaveLine(SalesOrderLineEditDto dto) => EditLine(dto);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateInvoice(long salesOrderId)
        {
            try
            {
                if (!await CanCreateInvoiceAsync(salesOrderId))
                {
                    TempData["ErrorMessage"] = "Nie można utworzyć faktury dla tego zamówienia";
                    return RedirectToAction("Details", new { id = salesOrderId });
                }

                var userId = await GetCurrentEmployeeIdAsync();

                var result = await _salesInvoiceService.CreateInvoiceFromSalesOrderAsync(salesOrderId, userId, await Gr8B.Companies.CompanyScope.CodeAsync(_company));

                if (!result.IsSuccess)
                {
                    TempData["ErrorMessage"] = result.ErrorMessage;
                    return RedirectToAction("Details", new { id = salesOrderId });
                }

                TempData["SuccessMessage"] = "Faktura została pomyślnie utworzona";
                return RedirectToAction("Details", "SalesInvoices", new { id = result.Data.RecId });
            }
            catch (ActorRequirementException)
            {
                throw; // czytelna odmowa 403 obsługiwana przez filtr, nie ogólny błąd
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd podczas tworzenia faktury dla zamówienia {SalesOrderId}", salesOrderId);
                TempData["ErrorMessage"] = "Wystąpił błąd podczas tworzenia faktury";
                return RedirectToAction("Details", new { id = salesOrderId });
            }
        }

        private async Task<bool> CanCreateInvoiceAsync(long salesOrderId)
        {
            // Sprawdź czy zamówienie istnieje i nie jest anulowane
            var order = await (await OwnAsync())
                .Include(o => o.SalesOrderLines)
                .FirstOrDefaultAsync(o => o.RecId == salesOrderId);

            if (order == null || order.SalesOrderStatus == 7)//(long)SalesOrderStatus.Cancelled)
                return false;

            // Sprawdź czy istnieją nieanulowane pozycje
            if (!order.SalesOrderLines.Any(l => l.SalesLineStatus != 7))
                return false;

            // Sprawdź czy nie ma już faktury dla tego zamówienia
            var hasInvoice = await _context.SalesInvoiceTables
                .AnyAsync(i => i.SalesOrderId == salesOrderId);

            return !hasInvoice;
        }

    }

}

