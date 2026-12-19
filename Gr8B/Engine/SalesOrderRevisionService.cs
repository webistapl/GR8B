using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

public enum OrderActionOutcome { Done, Invalid, Conflict, NotFound }

public sealed record OrderActionResult(OrderActionOutcome Outcome, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome == OrderActionOutcome.Done;
}

public sealed record OrderActor(long EmployeeId, string Account);

public interface ISalesOrderRevisionService
{
    /// <summary>Otwiera potwierdzone zamówienie do zmiany warunków (stan REVISION). Powód jest obowiązkowy; stare potwierdzenie pozostaje niezmienne.</summary>
    Task<OrderActionResult> ReopenAsync(string dataAreaId, long orderId, uint version, string? reason, OrderActor actor, CancellationToken ct = default);

    /// <summary>Odrzuca niepotwierdzone zmiany: przywraca pozycje i nagłówek z ostatniego potwierdzenia i stan CONFIRMED.</summary>
    Task<OrderActionResult> RevertRevisionAsync(string dataAreaId, long orderId, uint version, string? reason, OrderActor actor, CancellationToken ct = default);

    /// <summary>OP-04: anuluje niewykonaną część pozycji z powodem; nie usuwa potwierdzeń ani wykonania.</summary>
    Task<OrderActionResult> CancelRemainderAsync(string dataAreaId, long orderId, long lineId, uint lineVersion, decimal qty, string? reason, OrderActor actor, CancellationToken ct = default);
}

/// <summary>TSK-027: stany potwierdzonego zamówienia zmieniają jawne akcje z powodem i dziennikiem, nie edycja pola.</summary>
public sealed class SalesOrderRevisionService : ISalesOrderRevisionService
{
    private readonly AppDbContext _db;
    private readonly IOrderExecutionReader _execution;

    public SalesOrderRevisionService(AppDbContext db, IOrderExecutionReader? execution = null)
    {
        _db = db;
        _execution = execution ?? new NoExecutionReader();
    }

    private static OrderActionResult Fail(OrderActionOutcome outcome, params string[] errors) => new(outcome, errors);

    private static readonly OrderActionResult Done = new(OrderActionOutcome.Done, Array.Empty<string>());

    private Task<long?> StatusIdAsync(string code, CancellationToken ct)
        => _db.SalesOrderStatuses.AsNoTracking().Where(s => s.StatusCode == code && s.IsActive).Select(s => (long?)s.RecId).FirstOrDefaultAsync(ct);

    public async Task<OrderActionResult> ReopenAsync(string dataAreaId, long orderId, uint version, string? reason, OrderActor actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return Fail(OrderActionOutcome.Invalid, "Podaj powód zmiany potwierdzonych warunków.");
        var order = await _db.SalesOrders.InCompany(dataAreaId).SingleOrDefaultAsync(o => o.RecId == orderId, ct);
        if (order == null) return Fail(OrderActionOutcome.NotFound, "Zamówienie nie istnieje w tej spółce.");
        var confirmed = await StatusIdAsync(OrderStatusCodes.Confirmed, ct);
        var revision = await StatusIdAsync(OrderStatusCodes.Revision, ct);
        if (confirmed == null || revision == null)
            return Fail(OrderActionOutcome.Invalid, $"Słownik stanów wymaga aktywnych stanów {OrderStatusCodes.Confirmed} i {OrderStatusCodes.Revision}.");
        if (order.SalesOrderStatus != confirmed)
            return Fail(OrderActionOutcome.Invalid, "Warunki można otworzyć do zmiany tylko w potwierdzonym zamówieniu.");
        if (order.Version != version)
            return Fail(OrderActionOutcome.Conflict, "Zamówienie zostało zmienione po otwarciu strony. Odśwież ją i ponów operację.");

        _db.Entry(order).Property(o => o.Version).OriginalValue = version;
        Log(order, "Reopen", order.SalesOrderStatus, revision.Value, reason, actor);
        order.SalesOrderStatus = revision.Value;
        order.ModifiedDateTime = DateTime.UtcNow;
        order.ModifiedBy = actor.EmployeeId;
        return await SaveAsync(ct);
    }

