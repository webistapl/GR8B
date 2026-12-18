using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>
/// Blokada zamówienia na czas transakcji (SELECT ... FOR UPDATE). Zapisy ilości (realizacja, odwrócenie, anulowanie reszty)
/// serializują się na wierszu zamówienia, więc sprawdzenie pozostałej ilości i zapis są atomowe także przy równoległych sesjach.
/// Blokada nie zmienia tokenu wersji (xmin) zamówienia.
/// </summary>
internal static class OrderLocks
{
    public static async Task LockAsync(AppDbContext db, long orderId, CancellationToken ct)
    {
        var entity = db.Model.FindEntityType(typeof(Gr8B.Models.SalesOrder))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM {table} WHERE \"RecId\" = {{0}} FOR UPDATE", new object[] { orderId }, ct);
    }
}

/// <summary>Blokada zlecenia pracy na czas transakcji; serializuje numerację kart i przejścia zależne od stanu zlecenia.</summary>
internal static class WorkOrderLocks
{
    public static async Task LockAsync(AppDbContext db, string dataAreaId, long workOrderId, CancellationToken ct)
    {
        var entity = db.Model.FindEntityType(typeof(Gr8B.Models.WorkOrder))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM {table} WHERE \"RecId\" = {{0}} AND \"DataAreaId\" = {{1}} FOR UPDATE", new object[] { workOrderId, dataAreaId }, ct);
    }
}

/// <summary>Blokada zamówienia zakupu na czas transakcji; serializuje zmiany ilości zamówienia, anulowanie reszty i (docelowo) przyjęcia.</summary>
internal static class PurchOrderLocks
{
    public static async Task LockAsync(AppDbContext db, long purchOrderId, CancellationToken ct)
    {
        var entity = db.Model.FindEntityType(typeof(Gr8B.Models.PurchOrder))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM {table} WHERE \"RecId\" = {{0}} FOR UPDATE", new object[] { purchOrderId }, ct);
    }
}

/// <summary>Blokada zlecenia produkcyjnego na czas transakcji; serializuje przejścia stanu i (docelowo) raportowanie wykonania.</summary>
internal static class ProductionOrderLocks
{
    public static async Task LockAsync(AppDbContext db, long productionOrderId, CancellationToken ct)
    {
        var entity = db.Model.FindEntityType(typeof(Gr8B.Models.ProductionOrder))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM {table} WHERE \"RecId\" = {{0}} FOR UPDATE", new object[] { productionOrderId }, ct);
    }
}
