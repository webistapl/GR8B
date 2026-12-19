using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record ProjectDraft(string? Name, long? ManagerId, DateTime? StartDate, DateTime? EndDate, long? PriorityId = null);

/// <summary>Polecenie OP-02. Dokładnie jedno z <see cref="ExistingProjectId"/> i <see cref="NewProject"/> musi być podane.</summary>
public sealed record ConfirmOrderCommand(
    string DataAreaId, long OrderId, uint Version, Guid RequestKey, DateOnly ConfirmationDate, string? Notes,
    long? ExistingProjectId, ProjectDraft? NewProject, long EmployeeId, string Account);

public enum ConfirmOutcome { Confirmed, Repeated, Invalid, Conflict, NotFound, Blocked }

public sealed record ConfirmOrderResult(ConfirmOutcome Outcome, long? ConfirmationId, long? ProjectId, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is ConfirmOutcome.Confirmed or ConfirmOutcome.Repeated;
}

public interface ISalesOrderConfirmationService
{
    Task<ConfirmOrderResult> ConfirmAsync(ConfirmOrderCommand command, CancellationToken ct = default);
}

/// <summary>
/// OP-02: atomowe potwierdzenie zamówienia z projektem. W jednej transakcji powstają (opcjonalnie) projekt z numerem,
/// powiązanie zamówienia z projektem, zmiana stanu i dziennik potwierdzenia z migawką pozycji. Wszystkie walidacje
/// działają na serwerze; błąd nie zostawia projektu ani wpisu dziennika. Ponowienie z tym samym kluczem zwraca poprzedni wynik.
/// </summary>
public sealed class SalesOrderConfirmationService : ISalesOrderConfirmationService
{
    public const string ConfirmedStatusCode = OrderStatusCodes.Confirmed;
    public const int CancelledLineStatus = 7;

    private readonly AppDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly IFinanceProfileGate _gate;
    private readonly IOrderExecutionReader _execution;

    public SalesOrderConfirmationService(AppDbContext db, INumberSequenceService numbers, IFinanceProfileGate gate, IOrderExecutionReader? execution = null)
    {
        _execution = execution ?? new NoExecutionReader();
        _db = db;
        _numbers = numbers;
        _gate = gate;
    }

    public static decimal LineTotal(decimal qty, decimal price, decimal discountPercentage)
        => decimal.Round(qty * price * (1 - discountPercentage / 100m), 2, MidpointRounding.AwayFromZero);

    private static ConfirmOrderResult Fail(ConfirmOutcome outcome, params string[] errors)
        => new(outcome, null, null, errors);

    public async Task<ConfirmOrderResult> ConfirmAsync(ConfirmOrderCommand cmd, CancellationToken ct = default)
    {
        var result = await ConfirmCoreAsync(cmd, ct);
        if (result.Success || result.Outcome == ConfirmOutcome.NotFound)
            return result;
        // Równoległe powtórzenie tego samego żądania: sesja, która zaczęła walidację przed zatwierdzeniem zwycięzcy, widzi już
        // jego skutki (np. zajętą nazwę projektu albo potwierdzony stan) i odrzuciłaby żądanie. Wynik zwycięzcy z tym samym
        // kluczem jest właściwą odpowiedzią (OP02-E), więc sprawdzamy klucz ponownie, zanim zgłosimy błąd.
        _db.ChangeTracker.Clear();
        var winner = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
        return winner != null ? new(ConfirmOutcome.Repeated, winner.RecId, winner.ProjectRecId, Array.Empty<string>()) : result;
    }