    public async Task<OrderActionResult> RevertRevisionAsync(string dataAreaId, long orderId, uint version, string? reason, OrderActor actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return Fail(OrderActionOutcome.Invalid, "Podaj powód odrzucenia zmian.");
        var order = await _db.SalesOrders.InCompany(dataAreaId).SingleOrDefaultAsync(o => o.RecId == orderId, ct);
        if (order == null) return Fail(OrderActionOutcome.NotFound, "Zamówienie nie istnieje w tej spółce.");
        var confirmed = await StatusIdAsync(OrderStatusCodes.Confirmed, ct);
        var revision = await StatusIdAsync(OrderStatusCodes.Revision, ct);
        if (confirmed == null || revision == null || order.SalesOrderStatus != revision)
            return Fail(OrderActionOutcome.Invalid, "Zmiany można odrzucić tylko w zamówieniu otwartym do zmiany warunków.");
        if (order.Version != version)
            return Fail(OrderActionOutcome.Conflict, "Zamówienie zostało zmienione po otwarciu strony. Odśwież ją i ponów operację.");
        var last = await _db.SalesOrderConfirmations.Include(c => c.Lines).AsNoTracking().Where(c => c.SalesOrderRecId == order.RecId)
            .OrderByDescending(c => c.VersionNo).FirstOrDefaultAsync(ct);
        if (last == null)
            return Fail(OrderActionOutcome.Invalid, "Brak potwierdzenia, do którego można wrócić.");

        _db.Entry(order).Property(o => o.Version).OriginalValue = version;
        var snapshot = last.Lines.ToDictionary(l => l.SalesOrderLineRecId);
        var lines = await _db.SalesOrderLines.Where(l => l.SalesOrderId == order.RecId).ToListAsync(ct);
        foreach (var line in lines)
        {
            if (!snapshot.TryGetValue(line.RecId, out var s))
            {
                // Migawka pomija pozycje anulowane, więc brak w niej nie oznacza pozycji nowej. Usuwamy tylko pozycję
                // bez śladu w dziennikach (potwierdzenia, realizacje, anulowania reszty) i nieanulowaną; pozostałe zostają anulowane.
                var referenced = line.SalesLineStatus == SalesOrderConfirmationService.CancelledLineStatus
                    || await _db.SalesOrderConfirmationLines.AnyAsync(l => l.SalesOrderLineRecId == line.RecId, ct)
                    || await _db.SalesFulfillmentLines.AnyAsync(l => l.SalesOrderLineRecId == line.RecId, ct)
                    || await _db.SalesOrderRemainderCancellations.AnyAsync(l => l.SalesOrderLineRecId == line.RecId, ct);
                if (!referenced)
                {
                    _db.SalesOrderLines.Remove(line); // pozycja dodana w trakcie zmian nigdy nie była potwierdzona
                    continue;
                }
                line.SalesLineStatus = SalesOrderConfirmationService.CancelledLineStatus;
                line.ModifiedDateTime = DateTime.UtcNow;
                line.ModifiedBy = actor.EmployeeId;
                continue;
            }
            line.Qty = s.Qty; line.QtyOrdered = s.Qty; line.SalesPrice = s.SalesPrice; line.DiscountPercentage = s.DiscountPercentage;
            line.DiscountAmount = s.DiscountAmount; line.TotalLineAmount = s.TotalLineAmount; line.UnitId = s.UnitId; line.ItemId = s.ItemId;
            line.SalesLineStatus = null;
            line.ModifiedDateTime = DateTime.UtcNow;
            line.ModifiedBy = actor.EmployeeId;
        }
        order.CustId = last.CustId;
        order.CurrencyCode = last.CurrencyCode;
        order.ProjId = last.ProjectRecId;
        order.TotalAmount = last.TotalAmount;
        Log(order, "RevertRevision", order.SalesOrderStatus, confirmed.Value, reason, actor);
        order.SalesOrderStatus = confirmed.Value;
        order.ModifiedDateTime = DateTime.UtcNow;
        order.ModifiedBy = actor.EmployeeId;
        return await SaveAsync(ct);
    }

