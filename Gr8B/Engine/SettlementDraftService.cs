using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record DraftLineInput(long FulfillmentLineId, decimal Qty);

public sealed record CreateDraftCommand(
    string DataAreaId, long OrderId, Guid RequestKey, DateOnly ProposedDate, string? Notes,
    IReadOnlyList<DraftLineInput> Lines, long EmployeeId, string Account);

public sealed record DraftResult(FulfillmentOutcome Outcome, long? DraftId, string? DraftNumber, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is FulfillmentOutcome.Confirmed or FulfillmentOutcome.Repeated;
}

/// <summary>Ilość z wpisu realizacji dostępna do rozliczenia: zaakceptowana (po odwróceniach) − zajęta przez zatwierdzone rozliczenia.</summary>
public sealed record SettleableLine(long FulfillmentLineId, long OrderLineId, int LineNumber, int FulfillmentNo, DateOnly ActualDate, string Kind, decimal Accepted, decimal Allocated)
{
    public decimal Available => Math.Max(0m, Accepted - Allocated);
}

public interface ISettlementDraftService
{
    Task<IReadOnlyList<SettleableLine>> SettleableAsync(string dataAreaId, long orderId, CancellationToken ct = default);
    Task<DraftResult> CreateAsync(CreateDraftCommand command, CancellationToken ct = default);
}

/// <summary>
/// TSK-033 / OP-06: szkic rozliczenia z zaakceptowanych realizacji jednego zamówienia. Szkic niczego nie zajmuje; dostępność
/// jest informacją na czas odczytu i zostanie sprawdzona ponownie przy zatwierdzeniu. Ceny i rabaty pochodzą z ostatniego
/// potwierdzenia zamówienia, a kwota nie jest wpisywana ręcznie. Szkic można tworzyć także na profilu niezatwierdzonym —
/// zatwierdzenie i eksport pozostają za bramką P06.
/// </summary>
public sealed class SettlementDraftService : ISettlementDraftService
{
    public const string NumberCode = "SDR";

    private readonly AppDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly IFulfillmentAllocationReader _allocations;

    public SettlementDraftService(AppDbContext db, INumberSequenceService numbers, IFulfillmentAllocationReader? allocations = null)
    {
        _db = db;
        _numbers = numbers;
        _allocations = allocations ?? new NoAllocationReader();
    }

    private static DraftResult Fail(FulfillmentOutcome outcome, params string[] errors) => new(outcome, null, null, errors);

