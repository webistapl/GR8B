using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record ReceivePurchaseCommand(
    string DataAreaId, long OrderId, long LineId, decimal Qty, DateOnly ReceiptDate, Guid RequestKey, string? DocumentRef, string? Notes, long EmployeeId, string Account);

public sealed record ReversePurchaseReceiptCommand(string DataAreaId, long ReceiptId, string? Reason, long EmployeeId, string Account);

/// <summary>Miary zakupów projektu, rozdzielone na obowiązujące potwierdzenie i proponowane warunki. Bez wyceny kosztu (P08).</summary>
public sealed record PurchaseMeasureRow(string Currency, string Item, string Unit, int SourceStatus, decimal OrderedQty, decimal CancelledQty,
    decimal ReceivedQty, decimal OpenQty, decimal OpenCommitment, decimal OrderedCommitment, decimal? ProposedValue)
{
    public bool IsProvisional => SourceStatus != PurchaseStatuses.Confirmed;
}

public interface IPurchaseReceiptService
{
    Task<PurchaseResult> ReceiveAsync(ReceivePurchaseCommand command, CancellationToken ct = default);
    Task<PurchaseResult> ReverseAsync(ReversePurchaseReceiptCommand command, CancellationToken ct = default);
    Task<IReadOnlyList<PurchaseMeasureRow>> MeasuresAsync(string dataAreaId, long projectId, CancellationToken ct = default);
}

/// <summary>
/// US-023: częściowe przyjęcia zakupu do projektu. Przyjęcie dopisuje się do dziennika pod blokadą wiersza zamówienia zakupu
/// i podnosi przyjętą ilość pozycji (nie więcej niż zamówiono − anulowano − przyjęto). Odwrócenie jest jednorazowe, z powodem,
/// i zwalnia ilość; wpis przyjęcia zostaje. Serwis nie dotyka sprzedaży: nie tworzy wykonania, dokumentu rozliczenia ani
/// zmiany ilości rozliczalnej klienta.
/// </summary>
public sealed class PurchaseReceiptService : IPurchaseReceiptService
{
    private readonly AppDbContext _db;
    public PurchaseReceiptService(AppDbContext db) => _db = db;