    public async Task<OrderActionResult> CancelRemainderAsync(string dataAreaId, long orderId, long lineId, uint lineVersion, decimal qty, string? reason, OrderActor actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return Fail(OrderActionOutcome.Invalid, "Podaj powód anulowania reszty.");
        if (qty <= 0)
            return Fail(OrderActionOutcome.Invalid, "Anulowana ilość musi być dodatnia.");
        if (!await _db.SalesOrders.InCompany(dataAreaId).AnyAsync(o => o.RecId == orderId, ct))
            return Fail(OrderActionOutcome.NotFound, "Zamówienie nie istnieje w tej spółce.");

        // Zapisy ilości zamówienia (realizacja, anulowanie reszty) serializują się na wierszu zamówienia; wykonanie liczone po blokadzie.
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await OrderLocks.LockAsync(_db, orderId, ct);
        var order = await _db.SalesOrders.InCompany(dataAreaId).AsNoTracking().SingleAsync(o => o.RecId == orderId, ct);
        var line = await _db.SalesOrderLines.SingleOrDefaultAsync(l => l.RecId == lineId && l.SalesOrderId == orderId, ct);
        if (line == null) return Fail(OrderActionOutcome.NotFound, "Pozycja nie należy do tego zamówienia.");
        var confirmed = await StatusIdAsync(OrderStatusCodes.Confirmed, ct);
        if (confirmed == null || order.SalesOrderStatus != confirmed)
            return Fail(OrderActionOutcome.Invalid, "Resztę można anulować tylko w potwierdzonym zamówieniu (nie w trakcie zmiany warunków).");
        if (line.SalesLineStatus == SalesOrderConfirmationService.CancelledLineStatus)
            return Fail(OrderActionOutcome.Invalid, "Pozycja jest anulowana.");
        if (line.Version != lineVersion)
            return Fail(OrderActionOutcome.Conflict, "Pozycja została zmieniona po otwarciu strony. Odśwież ją i ponów operację.");

        var accepted = (await _execution.AcceptedQtyAsync(new[] { line.RecId }, ct)).GetValueOrDefault(line.RecId);
        var open = line.Qty - accepted - line.QtyCancelled;
        if (qty > open)
            return Fail(OrderActionOutcome.Invalid, $"Można anulować najwyżej niewykonaną resztę: {open:0.####} (zamówiono {line.Qty:0.####}, wykonano {accepted:0.####}, już anulowano {line.QtyCancelled:0.####}).");

        _db.Entry(line).Property(l => l.Version).OriginalValue = lineVersion;
        line.QtyCancelled += qty;
        line.ModifiedDateTime = DateTime.UtcNow;
        line.ModifiedBy = actor.EmployeeId;
        _db.SalesOrderRemainderCancellations.Add(new SalesOrderRemainderCancellation
        {
            DataAreaId = dataAreaId, SalesOrderRecId = orderId, SalesOrderLineRecId = line.RecId, Qty = qty, AcceptedQtyAtTime = accepted,
            Reason = reason.Trim(), ActorAccount = actor.Account, ActorEmployeeId = actor.EmployeeId, CancelledDateTime = DateTime.UtcNow
        });
        var saved = await SaveAsync(ct);
        if (saved.Success)
            await tx.CommitAsync(ct);
        return saved;
    }

    private void Log(SalesOrder order, string action, long from, long to, string? reason, OrderActor actor)
        => _db.SalesOrderStatusChanges.Add(new SalesOrderStatusChange
        {
            DataAreaId = order.DataAreaId, SalesOrderRecId = order.RecId, Action = action, FromStatus = from, ToStatus = to,
            Reason = reason?.Trim(), ActorAccount = actor.Account, ActorEmployeeId = actor.EmployeeId, ChangedDateTime = DateTime.UtcNow
        });

    private async Task<OrderActionResult> SaveAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return Done;
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return Fail(OrderActionOutcome.Conflict, "Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i ponów operację.");
        }
        catch (DbUpdateException ex) when (InvoiceSourceIntegrity.IsViolation(ex))
        {
            _db.ChangeTracker.Clear();
            return Fail(OrderActionOutcome.Invalid, "Zamówienie ma faktury robocze z innym klientem lub projektem niż przywracane warunki. Zmień najpierw faktury.");
        }
        catch (DbUpdateException)
        {
            // Odrzucenie przez bazę (np. klucz obcy dziennika): bez częściowego zapisu i bez błędu 500.
            _db.ChangeTracker.Clear();
            return Fail(OrderActionOutcome.Conflict, "Nie udało się zapisać zmiany zamówienia. Odśwież stronę i ponów operację.");
        }
    }
}
