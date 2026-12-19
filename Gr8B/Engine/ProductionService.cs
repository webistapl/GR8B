using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record TemplateOperationInput(int OperationNo, string Name, decimal PlannedHours);
public sealed record TemplateComponentInput(long ItemId, decimal Qty);
public sealed record SaveTemplateCommand(string DataAreaId, long ItemId, string Name, decimal BaseQty,
    IReadOnlyList<TemplateOperationInput> Operations, IReadOnlyList<TemplateComponentInput> Components, string Account);

public sealed record CreateProductionCommand(
    string DataAreaId, Guid RequestKey, long ProjectId, long ItemId, decimal Qty, long? SalesOrderLineId, long? TemplateId,
    DateOnly PlannedStart, DateOnly PlannedEnd, long ResponsibleEmployeeId,
    IReadOnlyList<TemplateOperationInput> ManualOperations, IReadOnlyList<TemplateComponentInput> ManualComponents, long EmployeeId, string Account);

public sealed record ProductionActionCommand(string DataAreaId, long OrderId, uint Version, string? Reason, long EmployeeId, string Account);

public sealed record ProductionResult(WorkOrderOutcome Outcome, long? Id, string? Number, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is WorkOrderOutcome.Ok or WorkOrderOutcome.Repeated;
}

/// <summary>Zapotrzebowanie na komponent w projekcie (suma planów niezanulowanych zleceń): ilości z planu, nie z ilości sprzedaży.</summary>
public sealed record ComponentDemandRow(long ItemId, string ItemCode, long UnitId, decimal Required);

public enum ProductionAction { Plan, Release, Complete, Close, Cancel }

/// <summary>
/// Postęp wykonania zlecenia produkcyjnego: anulowanie nie pominie zgłoszonego wykonania (niewycofane zgłoszenie operacji
/// albo zgłoszenie wyniku niezałatwione odmownie i nieodwrócone, albo nierozstrzygnięta lub zaakceptowana karta pracy operacji).
/// </summary>
public interface IProductionProgressReader
{
    Task<bool> HasExecutionAsync(long productionOrderId, CancellationToken ct = default);
}

public sealed class NoProductionProgressReader : IProductionProgressReader
{
    public Task<bool> HasExecutionAsync(long productionOrderId, CancellationToken ct = default) => Task.FromResult(false);
}

public sealed class DbProductionProgressReader : IProductionProgressReader
{
    private readonly AppDbContext _db;
    public DbProductionProgressReader(AppDbContext db) => _db = db;

    public async Task<bool> HasExecutionAsync(long productionOrderId, CancellationToken ct = default)
        => await _db.ProductionOperationReports.AsNoTracking().AnyAsync(r => r.ProductionOrderRecId == productionOrderId
               && !_db.ProductionReportReversals.Any(v => v.OperationReportRecId == r.RecId), ct)
           || await _db.ProductionOutputReports.AsNoTracking().AnyAsync(r => r.ProductionOrderRecId == productionOrderId && r.Status != ProductionReportStatuses.Rejected
               && !_db.ProductionReportReversals.Any(v => v.OutputReportRecId == r.RecId), ct)
           // OP11-B: karta zlecenia pracy powiązanego z operacją jest wykonaniem tej operacji, dopóki nie zostanie wycofana
           // albo odwrócona (robocza, przekazana i odrzucona są nierozstrzygnięte, zaakceptowana jest wykonaniem).
           || await _db.WorkExecutionCards.AsNoTracking().AnyAsync(c => c.Status != WorkExecutionStatuses.Withdrawn
               && _db.WorkOrders.Any(w => w.RecId == c.WorkOrderRecId && w.ProductionOrderRecId == productionOrderId)
               && !_db.WorkExecutionReversals.Any(v => v.CardRecId == c.RecId), ct);
}

public static class ProductionRules
{
    /// <summary>Wykonanie (US-025) przyjmuje tylko zlecenie zwolnione albo rozpoczęte.</summary>
    public static bool AcceptsExecution(string status) => status is ProductionStatuses.Released or ProductionStatuses.Started;
}

