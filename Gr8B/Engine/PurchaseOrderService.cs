using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record PurchaseHeaderInput(long VendorId, long ProjectId, long CurrencyId, DateOnly? DeliveryDate, string? Description, string? Memo);

/// <summary>Pozycja zakupu. <c>LineId</c> wskazuje istniejącą pozycję (zachowuje historię); null = nowa pozycja.</summary>
public sealed record PurchaseLineInput(long? LineId, long ItemId, decimal Qty, decimal Price, decimal DiscountPercent, decimal DiscountAmount, long? SourceSalesLineId, DateOnly? DeliveryDate);

public sealed record SavePurchaseCommand(
    string DataAreaId, long? OrderId, uint Version, Guid RequestKey, PurchaseHeaderInput Header, IReadOnlyList<PurchaseLineInput> Lines, long EmployeeId, string Account);

public sealed record ConfirmPurchaseCommand(string DataAreaId, long OrderId, uint Version, Guid RequestKey, DateOnly ConfirmationDate, string? Notes, long EmployeeId, string Account);

public sealed record PurchaseActionCommand(string DataAreaId, long OrderId, uint Version, string? Reason, long EmployeeId, string Account, long? LineId = null, decimal? Qty = null);

public sealed record PurchaseResult(WorkOrderOutcome Outcome, long? OrderId, string? Number, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is WorkOrderOutcome.Ok or WorkOrderOutcome.Repeated;
}

/// <summary>Zapotrzebowanie projektu: pozycja potwierdzonego zamówienia sprzedaży i dotychczasowe przypisania zakupów.</summary>
public sealed record PurchaseDemand(long SalesOrderLineId, string Label, decimal Demand, decimal Assigned, IReadOnlyList<string> Assignments)
{
    public decimal Available => Math.Max(0m, Demand - Assigned);
}

public interface IPurchaseOrderService
{
    Task<IReadOnlyList<PurchaseDemand>> DemandAsync(string dataAreaId, long projectId, long? excludePurchaseOrderId = null, CancellationToken ct = default);
    Task<PurchaseResult> SaveAsync(SavePurchaseCommand command, CancellationToken ct = default);
    Task<PurchaseResult> ConfirmAsync(ConfirmPurchaseCommand command, CancellationToken ct = default);
    Task<PurchaseResult> ReopenAsync(PurchaseActionCommand command, CancellationToken ct = default);
    Task<PurchaseResult> CancelRemainderAsync(PurchaseActionCommand command, CancellationToken ct = default);
    Task<PurchaseResult> CancelDraftAsync(PurchaseActionCommand command, CancellationToken ct = default);
}

/// <summary>
/// US-022: zamówienia zakupu projektu. Dostawca, projekt (ta sama spółka), waluta, kartoteka, jednostka i zapotrzebowanie są
/// jawnymi relacjami. Zapotrzebowanie to pozycja potwierdzonego zamówienia sprzedaży tego projektu; łączna ilość zleconych
/// zakupów nie przekroczy zapotrzebowania (kontrola po blokadzie zamówienia sprzedaży). Potwierdzenie zapisuje niezmienną
/// migawkę warunków; zmiana idzie przez ponowne otwarcie i kolejną wersję. Anulować można tylko niewykonaną część.
/// Zakup nie księguje faktury i nie zmienia ilości rozliczalnej sprzedaży.
/// </summary>
public sealed class PurchaseOrderService : IPurchaseOrderService
{
    public const string NumberCode = "PUR";
    private const int CancelledSalesLineStatus = SalesOrderConfirmationService.CancelledLineStatus;

    private readonly AppDbContext _db;
    private readonly INumberSequenceService _numbers;

