using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>Zaakceptowana ilość pozycji z dziennika realizacji (odwrócenia, TSK-032, zostaną odjęte w tym samym zapytaniu).</summary>
public sealed class FulfillmentExecutionReader : IOrderExecutionReader
{
    private readonly AppDbContext _db;

    public FulfillmentExecutionReader(AppDbContext db) => _db = db;

    public async Task<IReadOnlyDictionary<long, decimal>> AcceptedQtyAsync(IReadOnlyCollection<long> orderLineIds, CancellationToken ct = default)
    {
        var ids = orderLineIds.ToList();
        return await _db.SalesFulfillmentLines.AsNoTracking().Where(l => ids.Contains(l.SalesOrderLineRecId))
            .GroupBy(l => l.SalesOrderLineRecId).Select(g => new { g.Key, Qty = g.Sum(x => x.Qty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);
    }
}