public interface IProductionService
{
    Task<ProductionResult> SaveTemplateAsync(SaveTemplateCommand command, CancellationToken ct = default);
    Task<ProductionResult> CreateAsync(CreateProductionCommand command, CancellationToken ct = default);
    Task<ProductionResult> TransitionAsync(ProductionAction action, ProductionActionCommand command, CancellationToken ct = default);

    /// <summary>Bramka dla wykonania: zlecenie musi należeć do spółki i być zwolnione.</summary>
    Task<ProductionResult> EnsureAcceptsExecutionAsync(string dataAreaId, long productionOrderId, CancellationToken ct = default);
    Task<IReadOnlyList<ComponentDemandRow>> ComponentDemandAsync(string dataAreaId, long projectId, CancellationToken ct = default);
}

public sealed class ProductionService : IProductionService
{
    public const string NumberCode = "PRD";

    private readonly AppDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly IProductionProgressReader _progress;

    public ProductionService(AppDbContext db, INumberSequenceService numbers, IProductionProgressReader? progress = null)
    {
        _db = db;
        _numbers = numbers;
        _progress = progress ?? new DbProductionProgressReader(db);
    }

    private static ProductionResult Fail(WorkOrderOutcome outcome, params string[] errors) => new(outcome, null, null, errors);
    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
    private static bool FourDecimals(decimal v) => decimal.Round(v, 4) == v;