    /// <summary>
    /// TSK-017 (proces 5.2): pierwsze skuteczne potwierdzenie zamówienia pochodzącego z oferty szansy zamyka otwartą szansę
    /// jako wygraną, w tej samej transakcji. Kolejne zamówienia i ponowne potwierdzenia nie zmieniają wyniku; szansa
    /// zamknięta wcześniej jako przegrana lub anulowana nie jest otwierana ponownie.
    /// </summary>
    private async Task MarkOpportunitiesWonAsync(ConfirmOrderCommand cmd, long orderRecId, DateTime now, CancellationToken ct)
    {
        var ids = await _db.SalesQuotationTables.InCompany(cmd.DataAreaId)
            .Where(q => q.SalesOrderId == orderRecId && q.OpportunityId != null)
            .Select(q => q.OpportunityId!.Value).Distinct().OrderBy(id => id).ToListAsync(ct);
        foreach (var id in ids)
        {
            // Blokada wiersza szansy: równoległe zamknięcie ręczne lub druga wygrana czekają i widzą wynik końcowy.
            await OpportunityLocks.LockAsync(_db, cmd.DataAreaId, id, ct);
            var opportunity = await _db.CrmOpportunityTables.InCompany(cmd.DataAreaId).SingleAsync(o => o.RecId == id, ct);
            await _db.Entry(opportunity).ReloadAsync(ct);
            if (opportunity.Outcome != OpportunityOutcome.Open) continue;
            opportunity.Outcome = OpportunityOutcome.Won;
            opportunity.ClosedDate = cmd.ConfirmationDate;
            opportunity.ClosedBy = cmd.EmployeeId;
            opportunity.WonSalesOrderRecId = orderRecId;
            opportunity.ModifiedDateTime = now;
            opportunity.ModifiedBy = cmd.EmployeeId;
        }
    }

    private async Task<ConfirmOrderResult> ConfirmCoreAsync(ConfirmOrderCommand cmd, CancellationToken ct)
    {
        var order = await _db.SalesOrders.InCompany(cmd.DataAreaId).SingleOrDefaultAsync(o => o.RecId == cmd.OrderId, ct);
        if (order == null)
            return Fail(ConfirmOutcome.NotFound, "Zamówienie nie istnieje w tej spółce.");

        var repeated = await FindByKeyAsync(order.RecId, cmd.RequestKey, ct);
        if (repeated != null)
            return new(ConfirmOutcome.Repeated, repeated.RecId, repeated.ProjectRecId, Array.Empty<string>());

        var confirmed = await _db.SalesOrderStatuses.AsNoTracking()
            .Where(s => s.StatusCode == OrderStatusCodes.Confirmed && s.IsActive).Select(s => (long?)s.RecId).FirstOrDefaultAsync(ct);
        if (confirmed == null)
            return Fail(ConfirmOutcome.Invalid, $"Brak aktywnego stanu zamówienia {ConfirmedStatusCode} w słowniku.");
        if (order.SalesOrderStatus == confirmed)
            return Fail(ConfirmOutcome.Conflict, "Zamówienie jest już potwierdzone. Zmiana warunków wymaga otwarcia nowej wersji.");
        var fromStatus = order.SalesOrderStatus;
        var isDraft = await _db.SalesOrderStatuses.AnyAsync(s => s.RecId == fromStatus && s.IsDefault, ct);
        var isRevision = await _db.SalesOrderStatuses.AnyAsync(s => s.RecId == fromStatus && s.StatusCode == OrderStatusCodes.Revision, ct);
        var last = await _db.SalesOrderConfirmations.AsNoTracking().Where(c => c.SalesOrderRecId == order.RecId)
            .OrderByDescending(c => c.VersionNo).FirstOrDefaultAsync(ct);
        if (!isDraft && !isRevision)
            return Fail(ConfirmOutcome.Invalid, "Potwierdzić można tylko zamówienie robocze albo otwarte do zmiany warunków.");
        if (isRevision != (last != null))
            return Fail(ConfirmOutcome.Invalid, "Stan zamówienia jest niespójny z dziennikiem potwierdzeń.");

        var gate = await _gate.RejectionAsync(cmd.DataAreaId, ct);
        if (gate != null)
            return Fail(ConfirmOutcome.Blocked, gate);

        if (order.Version != cmd.Version)
            return Fail(ConfirmOutcome.Conflict, "Zamówienie zostało zmienione po otwarciu formularza. Odśwież stronę i sprawdź podsumowanie.");

        var errors = new List<string>();
        var customerError = await MasterDataReferences.CustomerErrorAsync(_db, cmd.DataAreaId, order.CustId, ct: ct);
        if (customerError != null) errors.Add(customerError);
        if (order.CurrencyCode == null || !await _db.CurrencyTables.AnyAsync(c => c.RecId == order.CurrencyCode, ct))
            errors.Add("Zamówienie wymaga waluty.");

        var lines = await _db.SalesOrderLines.AsNoTracking()
            .Where(l => l.SalesOrderId == order.RecId && l.SalesLineStatus != CancelledLineStatus)
            .OrderBy(l => l.LineNumber).ToListAsync(ct);
        var items = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => lines.Select(l => l.ItemId).Contains(i.RecId))
            .Select(i => new { i.RecId, i.ItemId, i.ItemName, i.IsActive }).ToDictionaryAsync(i => i.RecId, ct);
        var unitIds = lines.Where(l => l.UnitId != null).Select(l => l.UnitId!.Value).Distinct().ToList();
        var units = await _db.UnitTables.AsNoTracking().Where(u => unitIds.Contains(u.RecId)).ToDictionaryAsync(u => u.RecId, ct);
        if (lines.Count == 0)
            errors.Add("Zamówienie wymaga co najmniej jednej aktywnej pozycji.");
        foreach (var l in lines)
        {
            var label = $"Pozycja {l.LineNumber}: ";
            if (!items.TryGetValue(l.ItemId, out var item) || !item.IsActive) errors.Add(label + "towar nie istnieje lub jest nieaktywny.");
            if (l.UnitId == null || !units.TryGetValue(l.UnitId.Value, out var unit) || !unit.IsActive) errors.Add(label + "wymaga aktywnej jednostki.");
            if (l.Qty <= 0) errors.Add(label + "ilość musi być dodatnia.");
            if (l.SalesPrice < 0) errors.Add(label + "cena nie może być ujemna.");
            if (l.DiscountPercentage is < 0 or > 100) errors.Add(label + "rabat procentowy musi mieścić się w 0–100.");
            else if (l.TotalLineAmount != LineTotal(l.Qty, l.SalesPrice, l.DiscountPercentage))
                errors.Add(label + "kwota nie zgadza się z ilością, ceną i rabatem. Zapisz pozycję ponownie.");
        }

