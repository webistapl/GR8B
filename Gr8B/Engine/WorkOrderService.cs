using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public enum WorkOrderOutcome { Ok, Repeated, Invalid, Conflict, NotFound, Forbidden }

public sealed record WorkOrderResult(WorkOrderOutcome Outcome, long? WorkOrderId, string? WorkOrderNo, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is WorkOrderOutcome.Ok or WorkOrderOutcome.Repeated;
}

public sealed record WorkOrderDraft(
    long ProjectId, string? Name, string? Scope, long ResponsibleEmployeeId, DateOnly PlannedStart, DateOnly PlannedEnd, decimal? PlannedHours, long? SalesOrderLineId,
    long? ProductionOperationId = null);

public sealed record CreateWorkOrderCommand(string DataAreaId, Guid RequestKey, WorkOrderDraft Data, long EmployeeId, string Account);

public sealed record UpdateWorkOrderCommand(string DataAreaId, long WorkOrderId, uint Version, WorkOrderDraft Data, long EmployeeId, string Account);

public enum WorkOrderAction { Release, Hold, Resume, Cancel, Close }

public sealed record WorkOrderTransition(string DataAreaId, long WorkOrderId, uint Version, WorkOrderAction Action, string? Reason, long EmployeeId, string Account);

/// <summary>
/// Karty wykonania zlecenia (US-027). Dopóki ich nie ma, domyślna implementacja zgłasza 0 otwartych kart; moduł kart
/// podmienia ją własną, a zamknięcie zlecenia nie pominie niezaakceptowanych kart.
/// </summary>
public interface IWorkCardReader
{
    Task<int> UnresolvedCardCountAsync(long workOrderId, CancellationToken ct = default);
}

public sealed class NoWorkCardReader : IWorkCardReader
{
    public Task<int> UnresolvedCardCountAsync(long workOrderId, CancellationToken ct = default) => Task.FromResult(0);
}

public static class WorkOrderRules
{
    /// <summary>Nowe wykonanie (karta) jest dopuszczalne wyłącznie na zleceniu zwolnionym; wstrzymanie blokuje je od razu.</summary>
    public static bool AcceptsExecution(string status) => status == WorkOrderStatuses.Released;

    public static bool IsEditable(string status) => status == WorkOrderStatuses.Draft;
}

public interface IWorkOrderService
{
    Task<WorkOrderResult> CreateAsync(CreateWorkOrderCommand command, CancellationToken ct = default);
    Task<WorkOrderResult> UpdateAsync(UpdateWorkOrderCommand command, CancellationToken ct = default);
    Task<WorkOrderResult> TransitionAsync(WorkOrderTransition command, CancellationToken ct = default);
}

/// <summary>
/// US-026 / OP-11: zlecenia pracy projektu. Źródła (projekt, pozycja sprzedaży) muszą należeć do tej samej spółki i projektu.
/// Zwolnienie, wstrzymanie, wznowienie, anulowanie i zamknięcie przechodzą wyłącznie dozwolonymi stanami, z powodem tam,
/// gdzie jest wymagany, i z kontrolą wersji. Zlecenie nie zmienia ilości rozliczalnej sprzedaży.
/// </summary>
public sealed class WorkOrderService : IWorkOrderService
{
    public const string NumberCode = "WRK";

    private readonly AppDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly IWorkCardReader _cards;

    public WorkOrderService(AppDbContext db, INumberSequenceService numbers, IWorkCardReader? cards = null)
    {
        _db = db;
        _numbers = numbers;
        _cards = cards ?? new NoWorkCardReader();
    }

    private static WorkOrderResult Fail(WorkOrderOutcome outcome, params string[] errors) => new(outcome, null, null, errors);

