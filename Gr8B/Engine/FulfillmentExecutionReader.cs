using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>Zaakceptowana ilość pozycji z dziennika realizacji pomniejszona o odwrócenia (TSK-032).</summary>
public sealed class FulfillmentExecutionReader : IOrderExecutionReader
{
    private readonly AppDbContext _db;

    public FulfillmentExecutionReader(AppDbContext db) => _db = db;

    public async Task<IReadOnlyDictionary<long, decimal>> AcceptedQtyAsync(IReadOnlyCollection<long> orderLineIds, CancellationToken ct = default)
    {
        var ids = orderLineIds.ToList();
        var confirmed = await _db.SalesFulfillmentLines.AsNoTracking().Where(l => ids.Contains(l.SalesOrderLineRecId))
            .GroupBy(l => l.SalesOrderLineRecId).Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);
        var reversed = await _db.SalesFulfillmentReversals.AsNoTracking().Where(r => ids.Contains(r.FulfillmentLine.SalesOrderLineRecId))
            .GroupBy(r => r.FulfillmentLine.SalesOrderLineRecId).Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);
        return confirmed.ToDictionary(x => x.Key, x => x.Value - reversed.GetValueOrDefault(x.Key));
    }
}