        if (isRevision)
            await ValidateRevisionAsync(order, last!, lines, errors, ct);
        else
            await ValidateProjectChoiceAsync(cmd, order, errors, ct);
        var invoiceError = await InvoiceSourceIntegrity.ConfirmationErrorAsync(_db, cmd.DataAreaId, order.RecId,
            isRevision ? last!.ProjectRecId : cmd.ExistingProjectId, ct);
        if (invoiceError != null) errors.Add(invoiceError);
        if (errors.Count > 0)
            return new(ConfirmOutcome.Invalid, null, null, errors);

        // Numer projektu jest rezerwowany dopiero po walidacji; luki w numeracji są dopuszczalne (kontrakt numeracji).
        string? newProjectNumber = null;
        if (!isRevision && cmd.NewProject != null)
        {
            try
            {
                newProjectNumber = await _numbers.GetNextNumberAsync("PRJ", cmd.DataAreaId, cmd.EmployeeId, ct);
            }
            catch (NumberSequenceException ex)
            {
                return Fail(ConfirmOutcome.Invalid, ex.Message);
            }
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            long projectId;
            var created = !isRevision && cmd.NewProject != null;
            if (isRevision)
                projectId = last!.ProjectRecId;
            else if (created)
            {
                var draft = cmd.NewProject!;
                var project = new ProjTable
                {
                    DataAreaId = cmd.DataAreaId, ProjId = newProjectNumber!, ProjName = draft.Name!.Trim(), CustId = order.CustId,
                    ManagerId = draft.ManagerId ?? order.SalesRepId, ProjPriority = draft.PriorityId, StartDate = draft.StartDate, EndDate = draft.EndDate,
                    CurrencyCode = order.CurrencyCode, IsActive = true, CreatedBy = cmd.Account, ModifiedBy = cmd.Account,
                    CreatedDate = DateTime.UtcNow, ModifiedDate = DateTime.UtcNow
                };
                _db.ProjTables.Add(project);
                await _db.SaveChangesAsync(ct);
                projectId = project.RecId;
            }
            else
            {
                projectId = cmd.ExistingProjectId!.Value;
                // Blokada projektu do odczytu wyklucza równoległe zamknięcie/wstrzymanie między walidacją a zapisem (TSK-029).
                await ProjectPhaseService.LockProjectForShareAsync(_db, projectId, ct);
                var phase = await _db.ProjTables.AsNoTracking().Where(p => p.RecId == projectId).Select(p => p.PhaseCode).SingleAsync(ct);
                if (!ProjectPhaseCodes.AcceptsNewOrders(phase))
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    _db.ChangeTracker.Clear();
                    return Fail(ConfirmOutcome.Conflict, $"Projekt przeszedł w międzyczasie do fazy „{ProjectPhaseCodes.NameOf(phase)}” i nie przyjmuje nowych zamówień.");
                }
            }