    private static PurchaseResult Fail(WorkOrderOutcome outcome, params string[] errors) => new(outcome, null, null, errors);
    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    public async Task<PurchaseResult> ReceiveAsync(ReceivePurchaseCommand cmd, CancellationToken ct = default)
    {
        var exists = await _db.PurchOrders.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(o => o.RecId == cmd.OrderId, ct);
        if (!exists)
            return Fail(WorkOrderOutcome.NotFound, "Zamówienie zakupu nie istnieje w tej spółce.");
        var errors = new List<string>();
        if (cmd.Qty <= 0 || decimal.Round(cmd.Qty, 4) != cmd.Qty) errors.Add("Podaj dodatnią ilość (najwyżej 4 miejsca po przecinku).");
        if (cmd.ReceiptDate > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)) errors.Add("Data przyjęcia nie może być z przyszłości.");
        if (cmd.RequestKey == Guid.Empty) errors.Add("Brak klucza operacji.");
        var documentRef = Clean(cmd.DocumentRef);
        var notes = Clean(cmd.Notes);
        if (documentRef?.Length > 100) errors.Add("Odnośnik do dokumentu może mieć najwyżej 100 znaków.");
        if (notes?.Length > 500) errors.Add("Uwagi mogą mieć najwyżej 500 znaków.");
        if (errors.Count > 0) return new(WorkOrderOutcome.Invalid, null, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await PurchOrderLocks.LockAsync(_db, cmd.OrderId, ct);
            var order = await _db.PurchOrders.InCompany(cmd.DataAreaId).Include(o => o.Lines).SingleAsync(o => o.RecId == cmd.OrderId, ct);
            var again = await _db.PurchOrderReceipts.AsNoTracking().AnyAsync(r => r.PurchOrderRecId == cmd.OrderId && r.RequestKey == cmd.RequestKey, ct);
            if (again)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return new(WorkOrderOutcome.Repeated, order.RecId, order.PurchOrderId, Array.Empty<string>());
            }
            if (order.PurchOrderStatus != PurchaseStatuses.Confirmed)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, $"Przyjmować można tylko do potwierdzonego zamówienia (obecny stan: {PurchaseStatuses.Label(order.PurchOrderStatus)}).");
            }
            var line = order.Lines.FirstOrDefault(l => l.RecId == cmd.LineId);
            if (line == null)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, "Wskaż pozycję tego zamówienia.");
            }
            var received = line.QtyRecieved ?? 0m;
            var open = (line.QtyOrdered ?? 0m) - line.QtyCancelled - received;
            if (cmd.Qty > open)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, $"Nadprzyjęcie: do przyjęcia zostało {Math.Max(0m, open):0.####} (zamówiono {line.QtyOrdered:0.####}, anulowano {line.QtyCancelled:0.####}, przyjęto {received:0.####}).");
            }
            line.QtyRecieved = received + cmd.Qty;
            _db.PurchOrderReceipts.Add(new PurchOrderReceipt
            {
                DataAreaId = cmd.DataAreaId, PurchOrderRecId = order.RecId, PurchOrderLineRecId = line.RecId, Qty = cmd.Qty, ReceiptDate = cmd.ReceiptDate,
                RequestKey = cmd.RequestKey, DocumentRef = documentRef, Notes = notes, ReceivedDateTime = DateTime.UtcNow,
                ReceivedByEmployeeId = cmd.EmployeeId, ReceivedByAccount = cmd.Account
            });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.PurchOrderId, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return new(WorkOrderOutcome.Repeated, cmd.OrderId, null, Array.Empty<string>());
        }
    }

    public async Task<PurchaseResult> ReverseAsync(ReversePurchaseReceiptCommand cmd, CancellationToken ct = default)
    {
        var receipt = await _db.PurchOrderReceipts.AsNoTracking().FirstOrDefaultAsync(r => r.DataAreaId == cmd.DataAreaId && r.RecId == cmd.ReceiptId, ct);
        if (receipt == null)
            return Fail(WorkOrderOutcome.NotFound, "Przyjęcie nie istnieje w tej spółce.");
        var reason = Clean(cmd.Reason);
        if (reason == null) return Fail(WorkOrderOutcome.Invalid, "Podaj powód odwrócenia.");
        if (reason.Length > 500) return Fail(WorkOrderOutcome.Invalid, "Powód może mieć najwyżej 500 znaków.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await PurchOrderLocks.LockAsync(_db, receipt.PurchOrderRecId, ct);
            var order = await _db.PurchOrders.InCompany(cmd.DataAreaId).SingleAsync(o => o.RecId == receipt.PurchOrderRecId, ct);
            if (await _db.PurchOrderReceiptReversals.AsNoTracking().AnyAsync(r => r.ReceiptRecId == receipt.RecId, ct))
            {
                await tx.RollbackAsync(CancellationToken.None);
                return new(WorkOrderOutcome.Repeated, order.RecId, order.PurchOrderId, Array.Empty<string>());
            }
            var line = await _db.PurchOrderLines.SingleAsync(l => l.RecId == receipt.PurchOrderLineRecId, ct);
            var received = line.QtyRecieved ?? 0m;
            if (received < receipt.Qty)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Conflict, "Przyjęta ilość pozycji jest mniejsza niż ilość odwracanego przyjęcia. Wymaga to wyjaśnienia.");
            }
            line.QtyRecieved = received - receipt.Qty;
            _db.PurchOrderReceiptReversals.Add(new PurchOrderReceiptReversal
            {
                DataAreaId = cmd.DataAreaId, ReceiptRecId = receipt.RecId, Reason = reason, ReversedDateTime = DateTime.UtcNow,
                ReversedByEmployeeId = cmd.EmployeeId, ReversedByAccount = cmd.Account
            });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.PurchOrderId, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return new(WorkOrderOutcome.Repeated, receipt.PurchOrderRecId, null, Array.Empty<string>());
        }
    }

    /// <summary>
    /// Obowiązujące zobowiązanie pochodzi z ostatniej migawki potwierdzenia. Szkic i proponowane zmiany mają oddzielne wiersze,
    /// z wartością planowaną. Bieżące przyjęcia i anulowania modyfikują tylko ilości potwierdzenia, bez wyceny kosztu (P08).
    /// </summary>
    public async Task<IReadOnlyList<PurchaseMeasureRow>> MeasuresAsync(string dataAreaId, long projectId, CancellationToken ct = default)
    {
        var confirmed =
            from snapshot in _db.PurchOrderConfirmationLines.AsNoTracking()
            join current in _db.PurchOrderLines.AsNoTracking() on snapshot.PurchOrderLineRecId equals current.RecId
            where snapshot.Confirmation.DataAreaId == dataAreaId && snapshot.Confirmation.ProjectRecId == projectId
                  && current.PurchOrder.DataAreaId == dataAreaId
                  && current.PurchOrderId == snapshot.Confirmation.PurchOrderRecId
                  && !_db.PurchOrderConfirmations.Any(c =>
                      c.PurchOrderRecId == snapshot.Confirmation.PurchOrderRecId &&
                      c.VersionNo > snapshot.Confirmation.VersionNo)
            select new
            {
                CurrencyCode = (long?)snapshot.Confirmation.CurrencyCode,
                snapshot.ItemId,
                Unit = (long?)snapshot.UnitId,
                SourceStatus = PurchaseStatuses.Confirmed,
                QtyOrdered = snapshot.Qty,
                current.QtyCancelled,
                QtyReceived = current.QtyRecieved ?? 0m,
                snapshot.TotalAmount
            };
        var proposed = _db.PurchOrderLines.AsNoTracking()
            .Where(l => l.PurchOrder.DataAreaId == dataAreaId && l.PurchOrder.ProjId == projectId &&
                (l.PurchOrder.PurchOrderStatus == PurchaseStatuses.Draft || l.PurchOrder.PurchOrderStatus == PurchaseStatuses.Revision))
            .Select(l => new
            {
                l.PurchOrder.CurrencyCode, l.ItemId, l.Unit, SourceStatus = l.PurchOrder.PurchOrderStatus,
                QtyOrdered = l.QtyOrdered ?? 0m, QtyCancelled = 0m, QtyReceived = 0m, l.TotalAmount
            });
        // Jedno zapytanie UNION ALL daje spójny widok obu kategorii w chwili odczytu.
        var lines = await confirmed.Concat(proposed).ToListAsync(ct);
        var codes = await _db.CurrencyTables.AsNoTracking().ToDictionaryAsync(c => c.RecId, c => c.CurrencyCode, ct);
        var itemIds = lines.Select(l => l.ItemId).Distinct().ToArray();
        var unitIds = lines.Where(l => l.Unit.HasValue).Select(l => l.Unit!.Value).Distinct().ToArray();
        var items = await _db.InventTables.AsNoTracking().Where(i => itemIds.Contains(i.RecId))
            .ToDictionaryAsync(i => i.RecId, i => i.ItemId, ct);
        var units = await _db.UnitTables.AsNoTracking().Where(u => unitIds.Contains(u.RecId))
            .ToDictionaryAsync(u => u.RecId, u => u.UnitId, ct);

        return lines.GroupBy(l => new { l.CurrencyCode, l.ItemId, l.Unit, l.SourceStatus })
            .OrderBy(g => g.Key.CurrencyCode).ThenBy(g => g.Key.ItemId).ThenBy(g => g.Key.Unit)
            .ThenBy(g => g.Key.SourceStatus == PurchaseStatuses.Confirmed ? 0 : 1)
            .ThenBy(g => g.Key.SourceStatus).Select(g =>
            {
                var provisional = g.Key.SourceStatus != PurchaseStatuses.Confirmed;
                var ordered = g.Sum(l => l.QtyOrdered);
                var cancelled = g.Sum(l => l.QtyCancelled);
                var received = g.Sum(l => l.QtyReceived);
                decimal Commit(decimal qty, decimal total, decimal ord) =>
                    ord == 0 ? 0m : decimal.Round(total * Math.Max(0m, qty) / ord, 2, MidpointRounding.AwayFromZero);
                var open = provisional ? 0m : g.Sum(l => Math.Max(0m, l.QtyOrdered - l.QtyCancelled - l.QtyReceived));
                var openValue = provisional ? 0m : g.Sum(l => Commit(l.QtyOrdered - l.QtyCancelled - l.QtyReceived, l.TotalAmount, l.QtyOrdered));
                var orderedValue = provisional ? 0m : g.Sum(l => Commit(l.QtyOrdered - l.QtyCancelled, l.TotalAmount, l.QtyOrdered));
                return new PurchaseMeasureRow(
                    g.Key.CurrencyCode == null ? "" : codes.GetValueOrDefault(g.Key.CurrencyCode.Value, ""),
                    items.GetValueOrDefault(g.Key.ItemId, "Brak kartoteki"),
                    g.Key.Unit == null ? "Brak jednostki" : units.GetValueOrDefault(g.Key.Unit.Value, "Brak jednostki"),
                    g.Key.SourceStatus, ordered, cancelled, received, open, openValue, orderedValue,
                    provisional ? g.Sum(l => l.TotalAmount) : null);
            }).ToList();
    }
}