    public async Task<WorkOrderResult> CreateAsync(CreateWorkOrderCommand cmd, CancellationToken ct = default)
    {
        var again = await _db.WorkOrders.AsNoTracking().FirstOrDefaultAsync(w => w.DataAreaId == cmd.DataAreaId && w.RequestKey == cmd.RequestKey, ct);
        if (again != null)
            return new(WorkOrderOutcome.Repeated, again.RecId, again.WorkOrderNo, Array.Empty<string>());

        var (errors, productionOrderId) = await ValidateAsync(cmd.DataAreaId, cmd.Data, ct);
        if (errors.Count > 0)
            return new(WorkOrderOutcome.Invalid, null, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            string number;
            try { number = await _numbers.GetNextNumberAsync(NumberCode, cmd.DataAreaId, cmd.EmployeeId, ct); }
            catch (NumberSequenceException ex)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, ex.Message);
            }
            var d = cmd.Data;
            var entity = new WorkOrder
            {
                DataAreaId = cmd.DataAreaId, WorkOrderNo = number, RequestKey = cmd.RequestKey, ProjectRecId = d.ProjectId,
                Name = d.Name!.Trim(), Scope = d.Scope!.Trim(), SalesOrderLineRecId = d.SalesOrderLineId,
                ProductionOrderRecId = productionOrderId, ProductionOperationRecId = d.ProductionOperationId, ResponsibleEmployeeId = d.ResponsibleEmployeeId,
                PlannedStart = d.PlannedStart, PlannedEnd = d.PlannedEnd, PlannedHours = d.PlannedHours, Status = WorkOrderStatuses.Draft,
                CreatedDateTime = DateTime.UtcNow, CreatedByEmployeeId = cmd.EmployeeId, CreatedByAccount = cmd.Account
            };
            _db.WorkOrders.Add(entity);
            await _db.SaveChangesAsync(ct);
            AddLog(entity, "Create", null, null, cmd.EmployeeId, cmd.Account);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, entity.RecId, number, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = await _db.WorkOrders.AsNoTracking().FirstOrDefaultAsync(w => w.DataAreaId == cmd.DataAreaId && w.RequestKey == cmd.RequestKey, ct);
            return winner != null
                ? new(WorkOrderOutcome.Repeated, winner.RecId, winner.WorkOrderNo, Array.Empty<string>())
                : Fail(WorkOrderOutcome.Conflict, "Zlecenie zostało zmienione równolegle. Odśwież stronę i ponów operację.");
        }
    }

    public async Task<WorkOrderResult> UpdateAsync(UpdateWorkOrderCommand cmd, CancellationToken ct = default)
    {
        var entity = await _db.WorkOrders.InCompany(cmd.DataAreaId).FirstOrDefaultAsync(w => w.RecId == cmd.WorkOrderId, ct);
        if (entity == null)
            return Fail(WorkOrderOutcome.NotFound, "Zlecenie pracy nie istnieje w tej spółce.");
        if (!WorkOrderRules.IsEditable(entity.Status))
            return Fail(WorkOrderOutcome.Invalid, "Treść zlecenia można zmieniać tylko w stanie roboczym; po zwolnieniu zmiany idą przez wstrzymanie, anulowanie lub nowe zlecenie.");
        var (errors, productionOrderId) = await ValidateAsync(cmd.DataAreaId, cmd.Data, ct);
        if (errors.Count > 0)
            return new(WorkOrderOutcome.Invalid, null, null, errors);

        var d = cmd.Data;
        _db.Entry(entity).Property(e => e.Version).OriginalValue = cmd.Version;
        entity.ProjectRecId = d.ProjectId; entity.Name = d.Name!.Trim(); entity.Scope = d.Scope!.Trim(); entity.SalesOrderLineRecId = d.SalesOrderLineId;
        entity.ProductionOrderRecId = productionOrderId; entity.ProductionOperationRecId = d.ProductionOperationId;
        entity.ResponsibleEmployeeId = d.ResponsibleEmployeeId; entity.PlannedStart = d.PlannedStart; entity.PlannedEnd = d.PlannedEnd; entity.PlannedHours = d.PlannedHours;
        return await SaveAsync(entity, ct);
    }

    public async Task<WorkOrderResult> TransitionAsync(WorkOrderTransition cmd, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(cmd.Action))
            return Fail(WorkOrderOutcome.Invalid, "Nieznana operacja zlecenia pracy.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // Karty wykonania używają tej samej blokady. Odczyt stanu, liczba kart i zapis tworzą jedną operację.
        await WorkOrderLocks.LockAsync(_db, cmd.DataAreaId, cmd.WorkOrderId, ct);
        var entity = await _db.WorkOrders.InCompany(cmd.DataAreaId).FirstOrDefaultAsync(w => w.RecId == cmd.WorkOrderId, ct);
        if (entity == null)
            return Fail(WorkOrderOutcome.NotFound, "Zlecenie pracy nie istnieje w tej spółce.");
        if (entity.Version != cmd.Version)
            return Fail(WorkOrderOutcome.Conflict, "Zlecenie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");

        var reason = string.IsNullOrWhiteSpace(cmd.Reason) ? null : cmd.Reason.Trim();
        var (allowedFrom, to, reasonRequired) = cmd.Action switch
        {
            WorkOrderAction.Release => (new[] { WorkOrderStatuses.Draft }, WorkOrderStatuses.Released, false),
            WorkOrderAction.Hold => (new[] { WorkOrderStatuses.Released }, WorkOrderStatuses.OnHold, true),
            WorkOrderAction.Resume => (new[] { WorkOrderStatuses.OnHold }, WorkOrderStatuses.Released, false),
            WorkOrderAction.Cancel => (new[] { WorkOrderStatuses.Draft, WorkOrderStatuses.Released, WorkOrderStatuses.OnHold }, WorkOrderStatuses.Cancelled, true),
            _ => (new[] { WorkOrderStatuses.Released, WorkOrderStatuses.OnHold }, WorkOrderStatuses.Closed, false)
        };
        if (!allowedFrom.Contains(entity.Status))
            return Fail(WorkOrderOutcome.Invalid, $"Operacja {cmd.Action} nie jest dozwolona dla zlecenia w stanie {entity.Status}.");
        if (reasonRequired && reason == null)
            return Fail(WorkOrderOutcome.Invalid, "Podaj powód.");

        if (cmd.Action == WorkOrderAction.Release)
        {
            var (errors, _) = await ValidateAsync(cmd.DataAreaId, new WorkOrderDraft(entity.ProjectRecId, entity.Name, entity.Scope, entity.ResponsibleEmployeeId,
                entity.PlannedStart, entity.PlannedEnd, entity.PlannedHours, entity.SalesOrderLineRecId, entity.ProductionOperationRecId), ct);
            if (errors.Count > 0)
                return new(WorkOrderOutcome.Invalid, null, null, errors);
        }
        else if (cmd.Action == WorkOrderAction.Close)
        {
            var open = await _cards.UnresolvedCardCountAsync(entity.RecId, ct);
            if (open > 0)
                return Fail(WorkOrderOutcome.Invalid, $"Zlecenie ma {open} niezaakceptowanych lub nierozstrzygniętych kart wykonania. Rozstrzygnij je przed zamknięciem.");
        }

        var from = entity.Status;
        entity.Status = to;
        entity.StatusReason = cmd.Action is WorkOrderAction.Hold or WorkOrderAction.Cancel ? reason : null;
        _db.Entry(entity).Property(e => e.Version).OriginalValue = cmd.Version;
        AddLog(entity, cmd.Action.ToString(), from, reason, cmd.EmployeeId, cmd.Account);
        var result = await SaveAsync(entity, ct);
        if (result.Success)
            await tx.CommitAsync(ct);
        return result;
    }

    private void AddLog(WorkOrder entity, string action, string? from, string? reason, long employeeId, string account)
        => _db.WorkOrderStatusChanges.Add(new WorkOrderStatusChange
        {
            WorkOrderRecId = entity.RecId, Action = action, FromStatus = from, ToStatus = entity.Status, Reason = reason,
            ChangedDateTime = DateTime.UtcNow, ChangedByEmployeeId = employeeId, ChangedByAccount = account
        });

    private async Task<WorkOrderResult> SaveAsync(WorkOrder entity, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return new(WorkOrderOutcome.Ok, entity.RecId, entity.WorkOrderNo, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Zlecenie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
        }
    }

    /// <summary>Walidacja treści; zwraca także zlecenie produkcyjne wskazanej operacji (OP11-B).</summary>
    private async Task<(List<string> Errors, long? ProductionOrderId)> ValidateAsync(string dataAreaId, WorkOrderDraft d, CancellationToken ct)
    {
        long? productionOrderId = null;
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Name)) errors.Add("Podaj nazwę zadania.");
        if (string.IsNullOrWhiteSpace(d.Scope)) errors.Add("Podaj zakres zadania.");
        if (d.PlannedEnd < d.PlannedStart) errors.Add("Termin zakończenia nie może być wcześniejszy niż początek.");
        if (d.PlannedHours is < 0) errors.Add("Plan czasu nie może być ujemny.");
        else if (d.PlannedHours != null && decimal.Round(d.PlannedHours.Value, 2) != d.PlannedHours) errors.Add("Plan czasu może mieć najwyżej 2 miejsca po przecinku.");

        var project = await _db.ProjTables.AsNoTracking().InCompany(dataAreaId).Where(p => p.RecId == d.ProjectId)
            .Select(p => new { p.IsActive }).FirstOrDefaultAsync(ct);
        if (project == null) errors.Add("Projekt nie istnieje w tej spółce.");
        else if (!project.IsActive) errors.Add("Projekt jest nieaktywny.");

        if (!await _db.Employees.AsNoTracking().AnyAsync(e => e.RecId == d.ResponsibleEmployeeId && e.IsActive, ct))
            errors.Add("Odpowiedzialny pracownik nie istnieje lub jest nieaktywny.");

        if (d.SalesOrderLineId != null)
        {
            var source = await _db.SalesOrderLines.AsNoTracking().Where(l => l.RecId == d.SalesOrderLineId)
                .Select(l => new { l.SalesOrder.DataAreaId, l.SalesOrder.ProjId }).FirstOrDefaultAsync(ct);
            if (source == null || source.DataAreaId != dataAreaId)
                errors.Add("Pozycja sprzedaży nie istnieje w tej spółce.");
            else if (source.ProjId != d.ProjectId)
                errors.Add("Pozycja sprzedaży należy do innego projektu.");
        }

        if (d.ProductionOperationId != null)
        {
            if (d.SalesOrderLineId != null)
                errors.Add("Zlecenie pracy ma jedno źródło: pozycję sprzedaży albo operację produkcji.");
            var op = await _db.ProductionOrderOperations.AsNoTracking().Where(o => o.RecId == d.ProductionOperationId)
                .Join(_db.ProductionOrders.AsNoTracking(), o => o.ProductionOrderRecId, p => p.RecId, (o, p) => new { p.RecId, p.DataAreaId, p.ProjectRecId, p.Status })
                .FirstOrDefaultAsync(ct);
            if (op == null || op.DataAreaId != dataAreaId)
                errors.Add("Operacja produkcji nie istnieje w tej spółce.");
            else if (op.ProjectRecId != d.ProjectId)
                errors.Add("Operacja produkcji należy do zlecenia produkcyjnego innego projektu.");
            else if (op.Status is ProductionStatuses.Cancelled or ProductionStatuses.Closed)
                errors.Add("Zlecenie produkcyjne tej operacji jest anulowane lub zamknięte.");
            else
                productionOrderId = op.RecId;
        }
        return (errors, productionOrderId);
    }
}