            var now = DateTime.UtcNow;
            var total = lines.Sum(l => l.TotalLineAmount ?? 0m);
            var confirmation = new SalesOrderConfirmation
            {
                DataAreaId = cmd.DataAreaId, SalesOrderRecId = order.RecId, VersionNo = (last?.VersionNo ?? 0) + 1, RequestKey = cmd.RequestKey,
                ConfirmationDate = cmd.ConfirmationDate, ConfirmedDateTime = now, ConfirmedByEmployeeId = cmd.EmployeeId,
                ConfirmedByAccount = cmd.Account, ProjectRecId = projectId, ProjectCreated = created, CustId = order.CustId!.Value,
                CurrencyCode = order.CurrencyCode!.Value, TotalAmount = total, SalesOrderNumber = order.SalesOrderId,
                Notes = string.IsNullOrWhiteSpace(cmd.Notes) ? null : cmd.Notes.Trim(),
                Lines = lines.Select(l => new SalesOrderConfirmationLine
                {
                    SalesOrderLineRecId = l.RecId, LineNumber = l.LineNumber, ItemId = l.ItemId,
                    ItemCode = items[l.ItemId].ItemId, ItemName = items[l.ItemId].ItemName, UnitId = l.UnitId!.Value,
                    UnitCode = units[l.UnitId.Value].UnitId, Qty = l.Qty, SalesPrice = l.SalesPrice,
                    DiscountPercentage = l.DiscountPercentage, DiscountAmount = l.DiscountAmount, TotalLineAmount = l.TotalLineAmount ?? 0m
                }).ToList()
            };
            _db.SalesOrderConfirmations.Add(confirmation);
            _db.SalesOrderStatusChanges.Add(new SalesOrderStatusChange
            {
                DataAreaId = cmd.DataAreaId, SalesOrderRecId = order.RecId, Action = isRevision ? "Reconfirm" : "Confirm",
                FromStatus = fromStatus, ToStatus = confirmed.Value, Reason = string.IsNullOrWhiteSpace(cmd.Notes) ? null : cmd.Notes.Trim(),
                ActorAccount = cmd.Account, ActorEmployeeId = cmd.EmployeeId, ChangedDateTime = now
            });