    public async Task<ProductionResult> SaveTemplateAsync(SaveTemplateCommand cmd, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (Clean(cmd.Name) == null) errors.Add("Podaj nazwę wzorca.");
        if (cmd.BaseQty <= 0 || !FourDecimals(cmd.BaseQty)) errors.Add("Ilość bazowa musi być dodatnia (najwyżej 4 miejsca po przecinku).");
        if (!await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(i => i.RecId == cmd.ItemId, ct)) errors.Add("Wyrób nie istnieje.");
        if (cmd.Operations.Count == 0) errors.Add("Wzorzec wymaga co najmniej jednej operacji.");
        ValidateOperations(cmd.Operations, errors);
        var compIds = cmd.Components.Select(c => c.ItemId).Distinct().ToList();
        var found = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => compIds.Contains(i.RecId)).Select(i => new { i.RecId, i.UnitId }).ToDictionaryAsync(i => i.RecId, ct);
        foreach (var c in cmd.Components)
        {
            if (!found.ContainsKey(c.ItemId)) errors.Add($"Komponent {c.ItemId} nie istnieje.");
            if (c.Qty <= 0 || !FourDecimals(c.Qty)) errors.Add("Ilość komponentu musi być dodatnia (najwyżej 4 miejsca po przecinku).");
        }
        if (errors.Count > 0) return new(WorkOrderOutcome.Invalid, null, null, errors.Distinct().ToList());

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var last = await _db.ProductionTemplates.Where(t => t.DataAreaId == cmd.DataAreaId && t.ItemId == cmd.ItemId).MaxAsync(t => (int?)t.VersionNo, ct) ?? 0;
            foreach (var old in await _db.ProductionTemplates.Where(t => t.DataAreaId == cmd.DataAreaId && t.ItemId == cmd.ItemId && t.IsActive).ToListAsync(ct))
                old.IsActive = false;   // poprzednie wersje zostają, ale nowe zlecenia kopiują aktualną
            var template = new ProductionTemplate
            {
                DataAreaId = cmd.DataAreaId, ItemId = cmd.ItemId, VersionNo = last + 1, Name = cmd.Name.Trim(), BaseQty = cmd.BaseQty, IsActive = true,
                CreatedDateTime = DateTime.UtcNow, CreatedByAccount = cmd.Account,
                Operations = cmd.Operations.Select(o => new ProductionTemplateOperation { OperationNo = o.OperationNo, Name = o.Name.Trim(), PlannedHours = o.PlannedHours }).ToList(),
                Components = cmd.Components.Select((c, i) => new ProductionTemplateComponent { LineNo = i + 1, ItemId = c.ItemId, UnitId = found[c.ItemId].UnitId, Qty = c.Qty }).ToList()
            };
            _db.ProductionTemplates.Add(template);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, template.RecId, $"v{template.VersionNo}", Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Wzorzec został zapisany równolegle. Ponów operację.");
        }
    }

    private static void ValidateOperations(IReadOnlyList<TemplateOperationInput> ops, List<string> errors)
    {
        foreach (var o in ops)
        {
            if (o.OperationNo <= 0) errors.Add("Numer operacji musi być dodatni.");
            if (Clean(o.Name) == null) errors.Add($"Operacja {o.OperationNo}: podaj nazwę.");
            if (o.PlannedHours < 0 || decimal.Round(o.PlannedHours, 2) != o.PlannedHours) errors.Add($"Operacja {o.OperationNo}: godziny muszą być nieujemne (najwyżej 2 miejsca).");
        }
        foreach (var d in ops.GroupBy(o => o.OperationNo).Where(g => g.Count() > 1)) errors.Add($"Numer operacji {d.Key} występuje więcej niż raz.");
    }

    public async Task<ProductionResult> CreateAsync(CreateProductionCommand cmd, CancellationToken ct = default)
    {
        if (cmd.RequestKey == Guid.Empty)
            return Fail(WorkOrderOutcome.Invalid, "Brak klucza operacji.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // Ustal wynik dla klucza przed walidacją i pobraniem numeru, także przy równoległych ponowieniach.
        var requestLock = $"ProductionOrder/Create/{cmd.DataAreaId}/{cmd.RequestKey:D}";
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({requestLock}, 0))", ct);
        var again = await FindCreatedAsync(cmd, ct);
        if (again != null)
            return CheckRepeat(again, cmd);

        var errors = new List<string>();
        var project = await _db.ProjTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(p => p.RecId == cmd.ProjectId).Select(p => new { p.IsActive }).FirstOrDefaultAsync(ct);
        if (project == null) errors.Add("Projekt nie istnieje w tej spółce.");
        else if (!project.IsActive) errors.Add("Projekt jest nieaktywny.");
        var item = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => i.RecId == cmd.ItemId).Select(i => new { i.UnitId }).FirstOrDefaultAsync(ct);
        if (item == null) errors.Add("Wyrób nie istnieje.");
        if (cmd.Qty <= 0 || !FourDecimals(cmd.Qty)) errors.Add("Ilość musi być dodatnia (najwyżej 4 miejsca po przecinku).");
        if (cmd.PlannedEnd < cmd.PlannedStart) errors.Add("Termin zakończenia jest wcześniejszy niż rozpoczęcia.");
        if (!await _db.Employees.AsNoTracking().AnyAsync(e => e.RecId == cmd.ResponsibleEmployeeId, ct)) errors.Add("Odpowiedzialny nie istnieje.");

        ProductionTemplate? template = null;
        if (cmd.TemplateId != null)
        {
            template = await _db.ProductionTemplates.AsNoTracking().Include(t => t.Operations).Include(t => t.Components)
                .FirstOrDefaultAsync(t => t.DataAreaId == cmd.DataAreaId && t.RecId == cmd.TemplateId, ct);
            if (template == null) errors.Add("Wzorzec nie istnieje w tej spółce.");
            else if (template.ItemId != cmd.ItemId) errors.Add("Wzorzec dotyczy innego wyrobu.");
            else if (cmd.ManualOperations.Count > 0 || cmd.ManualComponents.Count > 0) errors.Add("Wybierz wzorzec albo wpisz plan ręcznie, nie jedno i drugie.");
        }
        var operations = new List<ProductionOrderOperation>();
        var components = new List<ProductionOrderComponent>();
        if (template != null && errors.Count == 0)
        {
            // Kopia planu: skalowanie do ilości zlecenia; dalsze zmiany wzorca nie dotyczą tego zlecenia.
            var factor = cmd.Qty / template.BaseQty;
            operations = template.Operations.OrderBy(o => o.OperationNo).Select(o => new ProductionOrderOperation
                { OperationNo = o.OperationNo, Name = o.Name, PlannedHours = decimal.Round(o.PlannedHours * factor, 2, MidpointRounding.AwayFromZero) }).ToList();
            components = template.Components.OrderBy(c => c.LineNo).Select(c => new ProductionOrderComponent
                { LineNo = c.LineNo, ItemId = c.ItemId, UnitId = c.UnitId, QtyRequired = decimal.Round(c.Qty * factor, 4, MidpointRounding.AwayFromZero) }).ToList();
            foreach (var c in components.Where(c => c.QtyRequired <= 0)) errors.Add($"Komponent {c.LineNo}: wyliczona ilość po przeskalowaniu jest zerowa. Zwiększ ilość zlecenia.");
        }
        else if (template == null && cmd.TemplateId == null)
        {
            ValidateOperations(cmd.ManualOperations, errors);
            var ids = cmd.ManualComponents.Select(c => c.ItemId).Distinct().ToList();
            var found = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => ids.Contains(i.RecId)).Select(i => new { i.RecId, i.UnitId }).ToDictionaryAsync(i => i.RecId, ct);
            foreach (var c in cmd.ManualComponents)
            {
                if (!found.ContainsKey(c.ItemId)) errors.Add($"Komponent {c.ItemId} nie istnieje.");
                if (c.Qty <= 0 || !FourDecimals(c.Qty)) errors.Add("Ilość komponentu musi być dodatnia (najwyżej 4 miejsca po przecinku).");
            }
            if (errors.Count == 0)
            {
                operations = cmd.ManualOperations.OrderBy(o => o.OperationNo).Select(o => new ProductionOrderOperation { OperationNo = o.OperationNo, Name = o.Name.Trim(), PlannedHours = o.PlannedHours }).ToList();
                components = cmd.ManualComponents.Select((c, i) => new ProductionOrderComponent { LineNo = i + 1, ItemId = c.ItemId, UnitId = found[c.ItemId].UnitId, QtyRequired = c.Qty }).ToList();
            }
        }
        if (errors.Count > 0) return new(WorkOrderOutcome.Invalid, null, null, errors.Distinct().ToList());

        try
        {
            if (cmd.SalesOrderLineId != null)
            {
                var salesOrderId = await _db.SalesOrderLines.AsNoTracking().Where(l => l.RecId == cmd.SalesOrderLineId).Select(l => (long?)l.SalesOrderId).FirstOrDefaultAsync(ct);
                if (salesOrderId == null)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, "Pozycja sprzedaży nie istnieje.");
                }
                await OrderLocks.LockAsync(_db, salesOrderId.Value, ct);
                var sourceErrors = await ValidateSourceAsync(cmd, ct);
                if (sourceErrors.Count > 0)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return new(WorkOrderOutcome.Invalid, null, null, sourceErrors);
                }
            }
            string number;
            try { number = await _numbers.GetNextNumberAsync(NumberCode, cmd.DataAreaId, cmd.EmployeeId, ct); }
            catch (NumberSequenceException ex)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, ex.Message);
            }
            var order = new ProductionOrder
            {
                DataAreaId = cmd.DataAreaId, OrderNo = number, RequestKey = cmd.RequestKey, ProjectRecId = cmd.ProjectId, SalesOrderLineRecId = cmd.SalesOrderLineId,
                ItemId = cmd.ItemId, UnitId = item!.UnitId, Qty = cmd.Qty, TemplateRecId = template?.RecId, PlannedStart = cmd.PlannedStart, PlannedEnd = cmd.PlannedEnd,
                ResponsibleEmployeeId = cmd.ResponsibleEmployeeId, Status = ProductionStatuses.Created, CreatedDateTime = DateTime.UtcNow,
                CreatedByEmployeeId = cmd.EmployeeId, CreatedByAccount = cmd.Account, Operations = operations, Components = components
            };
            _db.ProductionOrders.Add(order);
            await _db.SaveChangesAsync(ct);
            _db.ProductionOrderStatusChanges.Add(Change(order, "Create", null, order.Status, null, cmd.EmployeeId, cmd.Account));
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, number, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = await FindCreatedAsync(cmd, ct);
            return winner != null ? CheckRepeat(winner, cmd)
                : Fail(WorkOrderOutcome.Conflict, "Zlecenie zostało zapisane równolegle. Ponów operację.");
        }
    }

    private Task<ProductionOrder?> FindCreatedAsync(CreateProductionCommand cmd, CancellationToken ct)
        => _db.ProductionOrders.AsNoTracking().InCompany(cmd.DataAreaId)
            .Include(o => o.Operations).Include(o => o.Components)
            .FirstOrDefaultAsync(o => o.RequestKey == cmd.RequestKey, ct);

    private static ProductionResult CheckRepeat(ProductionOrder order, CreateProductionCommand cmd)
    {
        var sameHeader = order.ProjectRecId == cmd.ProjectId && order.ItemId == cmd.ItemId && order.Qty == cmd.Qty
            && order.SalesOrderLineRecId == cmd.SalesOrderLineId && order.TemplateRecId == cmd.TemplateId
            && order.PlannedStart == cmd.PlannedStart && order.PlannedEnd == cmd.PlannedEnd
            && order.ResponsibleEmployeeId == cmd.ResponsibleEmployeeId
            && order.CreatedByEmployeeId == cmd.EmployeeId && order.CreatedByAccount == cmd.Account;

        // Plan jest nieedytowalną kopią. Dla wzorca wejściem jest jego identyfikator, a nie wygenerowane pozycje.
        var samePlan = cmd.TemplateId.HasValue
            ? cmd.ManualOperations.Count == 0 && cmd.ManualComponents.Count == 0
            : order.Operations.OrderBy(o => o.OperationNo).Select(o => (o.OperationNo, o.Name, o.PlannedHours))
                .SequenceEqual(cmd.ManualOperations.OrderBy(o => o.OperationNo).Select(o => (o.OperationNo, o.Name?.Trim(), o.PlannedHours)))
                && order.Components.OrderBy(c => c.LineNo).Select(c => (c.ItemId, c.QtyRequired))
                    .SequenceEqual(cmd.ManualComponents.Select(c => (c.ItemId, c.Qty)));

        return sameHeader && samePlan
            ? new(WorkOrderOutcome.Repeated, order.RecId, order.OrderNo, Array.Empty<string>())
            : Fail(WorkOrderOutcome.Conflict, "Ten formularz został już zapisany z innymi danymi lub przez inną osobę.");
    }

    private async Task<List<string>> ValidateSourceAsync(CreateProductionCommand cmd, CancellationToken ct)
    {
        var errors = new List<string>();
        var confirmedStatus = await _db.SalesOrderStatuses.AsNoTracking().Where(s => s.StatusCode == OrderStatusCodes.Confirmed).Select(s => (long?)s.RecId).FirstOrDefaultAsync(ct);
        var line = await _db.SalesOrderLines.AsNoTracking().Where(l => l.RecId == cmd.SalesOrderLineId)
            .Select(l => new { l.SalesOrder.DataAreaId, l.SalesOrder.ProjId, l.SalesOrder.SalesOrderStatus, l.SalesOrder.SalesOrderId, l.LineNumber, l.ItemId, l.Qty, l.QtyCancelled, l.SalesLineStatus }).FirstAsync(ct);
        var label = $"{line.SalesOrderId} / poz. {line.LineNumber}";
        if (line.DataAreaId != cmd.DataAreaId) errors.Add("Pozycja sprzedaży należy do innej spółki.");
        else if (line.ProjId != cmd.ProjectId) errors.Add($"Pozycja {label} należy do innego projektu.");
        else if (line.SalesOrderStatus != confirmedStatus) errors.Add($"Zamówienie {line.SalesOrderId} nie jest potwierdzone.");
        else if (line.SalesLineStatus == SalesOrderConfirmationService.CancelledLineStatus) errors.Add($"Pozycja {label} jest anulowana.");
        else if (line.ItemId != cmd.ItemId) errors.Add($"Pozycja {label} dotyczy innego wyrobu.");
        if (errors.Count > 0) return errors;
        // Limit dotyczy wyrobu względem sprzedaży; komponenty mają własne ilości z planu (bez limitu 1:1).
        var demand = line.Qty - line.QtyCancelled;
        var existing = await _db.ProductionOrders.AsNoTracking()
            .Where(o => o.SalesOrderLineRecId == cmd.SalesOrderLineId && o.Status != ProductionStatuses.Cancelled)
            .Select(o => new { o.OrderNo, o.Qty }).ToListAsync(ct);
        var assigned = existing.Sum(o => o.Qty);
        if (assigned + cmd.Qty > demand)
            errors.Add($"Zapotrzebowanie {label}: {demand:0.####}, już zlecono {assigned:0.####}"
                       + (existing.Count > 0 ? $" ({string.Join("; ", existing.Select(o => $"{o.OrderNo}: {o.Qty:0.####}"))})" : "")
                       + $", a to zlecenie dodaje {cmd.Qty:0.####} — przekroczenie.");
        return errors;
    }

    private static ProductionOrderStatusChange Change(ProductionOrder o, string action, string? from, string to, string? reason, long employeeId, string account) => new()
    {
        ProductionOrderRecId = o.RecId, Action = action, FromStatus = from, ToStatus = to, Reason = reason, ChangedDateTime = DateTime.UtcNow,
        ChangedByEmployeeId = employeeId, ChangedByAccount = account
    };

    public async Task<ProductionResult> TransitionAsync(ProductionAction action, ProductionActionCommand cmd, CancellationToken ct = default)
    {
        if (!await _db.ProductionOrders.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(o => o.RecId == cmd.OrderId, ct))
            return Fail(WorkOrderOutcome.NotFound, "Zlecenie produkcyjne nie istnieje w tej spółce.");
        var reason = Clean(cmd.Reason);
        if (action == ProductionAction.Cancel && reason == null) return Fail(WorkOrderOutcome.Invalid, "Podaj powód anulowania.");
        if (reason?.Length > 500) return Fail(WorkOrderOutcome.Invalid, "Powód może mieć najwyżej 500 znaków.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await ProductionOrderLocks.LockAsync(_db, cmd.OrderId, ct);
            var order = await _db.ProductionOrders.InCompany(cmd.DataAreaId).Include(o => o.Operations).SingleAsync(o => o.RecId == cmd.OrderId, ct);
            if (order.Version != cmd.Version)
            {
                await tx.RollbackAsync(CancellationToken.None);
                _db.ChangeTracker.Clear();
                return Fail(WorkOrderOutcome.Conflict, "Zlecenie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
            }
            var (allowed, to, name) = action switch
            {
                ProductionAction.Plan => (new[] { ProductionStatuses.Created }, ProductionStatuses.Planned, "Plan"),
                ProductionAction.Release => (new[] { ProductionStatuses.Planned }, ProductionStatuses.Released, "Release"),
                ProductionAction.Complete => (new[] { ProductionStatuses.Started }, ProductionStatuses.Completed, "Complete"),
                ProductionAction.Close => (new[] { ProductionStatuses.Completed }, ProductionStatuses.Closed, "Close"),
                _ => (new[] { ProductionStatuses.Created, ProductionStatuses.Planned, ProductionStatuses.Released, ProductionStatuses.Started }, ProductionStatuses.Cancelled, "Cancel")
            };
            if (!allowed.Contains(order.Status))
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, $"Operacja nie jest dozwolona dla zlecenia w stanie: {ProductionStatuses.Label(order.Status)}.");
            }
            var errors = new List<string>();
            if (action == ProductionAction.Plan && order.Operations.Count == 0) errors.Add("Plan wymaga co najmniej jednej operacji.");
            if (action == ProductionAction.Release)
            {
                var active = await _db.ProjTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(p => p.RecId == order.ProjectRecId).Select(p => p.IsActive).FirstOrDefaultAsync(ct);
                if (!active) errors.Add("Projekt jest nieaktywny.");
            }
            if (action is ProductionAction.Complete or ProductionAction.Close)
            {
                if (await _db.ProductionOutputReports.AsNoTracking().AnyAsync(r => r.ProductionOrderRecId == order.RecId && r.Status == ProductionReportStatuses.Reported
                        && !_db.ProductionReportReversals.Any(v => v.OutputReportRecId == r.RecId), ct))
                    errors.Add("Są zgłoszenia wyniku oczekujące na decyzję kierownika. Zatwierdź lub odrzuć je przed zmianą stanu.");
            }
            if (action == ProductionAction.Complete && errors.Count == 0)
            {
                var good = await ApprovedGoodAsync(order.RecId, ct);
                if (good <= 0) errors.Add("Zakończyć można zlecenie z zatwierdzoną ilością dobrą większą od zera.");
                else if (good < order.Qty && reason == null) errors.Add($"Zatwierdzono {good:0.####} z {order.Qty:0.####}. Podaj powód zakończenia z niedoborem.");
            }
            if (action == ProductionAction.Cancel && await _progress.HasExecutionAsync(order.RecId, ct))
                errors.Add("Zlecenie ma zgłoszone wykonanie; anulować można tylko niewykonaną część (obsługa w raportowaniu produkcji).");
            if (errors.Count > 0)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return new(WorkOrderOutcome.Invalid, null, null, errors);
            }
            _db.Entry(order).Property(o => o.Version).OriginalValue = cmd.Version;
            var from = order.Status;
            order.Status = to;
            order.StatusReason = action is ProductionAction.Cancel or ProductionAction.Complete ? reason : order.StatusReason;
            _db.ProductionOrderStatusChanges.Add(Change(order, name, from, to, reason, cmd.EmployeeId, cmd.Account));
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.OrderNo, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Zlecenie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
        }
    }

    private async Task<decimal> ApprovedGoodAsync(long orderId, CancellationToken ct)
        => await _db.ProductionOutputReports.AsNoTracking().Where(r => r.ProductionOrderRecId == orderId && r.Status == ProductionReportStatuses.Approved
            && !_db.ProductionReportReversals.Any(v => v.OutputReportRecId == r.RecId)).SumAsync(r => (decimal?)r.GoodQty, ct) ?? 0m;

    public async Task<ProductionResult> EnsureAcceptsExecutionAsync(string dataAreaId, long productionOrderId, CancellationToken ct = default)
    {
        var o = await _db.ProductionOrders.AsNoTracking().InCompany(dataAreaId).Where(x => x.RecId == productionOrderId).Select(x => new { x.RecId, x.OrderNo, x.Status }).FirstOrDefaultAsync(ct);
        if (o == null) return Fail(WorkOrderOutcome.NotFound, "Zlecenie produkcyjne nie istnieje w tej spółce.");
        return ProductionRules.AcceptsExecution(o.Status)
            ? new(WorkOrderOutcome.Ok, o.RecId, o.OrderNo, Array.Empty<string>())
            : Fail(WorkOrderOutcome.Invalid, $"Wykonanie jest możliwe tylko dla zlecenia zwolnionego lub rozpoczętego (obecny stan: {ProductionStatuses.Label(o.Status)}).");
    }

    public async Task<IReadOnlyList<ComponentDemandRow>> ComponentDemandAsync(string dataAreaId, long projectId, CancellationToken ct = default)
    {
        var rows = await _db.ProductionOrderComponents.AsNoTracking()
            .Join(_db.ProductionOrders.InCompany(dataAreaId).Where(o => o.ProjectRecId == projectId && o.Status != ProductionStatuses.Cancelled), c => c.ProductionOrderRecId, o => o.RecId, (c, o) => c)
            .GroupBy(c => new { c.ItemId, c.UnitId }).Select(g => new { g.Key.ItemId, g.Key.UnitId, Required = g.Sum(c => c.QtyRequired) }).ToListAsync(ct);
        var ids = rows.Select(r => r.ItemId).ToList();
        var codes = await _db.InventTables.AsNoTracking().InCompany(dataAreaId).Where(i => ids.Contains(i.RecId)).ToDictionaryAsync(i => i.RecId, i => i.ItemId, ct);
        return rows.OrderBy(r => codes.GetValueOrDefault(r.ItemId, "")).Select(r => new ComponentDemandRow(r.ItemId, codes.GetValueOrDefault(r.ItemId, ""), r.UnitId, r.Required)).ToList();
    }
}
