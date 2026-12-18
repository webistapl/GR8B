using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record ReceivePurchaseCommand(
    string DataAreaId, long OrderId, long LineId, decimal Qty, DateOnly ReceiptDate, Guid RequestKey, string? DocumentRef, string? Notes, long EmployeeId, string Account);

public sealed record ReversePurchaseReceiptCommand(string DataAreaId, long ReceiptId, string? Reason, long EmployeeId, string Account);

/// <summary>Miary zakupów projektu w jednej walucie. Ilości i zobowiązanie; bez wyceny kosztu (P08) i bez marży.</summary>
/// <summary>
/// Miary zakupów projektu dla waluty, kartoteki i jednostki. Ilości i zobowiązanie wynikają z najnowszego potwierdzenia
/// (wraz z rzeczywistymi przyjęciami i anulowaniami). <see cref="PlannedValue"/> to szkice bez potwierdzenia, a
/// <see cref="PendingChangeValue"/> to zmiana wartości w przygotowaniu (stan Zmiana warunków) względem potwierdzenia —
/// obie są informacyjne i nie są zobowiązaniem.
/// </summary>
public sealed record PurchaseMeasureRow(string Currency, string Item, string Unit, decimal OrderedQty, decimal CancelledQty, decimal ReceivedQty,
    decimal OpenQty, decimal OpenCommitment, decimal OrderedCommitment, decimal PlannedValue, decimal PendingChangeValue);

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
    /// Miary projektu rozdzielają trzy rzeczy (TSK-046):
    /// <list type="bullet">
    /// <item>zobowiązanie: najnowsze potwierdzenie każdego zamówienia (ilość, kwota, kartoteka i jednostka z migawki) pomniejszone
    /// o rzeczywiście anulowaną część; przyjęcia z pozycji. Zamówienie anulowane po potwierdzeniu zachowuje przyjętą część;</item>
    /// <item>plan: szkice nigdy niepotwierdzone (wartość bieżących pozycji, bez zobowiązania);</item>
    /// <item>zmiany w przygotowaniu: w stanie Zmiana warunków wartość bieżących pozycji minus wartość potwierdzona.</item>
    /// </list>
    /// Wartość otwarta to kwota potwierdzona × niewykonana część — zobowiązanie, nie koszt (wycena przyjęć to P08).
    /// Waluty, kartoteki i jednostki nie są sumowane między sobą.
    /// </summary>
    public async Task<IReadOnlyList<PurchaseMeasureRow>> MeasuresAsync(string dataAreaId, long projectId, CancellationToken ct = default)
    {
        var orders = await _db.PurchOrders.AsNoTracking().InCompany(dataAreaId)
            .Where(o => o.ProjId == projectId)
            .Select(o => new { o.RecId, o.PurchOrderStatus, o.CurrencyCode }).ToListAsync(ct);
        var orderIds = orders.Select(o => o.RecId).ToArray();
        var live = await _db.PurchOrderLines.AsNoTracking()
            .Where(l => orderIds.Contains(l.PurchOrderId))
            .Select(l => new { l.RecId, Order = l.PurchOrderId, l.ItemId, l.Unit, l.QtyCancelled, l.QtyRecieved, l.TotalAmount }).ToListAsync(ct);
        // Najnowsze potwierdzenie każdego zamówienia: obowiązujące warunki.
        var latest = await _db.PurchOrderConfirmations.AsNoTracking()
            .Where(c => c.DataAreaId == dataAreaId && orderIds.Contains(c.PurchOrderRecId))
            .GroupBy(c => c.PurchOrderRecId).Select(g => g.Max(c => c.RecId)).ToListAsync(ct);
        var confirmed = await _db.PurchOrderConfirmationLines.AsNoTracking()
            .Where(l => latest.Contains(l.ConfirmationRecId))
            .Select(l => new { l.Confirmation.PurchOrderRecId, l.Confirmation.CurrencyCode, l.PurchOrderLineRecId, l.ItemCode, l.UnitCode, l.Qty, l.TotalAmount })
            .ToListAsync(ct);

        var currencies = await _db.CurrencyTables.AsNoTracking().ToDictionaryAsync(c => c.RecId, c => c.CurrencyCode, ct);
        var itemIds = live.Select(l => l.ItemId).Distinct().ToArray();
        var unitIds = live.Where(l => l.Unit.HasValue).Select(l => l.Unit!.Value).Distinct().ToArray();
        var items = await _db.InventTables.AsNoTracking().Where(i => itemIds.Contains(i.RecId)).ToDictionaryAsync(i => i.RecId, i => i.ItemId, ct);
        var units = await _db.UnitTables.AsNoTracking().Where(u => unitIds.Contains(u.RecId)).ToDictionaryAsync(u => u.RecId, u => u.UnitId, ct);
        var liveById = live.ToDictionary(l => l.RecId);
        var status = orders.ToDictionary(o => o.RecId, o => o.PurchOrderStatus);
        var orderCurrency = orders.ToDictionary(o => o.RecId, o => o.CurrencyCode);
        string Currency(long? id) => id == null ? "" : currencies.GetValueOrDefault(id.Value, "");
        static decimal Share(decimal qty, decimal total, decimal ordered) => ordered == 0 ? 0m : decimal.Round(total * qty / ordered, 2, MidpointRounding.AwayFromZero);

        var acc = new Dictionary<(string Currency, string Item, string Unit), decimal[]>();
        decimal[] Row(string currency, string item, string unit)
        {
            var key = (currency, item, unit);
            if (!acc.TryGetValue(key, out var row)) acc[key] = row = new decimal[8];
            return row;
        }

        // Zobowiązanie z potwierdzenia; anulowanie i przyjęcie z rzeczywistej pozycji (anulowanie dotyczy wyłącznie niewykonanej części).
        foreach (var c in confirmed)
        {
            var line = liveById.GetValueOrDefault(c.PurchOrderLineRecId);
            var cancelled = Math.Min(c.Qty, line?.QtyCancelled ?? 0m);
            var received = Math.Min(c.Qty - cancelled, line?.QtyRecieved ?? 0m);
            var open = Math.Max(0m, c.Qty - cancelled - received);
            var r = Row(Currency(c.CurrencyCode), c.ItemCode, c.UnitCode);
            r[0] += c.Qty; r[1] += cancelled; r[2] += received; r[3] += open;
            r[4] += Share(open, c.TotalAmount, c.Qty);
            r[5] += Share(c.Qty - cancelled, c.TotalAmount, c.Qty);
        }

        var confirmedOrders = confirmed.Select(c => c.PurchOrderRecId).ToHashSet();
        var confirmedValue = confirmed.GroupBy(c => c.PurchOrderLineRecId).ToDictionary(g => g.Key, g => g.Sum(c => c.TotalAmount));
        foreach (var l in live)
        {
            var st = status[l.Order];
            if (st == PurchaseStatuses.Cancelled) continue;
            var key = (Currency(orderCurrency[l.Order]), items.GetValueOrDefault(l.ItemId, "Brak kartoteki"),
                l.Unit == null ? "Brak jednostki" : units.GetValueOrDefault(l.Unit.Value, "Brak jednostki"));
            if (!confirmedOrders.Contains(l.Order))
                Row(key.Item1, key.Item2, key.Item3)[6] += l.TotalAmount;                                         // plan (szkic)
            else if (st == PurchaseStatuses.Revision)
                Row(key.Item1, key.Item2, key.Item3)[7] += l.TotalAmount - confirmedValue.GetValueOrDefault(l.RecId); // propozycja − potwierdzone
        }
        // Pozycje potwierdzone, których nie ma w propozycji zmiany, nie występują w pętli powyżej (pozycji potwierdzonej nie można
        // usunąć), więc różnica wartości jest kompletna.

        return acc.OrderBy(kv => kv.Key.Currency).ThenBy(kv => kv.Key.Item).ThenBy(kv => kv.Key.Unit)
            .Select(kv => new PurchaseMeasureRow(kv.Key.Currency, kv.Key.Item, kv.Key.Unit,
                kv.Value[0], kv.Value[1], kv.Value[2], kv.Value[3], kv.Value[4], kv.Value[5], kv.Value[6], kv.Value[7]))
            .ToList();
    }
}
