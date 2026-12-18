using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record ReverseFulfillmentCommand(
    string DataAreaId, long OrderId, long FulfillmentLineId, decimal Qty, string? Reason, Guid RequestKey, long EmployeeId, string Account);

public sealed record ReversalResult(FulfillmentOutcome Outcome, long? ReversalId, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is FulfillmentOutcome.Confirmed or FulfillmentOutcome.Repeated;
}

/// <summary>
/// Ilość z wpisu dziennika już zajęta przez dalszy proces (np. dokument rozliczenia). Zajętej ilości nie wolno odwrócić.
/// Dopóki rozliczenia nie istnieją (US-018+), implementacja domyślna nic nie zajmuje; moduł rozliczeń podmienia ją własną.
/// </summary>
public interface IFulfillmentAllocationReader
{
    Task<IReadOnlyDictionary<long, decimal>> AllocatedQtyAsync(IReadOnlyCollection<long> fulfillmentLineIds, CancellationToken ct = default);
}

public sealed class NoAllocationReader : IFulfillmentAllocationReader
{
    public Task<IReadOnlyDictionary<long, decimal>> AllocatedQtyAsync(IReadOnlyCollection<long> fulfillmentLineIds, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyDictionary<long, decimal>>(new Dictionary<long, decimal>());
}

public interface IFulfillmentReversalService
{
    Task<ReversalResult> ReverseAsync(ReverseFulfillmentCommand command, CancellationToken ct = default);
}

/// <summary>
/// TSK-032: odwrócenie wpisu realizacji z powodem. Wpis źródłowy zostaje nietknięty; suma odwróceń nie przekroczy ilości wpisu
/// pomniejszonej o ilość zajętą przez rozliczenie. Serializacja blokadą zamówienia, jak przy potwierdzaniu realizacji.
/// </summary>
public sealed class FulfillmentReversalService : IFulfillmentReversalService
{
    private readonly AppDbContext _db;
    private readonly IFulfillmentAllocationReader _allocations;

    public FulfillmentReversalService(AppDbContext db, IFulfillmentAllocationReader? allocations = null)
    {
        _db = db;
        _allocations = allocations ?? new NoAllocationReader();
    }

    private static ReversalResult Fail(FulfillmentOutcome outcome, string error) => new(outcome, null, new[] { error });

    public async Task<ReversalResult> ReverseAsync(ReverseFulfillmentCommand cmd, CancellationToken ct = default)
    {
        var orderId = await _db.SalesOrders.InCompany(cmd.DataAreaId).Where(o => o.RecId == cmd.OrderId).Select(o => (long?)o.RecId).FirstOrDefaultAsync(ct);
        if (orderId == null)
            return Fail(FulfillmentOutcome.NotFound, "Zamówienie nie istnieje w tej spółce.");
        var again = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
        if (again != null)
            return new(FulfillmentOutcome.Repeated, again.RecId, Array.Empty<string>());

        if (string.IsNullOrWhiteSpace(cmd.Reason))
            return Fail(FulfillmentOutcome.Invalid, "Podaj powód odwrócenia.");
        if (cmd.Qty <= 0)
            return Fail(FulfillmentOutcome.Invalid, "Ilość do odwrócenia musi być dodatnia.");
        if (decimal.Round(cmd.Qty, 4) != cmd.Qty)
            return Fail(FulfillmentOutcome.Invalid, "Ilość może mieć najwyżej 4 miejsca po przecinku.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await OrderLocks.LockAsync(_db, cmd.OrderId, ct);
            again = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
            if (again != null)
                return new(FulfillmentOutcome.Repeated, again.RecId, Array.Empty<string>());

            var line = await _db.SalesFulfillmentLines.AsNoTracking()
                .Where(l => l.RecId == cmd.FulfillmentLineId && l.Fulfillment.SalesOrderRecId == cmd.OrderId).FirstOrDefaultAsync(ct);
            if (line == null)
                return Fail(FulfillmentOutcome.NotFound, "Wpis realizacji nie należy do tego zamówienia.");

            var reversed = await _db.SalesFulfillmentReversals.Where(r => r.FulfillmentLineRecId == line.RecId).SumAsync(r => (decimal?)r.Qty, ct) ?? 0m;
            var allocated = (await _allocations.AllocatedQtyAsync(new[] { line.RecId }, ct)).GetValueOrDefault(line.RecId);
            var available = line.Qty - reversed - allocated;
            if (cmd.Qty > available)
                return Fail(FulfillmentOutcome.Invalid,
                    $"Ilość {cmd.Qty:0.####} przekracza możliwą do odwrócenia {Math.Max(0m, available):0.####} (wpis {line.Qty:0.####}, już odwrócono {reversed:0.####}, zajęte przez rozliczenie {allocated:0.####}).");

            var entry = new SalesFulfillmentReversal
            {
                DataAreaId = cmd.DataAreaId, SalesOrderRecId = cmd.OrderId, FulfillmentLineRecId = line.RecId, RequestKey = cmd.RequestKey,
                Qty = cmd.Qty, Reason = cmd.Reason.Trim(), ReversedDateTime = DateTime.UtcNow,
                ReversedByEmployeeId = cmd.EmployeeId, ReversedByAccount = cmd.Account
            };
            _db.SalesFulfillmentReversals.Add(entry);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(FulfillmentOutcome.Confirmed, entry.RecId, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
            return winner != null
                ? new(FulfillmentOutcome.Repeated, winner.RecId, Array.Empty<string>())
                : Fail(FulfillmentOutcome.Conflict, "Odwrócenie zostało zmienione równolegle. Odśwież stronę i ponów operację.");
        }
    }

    private Task<SalesFulfillmentReversal?> FindByKeyAsync(long orderId, Guid key, CancellationToken ct)
        => _db.SalesFulfillmentReversals.AsNoTracking().FirstOrDefaultAsync(r => r.SalesOrderRecId == orderId && r.RequestKey == key, ct);
}