    public async Task<IReadOnlyList<SettleableLine>> SettleableAsync(string dataAreaId, long orderId, CancellationToken ct = default)
    {
        var exists = await _db.SalesOrders.InCompany(dataAreaId).AnyAsync(o => o.RecId == orderId, ct);
        if (!exists) return Array.Empty<SettleableLine>();
        var lines = await _db.SalesFulfillmentLines.AsNoTracking()
            .Where(l => l.Fulfillment.SalesOrderRecId == orderId)
            .Select(l => new { l.RecId, l.SalesOrderLineRecId, l.Qty, l.Kind, l.Fulfillment.FulfillmentNo, l.Fulfillment.ActualDate }).ToListAsync(ct);
        var ids = lines.Select(l => l.RecId).ToList();
        var reversed = await _db.SalesFulfillmentReversals.AsNoTracking().Where(r => ids.Contains(r.FulfillmentLineRecId))
            .GroupBy(r => r.FulfillmentLineRecId).Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) }).ToDictionaryAsync(x => x.Key, x => x.Qty, ct);
        var allocated = await _allocations.AllocatedQtyAsync(ids, ct);
        var numbers = await _db.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == orderId).ToDictionaryAsync(l => l.RecId, l => l.LineNumber, ct);
        return lines.OrderBy(l => l.FulfillmentNo).ThenBy(l => numbers.GetValueOrDefault(l.SalesOrderLineRecId))
            .Select(l => new SettleableLine(l.RecId, l.SalesOrderLineRecId, numbers.GetValueOrDefault(l.SalesOrderLineRecId), l.FulfillmentNo, l.ActualDate, l.Kind,
                l.Qty - reversed.GetValueOrDefault(l.RecId), allocated.GetValueOrDefault(l.RecId))).ToList();
    }

    public async Task<DraftResult> CreateAsync(CreateDraftCommand cmd, CancellationToken ct = default)
    {
        var order = await _db.SalesOrders.AsNoTracking().InCompany(cmd.DataAreaId).FirstOrDefaultAsync(o => o.RecId == cmd.OrderId, ct);
        if (order == null)
            return Fail(FulfillmentOutcome.NotFound, "Zamówienie nie istnieje w tej spółce.");
        var again = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
        if (again != null)
            return new(FulfillmentOutcome.Repeated, again.RecId, again.DraftNumber, Array.Empty<string>());

        var errors = new List<string>();
        if (cmd.Lines.Count == 0) errors.Add("Wybierz co najmniej jedną realizację do rozliczenia.");
        foreach (var dup in cmd.Lines.GroupBy(l => l.FulfillmentLineId).Where(g => g.Count() > 1))
            errors.Add($"Wpis realizacji {dup.Key} występuje w szkicu więcej niż raz.");
        foreach (var l in cmd.Lines)
        {
            if (l.Qty <= 0) errors.Add($"Wpis realizacji {l.FulfillmentLineId}: ilość musi być dodatnia.");
            else if (decimal.Round(l.Qty, 4) != l.Qty) errors.Add($"Wpis realizacji {l.FulfillmentLineId}: ilość może mieć najwyżej 4 miejsca po przecinku.");
        }
        if (errors.Count > 0)
            return new(FulfillmentOutcome.Invalid, null, null, errors);

        var confirmedStatus = await _db.SalesOrderStatuses.AsNoTracking()
            .Where(s => s.StatusCode == OrderStatusCodes.Confirmed && s.IsActive).Select(s => (long?)s.RecId).FirstOrDefaultAsync(ct);
        if (confirmedStatus == null || order.SalesOrderStatus != confirmedStatus)
            return Fail(FulfillmentOutcome.Invalid, "Rozliczenie można przygotować tylko dla potwierdzonego zamówienia (nie roboczego ani otwartego do zmiany warunków).");
        var terms = await _db.SalesOrderConfirmations.AsNoTracking().Include(c => c.Lines)
            .Where(c => c.SalesOrderRecId == cmd.OrderId).OrderByDescending(c => c.VersionNo).FirstOrDefaultAsync(ct);
        if (terms == null)
            return Fail(FulfillmentOutcome.Invalid, "Zamówienie nie ma potwierdzonych warunków handlowych.");

        var settleable = (await SettleableAsync(cmd.DataAreaId, cmd.OrderId, ct)).ToDictionary(s => s.FulfillmentLineId);
        var drafted = new List<SettlementDraftLine>();
        foreach (var input in cmd.Lines)
        {
            if (!settleable.TryGetValue(input.FulfillmentLineId, out var source))
            {
                errors.Add($"Wpis realizacji {input.FulfillmentLineId} nie należy do tego zamówienia.");
                continue;
            }
            var label = $"Pozycja {source.LineNumber}, realizacja #{source.FulfillmentNo}: ";
            if (input.Qty > source.Available)
            {
                errors.Add(label + $"ilość {input.Qty:0.####} przekracza dostępną do rozliczenia {source.Available:0.####}.");
                continue;
            }
            var snapshot = terms.Lines.FirstOrDefault(l => l.SalesOrderLineRecId == source.OrderLineId);
            if (snapshot == null || snapshot.Qty <= 0)
            {
                errors.Add(label + "pozycja nie ma potwierdzonych warunków handlowych.");
                continue;
            }
            // Udział w kwocie pozycji wg ilości; wstępnie, do czasu zatwierdzonego profilu kalkulacji (P06).
            var net = decimal.Round(snapshot.TotalLineAmount * input.Qty / snapshot.Qty, 2, MidpointRounding.AwayFromZero);
            drafted.Add(new SettlementDraftLine
            {
                SalesOrderLineRecId = source.OrderLineId, FulfillmentLineRecId = source.FulfillmentLineId, Qty = input.Qty,
                SalesPrice = snapshot.SalesPrice, DiscountPercentage = snapshot.DiscountPercentage, NetAmount = net
            });
        }
        if (errors.Count > 0)
            return new(FulfillmentOutcome.Invalid, null, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            string number;
            try
            {
                number = await _numbers.GetNextNumberAsync(NumberCode, cmd.DataAreaId, cmd.EmployeeId, ct);
            }
            catch (NumberSequenceException ex)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(FulfillmentOutcome.Invalid, ex.Message);
            }
            var draft = new SettlementDraft
            {
                DataAreaId = cmd.DataAreaId, DraftNumber = number, SalesOrderRecId = cmd.OrderId, ProjectRecId = terms.ProjectRecId, CustId = terms.CustId,
                CurrencyCode = terms.CurrencyCode, ConfirmationVersionNo = terms.VersionNo, RequestKey = cmd.RequestKey, ProposedDate = cmd.ProposedDate,
                Notes = string.IsNullOrWhiteSpace(cmd.Notes) ? null : cmd.Notes.Trim(), NetAmount = drafted.Sum(l => l.NetAmount), CreatedDateTime = DateTime.UtcNow,
                CreatedByEmployeeId = cmd.EmployeeId, CreatedByAccount = cmd.Account, Lines = drafted
            };
            _db.SettlementDrafts.Add(draft);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(FulfillmentOutcome.Confirmed, draft.RecId, number, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
            return winner != null
                ? new(FulfillmentOutcome.Repeated, winner.RecId, winner.DraftNumber, Array.Empty<string>())
                : Fail(FulfillmentOutcome.Conflict, "Szkic został zmieniony równolegle. Odśwież stronę i ponów operację.");
        }
    }

    private Task<SettlementDraft?> FindByKeyAsync(long orderId, Guid key, CancellationToken ct)
        => _db.SettlementDrafts.AsNoTracking().FirstOrDefaultAsync(d => d.SalesOrderRecId == orderId && d.RequestKey == key, ct);
}