    public PurchaseOrderService(AppDbContext db, INumberSequenceService numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    private static PurchaseResult Fail(WorkOrderOutcome outcome, params string[] errors) => new(outcome, null, null, errors);

    public static decimal LineTotal(decimal qty, decimal price, decimal discountPercent, decimal discountAmount)
        => decimal.Round(qty * price * (1 - discountPercent / 100m) - discountAmount, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Zapotrzebowanie projektu i jego rezerwacje. Rezerwacja zakupu dla pozycji sprzedaży to większa z dwóch ilości:
    /// potwierdzonej (niewykonana część ostatniej migawki, po anulowaniach) i proponowanej (bieżące pozycje szkicu lub zmiany
    /// warunków). Zmniejszenie albo przeniesienie zakupu w zmianie warunków nie zwalnia więc ilości przed kolejnym
    /// potwierdzeniem lub anulowaniem, a zwiększenie rezerwuje ją od razu.
    /// </summary>
    public async Task<IReadOnlyList<PurchaseDemand>> DemandAsync(string dataAreaId, long projectId, long? excludePurchaseOrderId = null, CancellationToken ct = default)
    {
        var confirmedStatus = await _db.SalesOrderStatuses.AsNoTracking().Where(s => s.StatusCode == OrderStatusCodes.Confirmed).Select(s => (long?)s.RecId).FirstOrDefaultAsync(ct);
        var sales = await _db.SalesOrderLines.AsNoTracking()
            .Where(l => l.SalesOrder.DataAreaId == dataAreaId && l.SalesOrder.ProjId == projectId && l.SalesOrder.SalesOrderStatus == confirmedStatus
                        && l.SalesLineStatus != CancelledSalesLineStatus)
            .OrderBy(l => l.SalesOrder.SalesOrderId).ThenBy(l => l.LineNumber)
            .Select(l => new { l.RecId, Order = l.SalesOrder.SalesOrderId, l.LineNumber, Item = l.Item.ItemId, l.Qty, l.QtyCancelled }).ToListAsync(ct);
        var reservations = await ReservationsAsync(dataAreaId, sales.Select(s => s.RecId).ToList(), excludePurchaseOrderId, null, ct);
        return sales.Select(s =>
        {
            var mine = reservations.Where(a => a.Source == s.RecId && a.Reserved > 0).ToList();
            return new PurchaseDemand(s.RecId, $"{s.Order} / poz. {s.LineNumber} ({s.Item})", s.Qty - s.QtyCancelled, mine.Sum(a => a.Reserved),
                mine.Select(a => $"{a.Number}: {a.Reserved:0.####}").ToList());
        }).ToList();
    }

    private sealed record Reservation(long Order, string Number, long Source, decimal Confirmed, decimal Proposed)
    {
        public decimal Reserved => Math.Max(Confirmed, Proposed);
    }

    /// <summary>Rezerwacje zakupów (bez anulowanych) wobec podanych pozycji sprzedaży; opcjonalnie bez jednego zamówienia lub tylko dla jednego.</summary>
    private async Task<List<Reservation>> ReservationsAsync(string dataAreaId, IReadOnlyCollection<long> sourceIds, long? excludeOrder, long? onlyOrder, CancellationToken ct)
    {
        if (sourceIds.Count == 0) return new();
        var proposed = await _db.PurchOrderLines.AsNoTracking()
            .Where(p => p.PurchOrder.DataAreaId == dataAreaId && p.RefSalesOrderLine != null && sourceIds.Contains(p.RefSalesOrderLine.Value)
                        && p.PurchOrder.PurchOrderStatus != PurchaseStatuses.Cancelled
                        && (excludeOrder == null || p.PurchOrderId != excludeOrder) && (onlyOrder == null || p.PurchOrderId == onlyOrder))
            .Select(p => new { Order = p.PurchOrderId, Number = p.PurchOrder.PurchOrderId, Source = p.RefSalesOrderLine!.Value, Open = (p.QtyOrdered ?? 0m) - p.QtyCancelled })
            .ToListAsync(ct);
        var confirmed = await _db.PurchOrderConfirmationLines.AsNoTracking()
            .Where(l => l.Confirmation.DataAreaId == dataAreaId && l.SourceSalesOrderLineRecId != null && sourceIds.Contains(l.SourceSalesOrderLineRecId.Value)
                        && !_db.PurchOrderConfirmations.Any(c => c.PurchOrderRecId == l.Confirmation.PurchOrderRecId && c.VersionNo > l.Confirmation.VersionNo)
                        && (excludeOrder == null || l.Confirmation.PurchOrderRecId != excludeOrder) && (onlyOrder == null || l.Confirmation.PurchOrderRecId == onlyOrder))
            .Join(_db.PurchOrderLines, l => l.PurchOrderLineRecId, p => p.RecId, (l, p) => new
            {
                Order = l.Confirmation.PurchOrderRecId, Number = l.Confirmation.PurchOrderNumber, Source = l.SourceSalesOrderLineRecId!.Value,
                Open = l.Qty - p.QtyCancelled, Status = p.PurchOrder.PurchOrderStatus
            })
            .Where(x => x.Status != PurchaseStatuses.Cancelled)
            .ToListAsync(ct);
        return proposed.Select(p => (p.Order, p.Number, p.Source)).Concat(confirmed.Select(c => (c.Order, c.Number, c.Source))).Distinct()
            .Select(k => new Reservation(k.Order, k.Number, k.Source,
                Math.Max(0m, confirmed.Where(c => c.Order == k.Order && c.Source == k.Source).Sum(c => c.Open)),
                Math.Max(0m, proposed.Where(p => p.Order == k.Order && p.Source == k.Source).Sum(p => p.Open))))
            .ToList();
    }

    public async Task<PurchaseResult> SaveAsync(SavePurchaseCommand cmd, CancellationToken ct = default)
    {
        if (cmd.OrderId == null)
        {
            var again = await _db.PurchOrders.AsNoTracking().InCompany(cmd.DataAreaId).FirstOrDefaultAsync(o => o.RequestKey == cmd.RequestKey, ct);
            if (again != null)
                return new(WorkOrderOutcome.Repeated, again.RecId, again.PurchOrderId, Array.Empty<string>());
        }
        var errors = new List<string>();
        await ValidateHeaderAsync(cmd.DataAreaId, cmd.Header, errors, ct);
        var itemInfo = await ValidateLinesAsync(cmd, errors, ct);
        if (errors.Count > 0)
            return new(WorkOrderOutcome.Invalid, null, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // Blokady zamówień sprzedaży (w stałej kolejności), potem kontrola przypisań i zapis są atomowe.
            foreach (var salesOrderId in itemInfo.SalesOrderIds.OrderBy(x => x))
                await OrderLocks.LockAsync(_db, salesOrderId, ct);

            PurchOrder order;
            var existingLines = new List<PurchOrderLine>();
            var historicalLines = new HashSet<long>();
            if (cmd.OrderId == null)
            {
                string number;
                try { number = await _numbers.GetNextNumberAsync(NumberCode, cmd.DataAreaId, cmd.EmployeeId, ct); }
                catch (NumberSequenceException ex)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, ex.Message);
                }
                order = new PurchOrder
                {
                    DataAreaId = cmd.DataAreaId, PurchOrderId = number, RequestKey = cmd.RequestKey, PurchOrderStatus = PurchaseStatuses.Draft,
                    CreatedDate = DateTime.UtcNow, CreatedByEmployeeId = cmd.EmployeeId, CreatedByAccount = cmd.Account
                };
                _db.PurchOrders.Add(order);
            }
            else
            {
                // Przyjęcia, odwrócenia oraz anulowania używają tej samej blokady nagłówka.
                if (!await _db.PurchOrders.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(o => o.RecId == cmd.OrderId, ct))
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.NotFound, "Zamówienie zakupu nie istnieje w tej spółce.");
                }
                await PurchOrderLocks.LockAsync(_db, cmd.OrderId.Value, ct);
                order = (await _db.PurchOrders.InCompany(cmd.DataAreaId).Include(o => o.Lines).FirstOrDefaultAsync(o => o.RecId == cmd.OrderId, ct))!;
                if (order == null)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.NotFound, "Zamówienie zakupu nie istnieje w tej spółce.");
                }
                if (order.PurchOrderStatus is not (PurchaseStatuses.Draft or PurchaseStatuses.Revision))
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, "Treść zamówienia można zmieniać tylko w stanie roboczym lub po ponownym otwarciu warunków.");
                }
                if (order.Version != cmd.Version)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
                }
                _db.Entry(order).Property(o => o.Version).OriginalValue = cmd.Version;
                existingLines = order.Lines.ToList();
                var receivedLineIds = await _db.PurchOrderReceipts.AsNoTracking()
                    .Where(r => r.DataAreaId == cmd.DataAreaId && r.PurchOrderRecId == order.RecId)
                    .Select(r => r.PurchOrderLineRecId).Distinct().ToListAsync(ct);
                historicalLines.UnionWith(receivedLineIds);
                historicalLines.UnionWith(existingLines.Where(l => (l.QtyRecieved ?? 0m) > 0m || l.QtyCancelled > 0m).Select(l => l.RecId));
                if (historicalLines.Count > 0 &&
                    (order.ProjId != cmd.Header.ProjectId || order.VendId != cmd.Header.VendorId || order.CurrencyCode != cmd.Header.CurrencyId))
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, "Zamówienie ma historię przyjęć lub anulowań. Zmiana projektu, dostawcy lub waluty wymaga osobnego zamówienia.");
                }
            }

            var h = cmd.Header;
            order.VendId = h.VendorId; order.ProjId = h.ProjectId; order.CurrencyCode = h.CurrencyId;
            order.DeliveryDate = h.DeliveryDate?.ToDateTime(TimeOnly.MinValue);
            order.Description = Clean(h.Description); order.Memo = Clean(h.Memo);

            var lineErrors = new List<string>();
            var byId = existingLines.ToDictionary(l => l.RecId);
            var keep = new HashSet<long>();
            var nextNo = existingLines.Count == 0 ? 1 : existingLines.Max(l => l.LineNumber) + 1;
            foreach (var input in cmd.Lines)
            {
                var item = itemInfo.Items[input.ItemId];
                PurchOrderLine line;
                if (input.LineId != null)
                {
                    if (!byId.TryGetValue(input.LineId.Value, out line!))
                    {
                        lineErrors.Add($"Pozycja {input.LineId} nie należy do tego zamówienia.");
                        continue;
                    }
                    keep.Add(line.RecId);
                    if (historicalLines.Contains(line.RecId) &&
                        (line.ItemId != input.ItemId || line.RefSalesOrderLine != input.SourceSalesLineId))
                    {
                        lineErrors.Add($"Pozycja {line.LineNumber} ma historię przyjęć lub anulowań. Nie można zmienić kartoteki, jednostki ani źródła.");
                        continue;
                    }
                    var floor = (line.QtyRecieved ?? 0m) + line.QtyCancelled;
                    if (input.Qty < floor)
                    {
                        lineErrors.Add($"Pozycja {line.LineNumber}: ilość {input.Qty:0.####} jest mniejsza niż przyjęta i anulowana ({floor:0.####}).");
                        continue;
                    }
                }
                else
                {
                    line = new PurchOrderLine { LineNumber = nextNo++, PurchOrder = order, QtyRecieved = 0m };
                    order.Lines.Add(line);
                }
                line.ItemId = input.ItemId;
                // Jeżeli kartoteka zmieniła jednostkę, historyczna pozycja zachowuje tę, w której wykonano przyjęcie.
                if (line.RecId == 0 || !historicalLines.Contains(line.RecId))
                    line.Unit = item.UnitId;
                line.QtyOrdered = input.Qty; line.Price = input.Price;
                line.DiscountPercentage = input.DiscountPercent; line.DiscountAmount = input.DiscountAmount;
                line.TotalAmount = LineTotal(input.Qty, input.Price, input.DiscountPercent, input.DiscountAmount);
                line.RefSalesOrderLine = input.SourceSalesLineId;
                line.DeliveryDate = input.DeliveryDate?.ToDateTime(TimeOnly.MinValue);
                line.PurchOrderLineStatus = 0;
            }
            foreach (var gone in existingLines.Where(l => !keep.Contains(l.RecId)))
            {
                if (order.PurchOrderStatus != PurchaseStatuses.Draft || (gone.QtyRecieved ?? 0m) > 0 || gone.QtyCancelled > 0)
                    lineErrors.Add($"Pozycja {gone.LineNumber} nie może zostać usunięta po potwierdzeniu; anuluj jej niewykonaną część.");
                else
                    _db.PurchOrderLines.Remove(gone);
            }

            // Kontrola nadmiernego zlecenia względem zapotrzebowania (inne zamówienia + ta zmiana), już po blokadzie zamówień
            // sprzedaży: stan zamówienia, projekt i anulowanie źródła sprawdzamy ponownie, bo mogły się zmienić od walidacji.
            var demand = (await DemandAsync(cmd.DataAreaId, h.ProjectId, cmd.OrderId, ct)).ToDictionary(d => d.SalesOrderLineId);
            // Zamówienie w zmianie warunków nadal rezerwuje ilość swojego ostatniego potwierdzenia.
            var own = cmd.OrderId == null ? new List<Reservation>()
                : await ReservationsAsync(cmd.DataAreaId, itemInfo.SourceIds, null, cmd.OrderId, ct);
            var cancelledById = existingLines.ToDictionary(l => l.RecId, l => l.QtyCancelled);
            foreach (var group in cmd.Lines.Where(l => l.SourceSalesLineId != null).GroupBy(l => l.SourceSalesLineId!.Value))
            {
                if (!demand.TryGetValue(group.Key, out var d))
                {
                    lineErrors.Add($"Zapotrzebowanie {group.Key} nie jest już dostępne w tym projekcie: zamówienie sprzedaży nie jest potwierdzone, "
                                   + "pozycja została anulowana albo należy do innego projektu. Odśwież stronę.");
                    continue;
                }
                var proposedQty = group.Sum(l => l.Qty - (l.LineId != null ? cancelledById.GetValueOrDefault(l.LineId.Value) : 0m));
                var requested = Math.Max(proposedQty, own.Where(r => r.Source == group.Key).Sum(r => r.Confirmed));
                if (d.Assigned + requested > d.Demand)
                    lineErrors.Add($"Zapotrzebowanie {d.Label}: {d.Demand:0.####}, już zlecono {d.Assigned:0.####}"
                                   + (d.Assignments.Count > 0 ? $" ({string.Join("; ", d.Assignments)})" : "")
                                   + $", a ta zmiana dodaje {requested:0.####} — przekroczenie.");
            }
            if (lineErrors.Count > 0)
            {
                await tx.RollbackAsync(CancellationToken.None);
                _db.ChangeTracker.Clear();
                return new(WorkOrderOutcome.Invalid, null, null, lineErrors);
            }

            if (cmd.OrderId != null)
                // Także edycja samych pozycji zmienia wersję dokumentu.
                _db.Entry(order).Property(o => o.Description).IsModified = true;

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.PurchOrderId, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = cmd.OrderId == null ? await _db.PurchOrders.AsNoTracking().InCompany(cmd.DataAreaId).FirstOrDefaultAsync(o => o.RequestKey == cmd.RequestKey, ct) : null;
            return winner != null
                ? new(WorkOrderOutcome.Repeated, winner.RecId, winner.PurchOrderId, Array.Empty<string>())
                : Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione równolegle. Odśwież stronę i ponów operację.");
        }
    }

    private sealed record ItemRef(long UnitId);
    private sealed record LineContext(Dictionary<long, ItemRef> Items, List<long> SourceIds, List<long> SalesOrderIds);

    private async Task ValidateHeaderAsync(string dataAreaId, PurchaseHeaderInput h, List<string> errors, CancellationToken ct)
    {
        if (!await _db.VendTables.AsNoTracking().AnyAsync(v => v.RecId == h.VendorId, ct)) errors.Add("Dostawca nie istnieje.");
        var project = await _db.ProjTables.AsNoTracking().InCompany(dataAreaId).Where(p => p.RecId == h.ProjectId).Select(p => new { p.IsActive }).FirstOrDefaultAsync(ct);
        if (project == null) errors.Add("Projekt nie istnieje w tej spółce.");
        else if (!project.IsActive) errors.Add("Projekt jest nieaktywny.");
        if (!await _db.CurrencyTables.AsNoTracking().AnyAsync(c => c.RecId == h.CurrencyId, ct)) errors.Add("Waluta nie istnieje.");
    }

    private async Task<LineContext> ValidateLinesAsync(SavePurchaseCommand cmd, List<string> errors, CancellationToken ct)
    {
        var items = new Dictionary<long, ItemRef>();
        var sourceIds = new List<long>();
        var salesOrderIds = new List<long>();
        if (cmd.Lines.Count == 0) errors.Add("Dodaj co najmniej jedną pozycję.");
        var itemIds = cmd.Lines.Select(l => l.ItemId).Distinct().ToList();
        var found = await _db.InventTables.AsNoTracking().InCompany(cmd.DataAreaId).Where(i => itemIds.Contains(i.RecId) && i.IsActive).Select(i => new { i.RecId, i.UnitId }).ToListAsync(ct);
        foreach (var f in found) items[f.RecId] = new ItemRef(f.UnitId);

        var sources = new Dictionary<long, (string DataAreaId, long? ProjId, long Status, int LineStatus)>();
        var srcIds = cmd.Lines.Where(l => l.SourceSalesLineId != null).Select(l => l.SourceSalesLineId!.Value).Distinct().ToList();
        foreach (var s in await _db.SalesOrderLines.AsNoTracking().Where(l => srcIds.Contains(l.RecId))
                     .Select(l => new { l.RecId, l.SalesOrder.DataAreaId, l.SalesOrder.ProjId, l.SalesOrder.SalesOrderStatus, l.SalesLineStatus, l.SalesOrderId }).ToListAsync(ct))
        {
            sources[s.RecId] = (s.DataAreaId, s.ProjId, s.SalesOrderStatus, s.SalesLineStatus ?? 0);
            salesOrderIds.Add(s.SalesOrderId);
        }
        var confirmedStatus = await _db.SalesOrderStatuses.AsNoTracking().Where(s => s.StatusCode == OrderStatusCodes.Confirmed).Select(s => (long?)s.RecId).FirstOrDefaultAsync(ct);

        var n = 0;
        foreach (var l in cmd.Lines)
        {
            n++;
            var label = $"Pozycja {n}: ";
            if (!items.ContainsKey(l.ItemId)) errors.Add(label + "kartoteka nie istnieje lub jest nieaktywna.");
            if (l.Qty <= 0) errors.Add(label + "ilość musi być dodatnia.");
            else if (decimal.Round(l.Qty, 4) != l.Qty) errors.Add(label + "ilość może mieć najwyżej 4 miejsca po przecinku.");
            if (l.Price < 0 || decimal.Round(l.Price, 4) != l.Price) errors.Add(label + "cena musi być nieujemna, najwyżej 4 miejsca po przecinku.");
            if (l.DiscountPercent is < 0 or > 100) errors.Add(label + "rabat procentowy musi mieścić się w 0–100.");
            if (l.DiscountAmount < 0) errors.Add(label + "rabat kwotowy nie może być ujemny.");
            else if (l.Qty > 0 && l.Price >= 0 && LineTotal(l.Qty, l.Price, Math.Clamp(l.DiscountPercent, 0, 100), l.DiscountAmount) < 0) errors.Add(label + "rabat przekracza wartość pozycji.");
            if (l.SourceSalesLineId != null)
            {
                if (!sources.TryGetValue(l.SourceSalesLineId.Value, out var s) || s.DataAreaId != cmd.DataAreaId)
                    errors.Add(label + "zapotrzebowanie nie istnieje w tej spółce.");
                else if (s.ProjId != cmd.Header.ProjectId) errors.Add(label + "zapotrzebowanie należy do innego projektu.");
                else if (s.Status != confirmedStatus) errors.Add(label + "zapotrzebowanie pochodzi z zamówienia, które nie jest potwierdzone.");
                else if (s.LineStatus == CancelledSalesLineStatus) errors.Add(label + "zapotrzebowanie jest anulowane.");
                else sourceIds.Add(l.SourceSalesLineId.Value);
            }
        }
        foreach (var dup in cmd.Lines.Where(l => l.LineId != null).GroupBy(l => l.LineId).Where(g => g.Count() > 1))
            errors.Add($"Pozycja {dup.Key} występuje więcej niż raz.");
        return new LineContext(items, sourceIds.Distinct().ToList(), salesOrderIds.Distinct().ToList());
    }

    public async Task<PurchaseResult> ConfirmAsync(ConfirmPurchaseCommand cmd, CancellationToken ct = default)
    {
        var order = await _db.PurchOrders.InCompany(cmd.DataAreaId).Include(o => o.Lines).FirstOrDefaultAsync(o => o.RecId == cmd.OrderId, ct);
        if (order == null)
            return Fail(WorkOrderOutcome.NotFound, "Zamówienie zakupu nie istnieje w tej spółce.");
        var again = await _db.PurchOrderConfirmations.AsNoTracking().FirstOrDefaultAsync(c => c.PurchOrderRecId == cmd.OrderId && c.RequestKey == cmd.RequestKey, ct);
        if (again != null)
            return new(WorkOrderOutcome.Repeated, order.RecId, order.PurchOrderId, Array.Empty<string>());
        if (order.PurchOrderStatus is not (PurchaseStatuses.Draft or PurchaseStatuses.Revision))
            return Fail(WorkOrderOutcome.Invalid, "Potwierdzić można zamówienie robocze lub po ponownym otwarciu warunków.");
        if (order.Version != cmd.Version)
            return Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");

        var errors = new List<string>();
        var header = new PurchaseHeaderInput(order.VendId ?? 0, order.ProjId ?? 0, order.CurrencyCode ?? 0, null, null, null);
        await ValidateHeaderAsync(cmd.DataAreaId, header, errors, ct);
        if (order.Lines.Count == 0) errors.Add("Zamówienie nie ma pozycji.");
        foreach (var l in order.Lines.OrderBy(l => l.LineNumber))
        {
            var label = $"Pozycja {l.LineNumber}: ";
            if (l.QtyOrdered is null or <= 0 || l.Price is null) errors.Add(label + "brak ilości lub ceny.");
            else if (l.TotalAmount != LineTotal(l.QtyOrdered.Value, l.Price.Value, l.DiscountPercentage, l.DiscountAmount)) errors.Add(label + "kwota nie zgadza się z ilością, ceną i rabatem. Zapisz pozycję ponownie.");
            else if (l.QtyOrdered < (l.QtyRecieved ?? 0m) + l.QtyCancelled) errors.Add(label + "ilość jest mniejsza niż przyjęta i anulowana.");
        }
        if (errors.Count > 0)
            return new(WorkOrderOutcome.Invalid, null, null, errors);

        var items = await _db.InventTables.AsNoTracking().InCompany(order.DataAreaId).Where(i => order.Lines.Select(l => l.ItemId).Contains(i.RecId)).ToDictionaryAsync(i => i.RecId, ct);
        var units = await _db.UnitTables.AsNoTracking().ToDictionaryAsync(u => u.RecId, u => u.UnitId, ct);
        var last = await _db.PurchOrderConfirmations.AsNoTracking().Where(c => c.PurchOrderRecId == cmd.OrderId).MaxAsync(c => (int?)c.VersionNo, ct) ?? 0;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            _db.Entry(order).Property(o => o.Version).OriginalValue = cmd.Version;
            var confirmation = new PurchOrderConfirmation
            {
                DataAreaId = cmd.DataAreaId, PurchOrderRecId = order.RecId, VersionNo = last + 1, RequestKey = cmd.RequestKey, ConfirmationDate = cmd.ConfirmationDate,
                ConfirmedDateTime = DateTime.UtcNow, ConfirmedByEmployeeId = cmd.EmployeeId, ConfirmedByAccount = cmd.Account, VendId = order.VendId!.Value,
                ProjectRecId = order.ProjId!.Value, CurrencyCode = order.CurrencyCode!.Value, TotalAmount = order.Lines.Sum(l => l.TotalAmount),
                PurchOrderNumber = order.PurchOrderId, Notes = Clean(cmd.Notes),
                Lines = order.Lines.OrderBy(l => l.LineNumber).Select(l => new PurchOrderConfirmationLine
                {
                    PurchOrderLineRecId = l.RecId, LineNumber = l.LineNumber, ItemId = l.ItemId, ItemCode = items[l.ItemId].ItemId, ItemName = items[l.ItemId].ItemName ?? items[l.ItemId].ItemId,
                    UnitId = l.Unit!.Value, UnitCode = units.GetValueOrDefault(l.Unit!.Value, ""), Qty = l.QtyOrdered!.Value, Price = l.Price!.Value,
                    DiscountPercentage = l.DiscountPercentage, DiscountAmount = l.DiscountAmount, TotalAmount = l.TotalAmount, SourceSalesOrderLineRecId = l.RefSalesOrderLine
                }).ToList()
            };
            _db.PurchOrderConfirmations.Add(confirmation);
            order.PurchOrderStatus = PurchaseStatuses.Confirmed;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.PurchOrderId, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = await _db.PurchOrderConfirmations.AsNoTracking().FirstOrDefaultAsync(c => c.PurchOrderRecId == cmd.OrderId && c.RequestKey == cmd.RequestKey, ct);
            return winner != null
                ? new(WorkOrderOutcome.Repeated, order.RecId, order.PurchOrderId, Array.Empty<string>())
                : Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione równolegle. Odśwież stronę i ponów operację.");
        }
    }

    public Task<PurchaseResult> ReopenAsync(PurchaseActionCommand cmd, CancellationToken ct = default)
        => ChangeAsync(cmd, "Reopen", new[] { PurchaseStatuses.Confirmed }, PurchaseStatuses.Revision, requireLine: false, ct);

    public Task<PurchaseResult> CancelDraftAsync(PurchaseActionCommand cmd, CancellationToken ct = default)
        => ChangeAsync(cmd, "CancelDraft", new[] { PurchaseStatuses.Draft }, PurchaseStatuses.Cancelled, requireLine: false, ct);

    public Task<PurchaseResult> CancelRemainderAsync(PurchaseActionCommand cmd, CancellationToken ct = default)
        => ChangeAsync(cmd, "CancelRemainder", new[] { PurchaseStatuses.Confirmed, PurchaseStatuses.Revision }, null, requireLine: true, ct);

    private async Task<PurchaseResult> ChangeAsync(PurchaseActionCommand cmd, string action, int[] allowedFrom, int? to, bool requireLine, CancellationToken ct)
    {
        var exists = await _db.PurchOrders.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(o => o.RecId == cmd.OrderId, ct);
        if (!exists)
            return Fail(WorkOrderOutcome.NotFound, "Zamówienie zakupu nie istnieje w tej spółce.");
        var reason = string.IsNullOrWhiteSpace(cmd.Reason) ? null : cmd.Reason.Trim();
        if (reason == null)
            return Fail(WorkOrderOutcome.Invalid, "Podaj powód.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await PurchOrderLocks.LockAsync(_db, cmd.OrderId, ct);
            var order = await _db.PurchOrders.InCompany(cmd.DataAreaId).Include(o => o.Lines).SingleAsync(o => o.RecId == cmd.OrderId, ct);
            if (order.Version != cmd.Version)
            {
                await tx.RollbackAsync(CancellationToken.None);
                _db.ChangeTracker.Clear();
                return Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
            }
            if (!allowedFrom.Contains(order.PurchOrderStatus))
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, $"Operacja nie jest dozwolona dla zamówienia w stanie: {PurchaseStatuses.Label(order.PurchOrderStatus)}.");
            }
            _db.Entry(order).Property(o => o.Version).OriginalValue = cmd.Version;
            PurchOrderLine? line = null;
            if (requireLine)
            {
                line = order.Lines.FirstOrDefault(l => l.RecId == cmd.LineId);
                if (line == null)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, "Wskaż pozycję zamówienia.");
                }
                var open = (line.QtyOrdered ?? 0m) - line.QtyCancelled - (line.QtyRecieved ?? 0m);
                if (order.PurchOrderStatus == PurchaseStatuses.Revision)
                {
                    // Przeniesione z #182 (Codex): w zmianie warunków obowiązuje ostatnie potwierdzenie. Anulować można tylko
                    // jego niewykonaną część; pozycja dodana w propozycji nie ma jeszcze potwierdzonej ilości.
                    var confirmedQty = await _db.PurchOrderConfirmationLines.AsNoTracking()
                        .Where(l => l.Confirmation.PurchOrderRecId == order.RecId
                            && l.PurchOrderLineRecId == line.RecId
                            && !_db.PurchOrderConfirmations.Any(c => c.PurchOrderRecId == order.RecId
                                && c.VersionNo > l.Confirmation.VersionNo))
                        .Select(l => (decimal?)l.Qty).SingleOrDefaultAsync(ct);
                    if (confirmedQty == null)
                    {
                        await tx.RollbackAsync(CancellationToken.None);
                        return Fail(WorkOrderOutcome.Invalid, "Pozycja nie została jeszcze potwierdzona.");
                    }
                    open = Math.Min(open, confirmedQty.Value - line.QtyCancelled - (line.QtyRecieved ?? 0m));
                }
                if (cmd.Qty is null or <= 0 || decimal.Round(cmd.Qty.Value, 4) != cmd.Qty)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, "Podaj dodatnią ilość (najwyżej 4 miejsca po przecinku).");
                }
                if (cmd.Qty > open)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, $"Anulować można tylko niewykonaną część: {Math.Max(0m, open):0.####} (zamówiono {line.QtyOrdered:0.####}, przyjęto {line.QtyRecieved ?? 0m:0.####}, anulowano {line.QtyCancelled:0.####}).");
                }
                line.QtyCancelled += cmd.Qty.Value;
            }
            if (to != null) order.PurchOrderStatus = to.Value;
            _db.PurchOrderChanges.Add(new PurchOrderChange
            {
                PurchOrderRecId = order.RecId, Action = action, PurchOrderLineRecId = line?.RecId, Qty = requireLine ? cmd.Qty : null, Reason = reason,
                ChangedDateTime = DateTime.UtcNow, ChangedByEmployeeId = cmd.EmployeeId, ChangedByAccount = cmd.Account
            });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.PurchOrderId, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Zamówienie zostało zmienione przez inną osobę. Odśwież stronę i sprawdź stan.");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