            // Wersja z formularza jest wartością oryginalną: równoległa zmiana lub potwierdzenie kończy się konfliktem.
            _db.Entry(order).Property(o => o.Version).OriginalValue = cmd.Version;
            order.ProjId = projectId;
            order.SalesOrderStatus = confirmed.Value;
            order.TotalAmount = total;
            if (!isRevision)
                await MarkOpportunitiesWonAsync(cmd, order.RecId, now, ct);
            order.ModifiedDateTime = now;
            order.ModifiedBy = cmd.EmployeeId;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(ConfirmOutcome.Confirmed, confirmation.RecId, projectId, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (InvoiceSourceIntegrity.IsViolation(ex))
        {
            // Potwierdzenie nadaje projekt zamówieniu; faktura robocza bez tego projektu (np. dodana równolegle po walidacji)
            // zostałaby rozspójniona. Komunikat wymienia faktury do ręcznego rozwiązania.
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(ConfirmOutcome.Invalid, await InvoiceSourceIntegrity.ConfirmationErrorAsync(_db, cmd.DataAreaId, cmd.OrderId, null, ct)
                ?? InvoiceSourceIntegrity.ChangedSourceMessage);
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || ex is DbUpdateException { InnerException: PostgresException { SqlState: "23505" } })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            // Równoległe powtórzenie z tym samym kluczem: zwracamy wynik zwycięzcy, bez drugiego wpisu.
            var winner = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
            if (winner != null)
                return new(ConfirmOutcome.Repeated, winner.RecId, winner.ProjectRecId, Array.Empty<string>());
            return Fail(ConfirmOutcome.Conflict, "Zamówienie zostało zmienione lub potwierdzone przez inną osobę. Odśwież stronę i sprawdź je ponownie.");
        }
    }

    /// <summary>
    /// Nowa wersja potwierdzenia: ten sam klient i projekt co w poprzedniej wersji, a ilości nie spadają poniżej
    /// zaakceptowanego wykonania i anulowanej reszty. Pozycja z wykonaniem nie może zostać anulowana.
    /// </summary>
    private async Task ValidateRevisionAsync(SalesOrder order, SalesOrderConfirmation last, List<SalesOrderLine> activeLines, List<string> errors, CancellationToken ct)
    {
        if (order.CustId != last.CustId) errors.Add("Nie można zmienić klienta potwierdzonego zamówienia.");
        if (order.ProjId != last.ProjectRecId) errors.Add("Nie można zmienić projektu potwierdzonego zamówienia.");
        var all = await _db.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == order.RecId).ToListAsync(ct);
        var accepted = await _execution.AcceptedQtyAsync(all.Select(l => l.RecId).ToList(), ct);
        if (order.CurrencyCode != last.CurrencyCode && accepted.Values.Any(q => q > 0))
            errors.Add("Nie można zmienić waluty zamówienia, które ma zaakceptowane wykonanie.");
        foreach (var l in all)
        {
            var done = accepted.GetValueOrDefault(l.RecId);
            if (l.SalesLineStatus == CancelledLineStatus)
            {
                if (done > 0) errors.Add($"Pozycja {l.LineNumber}: nie można anulować pozycji z zaakceptowanym wykonaniem ({done:0.####}).");
            }
            else if (l.Qty < done + l.QtyCancelled)
                errors.Add($"Pozycja {l.LineNumber}: ilość {l.Qty:0.####} jest mniejsza niż wykonanie {done:0.####} i anulowana reszta {l.QtyCancelled:0.####}.");
        }
    }

    private Task<SalesOrderConfirmation?> FindByKeyAsync(long orderId, Guid key, CancellationToken ct)
        => _db.SalesOrderConfirmations.AsNoTracking().FirstOrDefaultAsync(c => c.SalesOrderRecId == orderId && c.RequestKey == key, ct)!;

    private async Task ValidateProjectChoiceAsync(ConfirmOrderCommand cmd, SalesOrder order, List<string> errors, CancellationToken ct)
    {
        if ((cmd.ExistingProjectId == null) == (cmd.NewProject == null))
        {
            errors.Add("Wybierz istniejący projekt albo utwórz nowy (dokładnie jedno).");
            return;
        }
        if (cmd.ExistingProjectId != null)
        {
            var project = await _db.ProjTables.AsNoTracking().InCompany(cmd.DataAreaId)
                .Where(p => p.RecId == cmd.ExistingProjectId).Select(p => new { p.CustId, p.IsActive, p.PhaseCode }).FirstOrDefaultAsync(ct);
            if (project == null) errors.Add("Wybrany projekt nie istnieje w tej spółce.");
            else if (project.CustId != order.CustId) errors.Add("Projekt należy do innego klienta niż zamówienie.");
            else if (!project.IsActive) errors.Add("Wybrany projekt jest nieaktywny i nie przyjmuje nowych zamówień.");
            else if (!ProjectPhaseCodes.AcceptsNewOrders(project.PhaseCode))
                errors.Add($"Projekt w fazie „{ProjectPhaseCodes.NameOf(project.PhaseCode)}” nie przyjmuje nowych zamówień.");
            return;
        }
        var draft = cmd.NewProject!;
        if (string.IsNullOrWhiteSpace(draft.Name)) errors.Add("Nowy projekt wymaga nazwy.");
        else if (draft.Name.Trim().Length > 100) errors.Add("Nazwa projektu może mieć najwyżej 100 znaków.");
        else if (await _db.ProjTables.InCompany(cmd.DataAreaId).AnyAsync(p => p.ProjName == draft.Name.Trim(), ct))
            errors.Add("Projekt o takiej nazwie już istnieje w tej spółce.");
        if (draft.StartDate != null && draft.EndDate != null && draft.EndDate < draft.StartDate)
            errors.Add("Data zakończenia projektu nie może poprzedzać daty rozpoczęcia.");
        if (draft.PriorityId == null || !await _db.ProjectPrioryties.AnyAsync(p => p.RecId == draft.PriorityId && p.IsActive, ct))
            errors.Add("Nowy projekt wymaga aktywnego priorytetu ze słownika.");
        if (draft.ManagerId != null && !await _db.Employees.AnyAsync(e => e.RecId == draft.ManagerId, ct))
            errors.Add("Wskazany kierownik projektu nie istnieje.");
    }
}
