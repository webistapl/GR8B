using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using Gr8B.Engine;
using AutoMapper;
using Gr8B.ViewModels;
using AutoMapper.QueryableExtensions;
using Gr8B.Companies;

namespace Gr8B.Controllers
{
    // Projekty należą do spółki (TSK-011): odczyty i zapisy działają w zweryfikowanym kontekście spółki.
    [RequireCompany]
    public class ProjTablesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly NumberSequenceService _numberSequenceService;
        private readonly IMapper _mapper;
        private readonly IUserContextService _userContextService;
        private readonly ICompanyContext _company;

        public ProjTablesController(AppDbContext context, NumberSequenceService numberSequenceService, IMapper mapper, IUserContextService userContextService, ICompanyContext company)
        {
            _company = company;
            _context = context;
            _numberSequenceService = numberSequenceService;
            _mapper = mapper;
            _userContextService = userContextService;
        }

        private async Task<IQueryable<ProjTable>> OwnAsync() => _context.ProjTables.InCompany(await _company.CodeAsync());

        // GET: ProjTables
        public async Task<IActionResult> Index(int? statusFilter, long? customerFilter, long? managerFilter)
        {
            var query = (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .Include(p => p.Manager)
                .Include(p => p.Phase)
                .Include(p => p.ProjTypeNavigation)
                .Include(p => p.ProjPriorityNavigation)
                .Include(p => p.ProjStatusNavigation)
                .AsQueryable();

            if (statusFilter.HasValue)
                query = query.Where(p => p.ProjStatus == statusFilter);

            if (customerFilter.HasValue)
                query = query.Where(p => p.CustId == customerFilter);

            if (managerFilter.HasValue)
                query = query.Where(p => p.ManagerId == managerFilter);

            var projects = await query
                .OrderByDescending(p => p.CreatedDate)
                .ProjectTo<ProjTableVM>(_mapper.ConfigurationProvider)
                .ToListAsync();

            // Dropdowny (ViewBag lub TempData zależnie od Twojej architektury)
            /*
            ViewBag.StatusList = await _context.ProjectStatuses
                .Select(s => new SelectListItem { Value = s.Code.ToString(), Text = s.Name })
                .ToListAsync();
            */
            ViewBag.StatusList = await _context.ProjectStatuses
                .Select(c => new SelectListItem
                {
                    Value = c.RecId.ToString(),
                    Text = c.Name,
                    Selected = (statusFilter.HasValue && c.RecId == statusFilter.Value)
                }).ToListAsync();

            ViewBag.CustomerList = await (await OwnCustomersAsync())
                .Select(c => new SelectListItem
                {
                    Value = c.RecId.ToString(),
                    Text = c.CustName,
                    Selected = (customerFilter.HasValue && c.RecId == customerFilter.Value)
                }).ToListAsync();
            /*
            ViewBag.ManagerList = await _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.RecId.ToString(),
                    Text = e.FullName,
                    Selected = (managerFilter.HasValue && e.RecId == managerFilter.Value)
                }).ToListAsync();
            */
            return View(projects);
        }



        // GET: ProjTables/Details/5
        public async Task<IActionResult> Details(long id, [FromServices] IProjectMeasuresService measures)
        {
            var entity = await (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .Include(p => p.Manager)
                .Include(p => p.ProjTypeNavigation)
                .Include(p => p.ProjStatusNavigation)
                .Include(p => p.Phase)
                .Include(p => p.RiskLevel)
                .Include(p => p.ProjActivities)
                //.Include(p => p.TimeRegistrations)
                //.Include(p => p.ProjectCosts)
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (entity == null)
                return NotFound();

            var vm = _mapper.Map<ProjTableVM>(entity);

            // Ręczne przypisanie nazw (jeśli nie mapujesz automatycznie)
            vm.CustomerName = entity.Cust?.CustName;
            vm.VendorName = entity.Vend?.VendName;
            vm.ManagerName = entity.Manager?.FullName;
            vm.ProjTypeName = entity.ProjTypeNavigation?.TypeName;
            vm.PhaseName = entity.Phase?.Name;
            vm.RiskLevelName = entity.RiskLevel?.Name;

            // Dokumenty sprzedaży projektu z odnośnikami (TSK-029): oferty tylko tej samej spółki, zamówienia po kluczu projektu.
            var quotations = await _context.SalesQuotationTables.InCompany(entity.DataAreaId)
                .Where(q => q.ProjectId == id)
                .Include(q => q.SalesQuotationStatusNavigation)
                .OrderBy(q => q.QuotationDate).ThenBy(q => q.RecId)
                .Select(q => new ProjectDocumentLink("Oferta", "SalesQuotationTables", q.RecId, q.QuotationId ?? "",
                    q.SalesQuotationStatusNavigation == null ? null : q.SalesQuotationStatusNavigation.StatusName, q.QuotationDate, q.CustId != entity.CustId))
                .ToListAsync();
            var orders = await _context.SalesOrders
                .Where(o => o.ProjId == id)
                .Include(o => o.SalesOrderStatusNavigation)
                .OrderBy(o => o.CreatedDate).ThenBy(o => o.RecId)
                .Select(o => new ProjectDocumentLink("Zamówienie", "SalesOrders", o.RecId, o.SalesOrderId,
                    o.SalesOrderStatusNavigation.StatusName, o.CreatedDate, o.CustId != entity.CustId))
                .ToListAsync();

            var history = await _context.ProjectPhaseChanges.AsNoTracking()
                .Where(c => c.DataAreaId == entity.DataAreaId && c.ProjectRecId == entity.RecId)
                .OrderBy(c => c.ChangedDateTime).ThenBy(c => c.RecId).ToListAsync();
            return View(new ProjectCardVM
            {
                DataAreaId = entity.DataAreaId, Project = vm, Quotations = quotations, Orders = orders,
                Measures = await measures.ForProjectAsync(entity.DataAreaId, entity.RecId),
                PhaseCode = entity.PhaseCode,
                ProjectVersion = entity.Version,
                AllowedPhases = ProjectPhaseCodes.AllowedTargets(entity.PhaseCode, entity.PhaseBeforeHold),
                PhaseHistory = history.Select(c => new ProjectPhaseHistoryRow(c.ChangedDateTime, ProjectPhaseCodes.NameOf(c.FromPhase),
                    ProjectPhaseCodes.NameOf(c.ToPhase), c.Reason, c.IsException, c.OpenIssues, c.ChangedByAccount)).ToList(),
                PhaseErrors = HttpContext?.RequestServices != null && TempData["PhaseErrors"] is string e ? e.Split('\n').ToList() : new()
            });
        }

        /// <summary>
        /// TSK-029: zmiana fazy projektu (prawo Project.Maintain). Zamknięcie z otwartymi częściami wymaga dodatkowo prawa
        /// Project.CloseWithException i powodu; serwis sprawdza to ponownie pod blokadą projektu.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Gr8B.Security.RequireOperationRight(Gr8B.Security.OperationRights.ProjectMaintain)]
        public async Task<IActionResult> ChangePhase(long id, string expectedPhase, string targetPhase, string? reason, Guid requestKey, uint? expectedVersion,
            [FromServices] IProjectPhaseService phases, [FromServices] Gr8B.Security.IOperationRightService rights)
        {
            var code = await _company.CodeAsync();
            if (expectedVersion == null || requestKey == Guid.Empty)
            {
                // Formularz bez wersji projektu i klucza żądania nie może bezpiecznie zmienić fazy.
                TempData["PhaseErrors"] = "Formularz zmiany fazy jest niekompletny lub nieaktualny. Odśwież kartę.";
                return RedirectToAction(nameof(Details), new { id, company = code });
            }
            var account = _userContextService.RequireActor().AccountId;
            var exceptionRight = await rights.HasAsync(account, code, Gr8B.Security.OperationRights.ProjectCloseWithException, HttpContext.RequestAborted);
            var result = await phases.ChangeAsync(new ChangeProjectPhaseCommand(code, id, expectedPhase ?? "", targetPhase ?? "", reason,
                requestKey, account, exceptionRight, expectedVersion), HttpContext.RequestAborted);
            if (result.Outcome == PhaseChangeOutcome.NotFound)
                return NotFound();
            if (!result.Success)
                TempData["PhaseErrors"] = string.Join("\n", result.Errors); // PRG: błąd pokazuje karta po przekierowaniu
            return RedirectToAction(nameof(Details), new { id, company = code });
        }


        // GET: ProjTables/Create
        // Akcja do pobierania odbiorców
        public async Task<IActionResult> Create()
        {
            var vm = new ProjTableVM
            {
                CustomerOptions = await (await OwnCustomersAsync())
                    .OrderBy(c => c.CustName)
                    .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustName })
                    .ToListAsync(),

                VendorOptions = await _context.VendTables
                    .OrderBy(v => v.VendName)
                    .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendName })
                    .ToListAsync(),
                /*
                ManagerOptions = await _context.Employees
                    .OrderBy(e => e.FullName)
                    .Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.FullName })
                    .ToListAsync(),
                */
                ProjTypeOptions = await _context.ProjTypes
                    .OrderBy(p => p.TypeName)
                    .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.TypeName })
                    .ToListAsync(),

                PhaseOptions = await _context.ProjectPhases
                    .OrderBy(p => p.Name)
                    .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                    .ToListAsync(),

                RiskLevelOptions = await _context.RiskLevels
                    .OrderBy(r => r.Name)
                    .Select(r => new SelectListItem { Value = r.RecId.ToString(), Text = r.Name })
                    .ToListAsync(),

                ProjStatusOptions = await _context.ProjectStatuses
                    .OrderBy(s => s.Name)
                    .Select(s => new SelectListItem { Value = s.Code.ToString(), Text = s.Name })
                    .ToListAsync(),

                ProjPriorityOptions = await _context.ProjectPrioryties
                    .OrderBy(p => p.Name)
                    .Select(p => new SelectListItem { Value = p.Code.ToString(), Text = p.Name })
                    .ToListAsync(),

                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreateToken = Guid.NewGuid() // jedna operacja utworzenia na otwarty formularz (US-007)
            };

            return View(vm);
        }

        public async Task<IActionResult> GetCustomers(string term)
        {
            var customers = await (await OwnCustomersAsync())
                .Where(c => c.IsActive && (c.CustName.Contains(term) || c.CustAlias.Contains(term)))
                .Select(c => new {
                    recId = c.RecId,
                    name = c.CustName,
                    code = c.CustAlias
                })
                .ToListAsync();

            return Json(customers);
        }

        // Akcja do pobierania dostawców dla danego odbiorcy
        [HttpGet]
        public async Task<IActionResult> GetVendors(long? vendorId, string term)
        {
            var query = _context.VendTables.Where(v => v.RecId != 0);

            if (vendorId.HasValue)
            {
                // Można dodać logikę filtrowania dostawców dla konkretnego klienta
                //query = query.Where(v => v.VendAlias.Any(c => c. == vendorId));
            }

            if (!string.IsNullOrEmpty(term))
            {
                //query = query.Where(v => v.Name.Contains(term) || v.Specialization.Contains(term));
            }

            var vendors = await query
                .Select(v => new {
                    recId = v.RecId,
                    name = v.VendName,
                    specialization = "drukarnia"
                })
                .ToListAsync();

            return Json(vendors);
        }

       
        
        /// <summary>Stały kod rodzaju dokumentu w operacjach tworzenia (US-007).</summary>
        public const string CreateOperationDocumentType = "Project";

        // POST: ProjTables/Create
        // Ponowienie tego samego formularza (ten sam token) zwraca wcześniej utworzony projekt zamiast duplikatu (US-007).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjTableVM model)
        {
            var dataAreaId = await _company.CodeAsync();
            // Konto (tekst) i pracownik (RecId) są odrębne; brak powiązania = odmowa 403, bez wartości zastępczych.
            var actor = _userContextService.RequireActor();
            if (model.CreateToken == Guid.Empty)
            {
                // Formularz bez tokenu (np. otwarty przed wdrożeniem): nowy token, a zapis wymaga świadomego ponowienia.
                ModelState.AddModelError(string.Empty, "Formularz nie ma identyfikatora operacji. Sprawdź dane i zapisz ponownie.");
                ModelState.Remove(nameof(ProjTableVM.CreateToken));
                model.CreateToken = Guid.NewGuid();
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            var operations = new DocumentCreateOperations(_context);
            var requestHash = CreateRequestHash(model);
            // Udana operacja jest rozpoznawana przed walidacją (w tym przed kontrolą nazwy) i przed rezerwacją numeru.
            var completed = await operations.FindAsync(dataAreaId, CreateOperationDocumentType, actor.AccountId, model.CreateToken);
            if (completed != null)
                return await CompletedCreateAsync(completed, requestHash, model);

            await CustomerBelongsToCompanyAsync(model);
            await ParentBelongsToCompanyAsync(model);
            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            // Nazwa projektu jest unikalna w spółce (D02): projekty innej spółki nie blokują nazwy ani nie zdradzają jej istnienia.
            bool nameExists = await (await OwnAsync())
                .AnyAsync(p => p.ProjName == model.ProjName);

            if (nameExists)
            {
                ModelState.AddModelError("ProjName", "Projekt o takiej nazwie już istnieje.");
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            var employeeRecId = await _userContextService.RequireEmployeeRecIdAsync();
            long projectRecId;
            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                // Zajęcie operacji przed numerem: równoległe żądanie z tym samym tokenem czeka tutaj i nie rezerwuje numeru.
                var claim = await operations.TryClaimAsync(dataAreaId, CreateOperationDocumentType, actor.AccountId, model.CreateToken, requestHash);
                if (claim == null)
                {
                    await transaction.RollbackAsync();
                    completed = await operations.FindAsync(dataAreaId, CreateOperationDocumentType, actor.AccountId, model.CreateToken);
                    if (completed != null)
                        return await CompletedCreateAsync(completed, requestHash, model);
                    ModelState.AddModelError(string.Empty, "Nie udało się zapisać projektu. Sprawdź dane i ponów zapis.");
                    await PrepareDropdownsAsync(model);
                    return View(model);
                }

                // Numer nadaje serwer w numeracji spółki; jego unikalność w spółce egzekwuje baza (UQ_ProjTable_Company_ProjId).
                var projId = await _numberSequenceService.GetNextNumberAsync("PRJ", dataAreaId, employeeRecId);

                var entity = _mapper.Map<ProjTable>(model);
                entity.RecId = 0;
                entity.ProjId = projId;
                entity.DataAreaId = dataAreaId;

                entity.CreatedBy = actor.AccountId; // kolumna tekstowa przechowuje konto Identity
                entity.ModifiedBy = entity.CreatedBy;
                entity.CreatedDate = DateTime.UtcNow;
                entity.ModifiedDate = DateTime.UtcNow;

                _context.ProjTables.Add(entity);
                try
                {
                    await _context.SaveChangesAsync();
                    await operations.CompleteAsync(claim.Value, entity.RecId);
                    await transaction.CommitAsync();
                }
                catch (DbUpdateException)
                {
                    // Numer lub klucz obcy odrzucone przez bazę: wycofanie usuwa też zajęcie operacji, bez cichego sukcesu.
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    ModelState.AddModelError(string.Empty, "Nie udało się zapisać projektu. Sprawdź dane i ponów zapis.");
                    await PrepareDropdownsAsync(model);
                    return View(model);
                }
                projectRecId = entity.RecId;
            }

            return RedirectToAction(nameof(Details), new { id = projectRecId });
        }

        /// <summary>
        /// Wynik zatwierdzonej operacji: ta sama treść zwraca odnośnik do tego samego projektu, inna treść to jawny konflikt.
        /// Kontrola członkostwa spółki już się odbyła (filtr), a projekt jest czytany wyłącznie w bieżącej spółce.
        /// </summary>
        private async Task<IActionResult> CompletedCreateAsync(DocumentCreateOperation completed, string requestHash, ProjTableVM model)
        {
            var project = completed.DocumentRecId == null ? null
                : await (await OwnAsync()).AsNoTracking().Where(p => p.RecId == completed.DocumentRecId)
                    .Select(p => new { p.RecId, p.ProjId }).FirstOrDefaultAsync();
            if (project != null && string.Equals(completed.RequestHash, requestHash, StringComparison.Ordinal))
                return RedirectToAction(nameof(Details), new { id = project.RecId });

            ModelState.AddModelError(string.Empty, project == null
                ? "Ta operacja została już zakończona, ale jej projekt nie jest dostępny. Otwórz nowy formularz."
                : $"Ten formularz utworzył już projekt {project.ProjId} z innymi danymi. Otwórz projekt albo nowy formularz.");
            await PrepareDropdownsAsync(model);
            var conflict = View(model);
            conflict.StatusCode = StatusCodes.Status409Conflict;
            return conflict;
        }

        /// <summary>Treść żądania utworzenia (pola zapisywane z formularza, daty bez czasu); kolejność pól jest częścią kontraktu.</summary>
        private static string CreateRequestHash(ProjTableVM m) => DocumentCreateOperations.Hash(
            "v1", m.ProjName, m.Description, m.ProjStatus, m.ProjType, m.ProjGroupId, m.StartDate?.Date, m.EndDate?.Date, m.ManagerId,
            m.CurrencyCode, m.IsActive, m.ProjPriority, m.BudgetAmount, m.ActualAmount, m.Notes, m.CustId, m.VendId, m.PhaseId,
            m.RiskLevelId, m.ProgressPercent, m.ParentProjId);

        [HttpGet]
        public async Task<JsonResult> IsProjNameAvailable(string projName)
        {
            bool exists = await (await OwnAsync()).AnyAsync(p => p.ProjName == projName); // w spółce (D02)
            return Json(!exists); // true = dostępna
        }

        /// <summary>Klienci bieżącej spółki: jedyne źródło list wyboru i walidacji CustId.</summary>
        private async Task<IQueryable<CustTable>> OwnCustomersAsync() => _context.CustTables.InCompany(await _company.CodeAsync());

        /// <summary>Klient wskazany w formularzu musi należeć do bieżącej spółki (baza egzekwuje to złożonym FK).</summary>
        private async Task<bool> CustomerBelongsToCompanyAsync(ProjTableVM model, long? unchangedCustId = null)
        {
            if (!model.CustId.HasValue) return true;
            var error = await MasterDataReferences.CustomerErrorAsync(_context, await _company.CodeAsync(), model.CustId, unchangedCustId);
            if (error == null) return true;
            ModelState.AddModelError(nameof(ProjTableVM.CustId), error);
            return false;
        }

        /// <summary>US-006: projekt nadrzędny istnieje w bieżącej spółce i nie jest samym projektem (baza egzekwuje spółkę złożonym FK).</summary>
        private async Task ParentBelongsToCompanyAsync(ProjTableVM model, long? selfId = null)
        {
            if (!model.ParentProjId.HasValue) return;
            if (model.ParentProjId == selfId)
                ModelState.AddModelError(nameof(ProjTableVM.ParentProjId), "Projekt nie może być swoim projektem nadrzędnym.");
            else if (!await (await OwnAsync()).AnyAsync(p => p.RecId == model.ParentProjId))
                ModelState.AddModelError(nameof(ProjTableVM.ParentProjId), "Projekt nadrzędny nie istnieje w tej spółce.");
        }

        private async Task PrepareDropdownsAsync(ProjTableVM vm)
        {
            var selectedCustomer = vm.CustId;
            vm.CustomerOptions = await (await OwnCustomersAsync())
                .Where(c => c.IsActive || c.RecId == selectedCustomer)
                .Select(c => new SelectListItem { Value = c.RecId.ToString(), Text = c.CustName })
                .ToListAsync();

            vm.VendorOptions = await _context.VendTables
                .Select(v => new SelectListItem { Value = v.RecId.ToString(), Text = v.VendName })
                .ToListAsync();
            /*
            vm.ManagerOptions = await _context.Employees
                .Select(e => new SelectListItem { Value = e.RecId.ToString(), Text = e.FullName })
                .ToListAsync();
            */
            vm.ProjTypeOptions = await _context.ProjTypes
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.TypeName })
                .ToListAsync();

            vm.ProjPriorityOptions = await _context.ProjectPrioryties
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                .ToListAsync();

            vm.ProjStatusOptions = await _context.ProjectStatuses
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                .ToListAsync();

            vm.PhaseOptions = await _context.ProjectPhases
                .Select(p => new SelectListItem { Value = p.RecId.ToString(), Text = p.Name })
                .ToListAsync();

            vm.RiskLevelOptions = await _context.RiskLevels
                .Select(r => new SelectListItem { Value = r.RecId.ToString(), Text = r.Name })
                .ToListAsync();
        }


        // GET: ProjTables/Edit/5
        public async Task<IActionResult> Edit(long id)
        {
            var entity = await (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .Include(p => p.Manager)
                .Include(p => p.ProjTypeNavigation)
                .Include(p => p.ProjPriorityNavigation)
                .Include(p => p.ProjStatusNavigation)
                .Include(p => p.Phase)
                .Include(p => p.RiskLevel)
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (entity == null)
                return NotFound();

            var vm = _mapper.Map<ProjTableVM>(entity);
            await PrepareDropdownsAsync(vm);

            return View(vm);
        }

        // POST: ProjTables/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, ProjTableVM model)
        {
            if (id != model.RecId)
                return NotFound();

            var storedCustId = await (await OwnAsync()).Where(x => x.RecId == id).Select(x => x.CustId).FirstOrDefaultAsync();
            await CustomerBelongsToCompanyAsync(model, storedCustId);
            await ParentBelongsToCompanyAsync(model, id);
            var dataAreaId = await _company.CodeAsync();
            // Faktury robocze projektu muszą zachować klienta projektu (InvoiceSourceIntegrity, egzekwuje też baza).
            var invoiceError = await InvoiceSourceIntegrity.ProjectCustomerChangeErrorAsync(_context, dataAreaId, id, model.CustId);
            if (invoiceError != null) ModelState.AddModelError(nameof(ProjTableVM.CustId), invoiceError);
            if (!ModelState.IsValid)
            {
                await PrepareDropdownsAsync(model);
                return View(model);
            }

            var entity = await (await OwnAsync()).FirstOrDefaultAsync(p => p.RecId == id);
            if (entity == null)
                return NotFound();

            // 🔁 Mapuj tylko edytowalne pola
            // Autor i data utworzenia zostają z załadowanej encji (mapowanie ich nie dotyka).
            var modifiedBy = _userContextService.RequireActor().AccountId;
            _mapper.Map(model, entity);
            entity.ModifiedDate = DateTime.UtcNow;
            entity.ModifiedBy = modifiedBy;
            // US-006: zapis tylko na wersji z formularza; równoległa zmiana daje konflikt zamiast cichego nadpisania.
            _context.Entry(entity).Property(p => p.Version).OriginalValue = model.Version;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                ModelState.AddModelError(string.Empty, "Projekt został zmieniony przez inną osobę po otwarciu formularza. Odśwież stronę i wprowadź zmiany ponownie.");
                await PrepareDropdownsAsync(model);
                var conflict = View(model);
                conflict.StatusCode = StatusCodes.Status409Conflict;
                return conflict;
            }
            catch (DbUpdateException ex) when (InvoiceSourceIntegrity.IsViolation(ex))
            {
                // Faktura powstała równolegle po sprawdzeniu: baza odmawia zmiany klienta projektu.
                _context.ChangeTracker.Clear();
                ModelState.AddModelError(nameof(ProjTableVM.CustId), await InvoiceSourceIntegrity.ProjectCustomerChangeErrorAsync(_context, dataAreaId, id, model.CustId)
                    ?? InvoiceSourceIntegrity.ChangedSourceMessage);
                await PrepareDropdownsAsync(model);
                return View(model);
            }
            return RedirectToAction(nameof(Index));
        }


        // GET: ProjTables/Delete/5
        public async Task<IActionResult> Delete(long id)
        {
            var project = await (await OwnAsync())
                .Include(p => p.Cust)
                .Include(p => p.Vend)
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (project == null)
                return NotFound();
            project.ProjStatusNavigation = _context.ProjectStatuses.FirstOrDefault(o=>o.RecId == project.ProjStatus);
            return View(_mapper.Map<ProjTableVM>(project));
        }

     

        // POST: ProjTables/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var project = await (await OwnAsync())
                .Include(p => p.SalesOrders)// jeśli istnieje analogiczna relacja
                .FirstOrDefaultAsync(p => p.RecId == id);

            if (project == null)
                return NotFound();

            // ❗ Walidacja relacji
            if (project.SalesOrders.Any())
            {
                TempData["DeleteError"] = "Nie można usunąć projektu, ponieważ powiązane są z nim zamówienia sprzedaży.";
                return RedirectToAction(nameof(Delete), new { id });
            }
            // Dziennik zmian faz jest utrwaloną historią (TSK-029): projektu z historią nie usuwa się ani nie kasuje dziennika.
            if (await _context.ProjectPhaseChanges.AnyAsync(c => c.DataAreaId == project.DataAreaId && c.ProjectRecId == project.RecId))
            {
                TempData["DeleteError"] = "Nie można usunąć projektu, ponieważ ma historię zmian faz. Anuluj lub zamknij projekt zamiast go usuwać.";
                return RedirectToAction(nameof(Delete), new { id });
            }
            /*
            if (project.PurchaseOrders.Any())
            {
                TempData["DeleteError"] = "Nie można usunąć projektu, ponieważ powiązane są z nim zamówienia zakupu.";
                return RedirectToAction(nameof(Delete), new { id });
            }*/

            _context.ProjTables.Remove(project);
            await _context.SaveChangesAsync();

            TempData["DeleteSuccess"] = "Projekt został pomyślnie usunięty.";
            return RedirectToAction(nameof(Index));
        }


        private bool ProjTableExists(long id)
        {
            return _context.ProjTables.Any(e => e.RecId == id);
        }
    }
}
