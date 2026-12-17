using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record FulfillmentLineInput(
    long OrderLineId, decimal Qty, string? Kind, string? DeliveryPlace, string? ProofReference, string? ServiceDescription, string? AcceptedByPerson);

public sealed record ConfirmFulfillmentCommand(
    string DataAreaId, long OrderId, Guid RequestKey, DateOnly ActualDate, string? Notes,
    IReadOnlyList<FulfillmentLineInput> Lines, long EmployeeId, string Account);

public enum FulfillmentOutcome { Confirmed, Repeated, Invalid, Conflict, NotFound }

public sealed record FulfillmentResult(FulfillmentOutcome Outcome, long? FulfillmentId, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is FulfillmentOutcome.Confirmed or FulfillmentOutcome.Repeated;
}

public interface ISalesFulfillmentService
{
    Task<FulfillmentResult> ConfirmAsync(ConfirmFulfillmentCommand command, CancellationToken ct = default);
}

/// <summary>
/// OP-03: potwierdzenie częściowej dostawy towaru lub akceptacji wykonania usługi. Wpis dziennika powstaje atomowo: błędna
/// pozycja blokuje cały wpis. Sprawdzenie pozostałej ilości odbywa się po blokadzie zamówienia, więc równoległe wpisy
/// nie przekroczą zamówionej ilości. Sama dostawa nie tworzy dokumentu roboczego ani eksportu.
/// </summary>
public sealed class SalesFulfillmentService : ISalesFulfillmentService
{
    private readonly AppDbContext _db;
    private readonly IOrderExecutionReader _execution;

    public SalesFulfillmentService(AppDbContext db, IOrderExecutionReader? execution = null)
    {
        _db = db;
        _execution = execution ?? new FulfillmentExecutionReader(db);
    }

    private static FulfillmentResult Fail(FulfillmentOutcome outcome, params string[] errors) => new(outcome, null, errors);

    public async Task<FulfillmentResult> ConfirmAsync(ConfirmFulfillmentCommand cmd, CancellationToken ct = default)
    {
        var orderId = await _db.SalesOrders.InCompany(cmd.DataAreaId).Where(o => o.RecId == cmd.OrderId).Select(o => (long?)o.RecId).FirstOrDefaultAsync(ct);
        if (orderId == null)
            return Fail(FulfillmentOutcome.NotFound, "Zamówienie nie istnieje w tej spółce.");
        var again = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
        if (again != null)
            return new(FulfillmentOutcome.Repeated, again.RecId, Array.Empty<string>());

        var errors = new List<string>();
        ValidateShape(cmd, errors);
        if (errors.Count > 0)
            return new(FulfillmentOutcome.Invalid, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await OrderLocks.LockAsync(_db, cmd.OrderId, ct);
            // Po blokadzie: ponowny odczyt klucza (równoległe ponowienie), stanu zamówienia i wykonania.
            again = await FindByKeyAsync(cmd.OrderId, cmd.RequestKey, ct);
            if (again != null)
                return new(FulfillmentOutcome.Repeated, again.RecId, Array.Empty<string>());

            var confirmedStatus = await _db.SalesOrderStatuses.AsNoTracking()
                .Where(s => s.StatusCode == OrderStatusCodes.Confirmed && s.IsActive).Select(s => (long?)s.RecId).FirstOrDefaultAsync(ct);
            var order = await _db.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == cmd.OrderId, ct);
            if (confirmedStatus == null || order.SalesOrderStatus != confirmedStatus)
                return Fail(FulfillmentOutcome.Invalid, "Realizację można potwierdzać tylko dla potwierdzonego zamówienia (nie roboczego ani otwartego do zmiany warunków).");

            var ids = cmd.Lines.Select(l => l.OrderLineId).ToList();
            var lines = await _db.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == cmd.OrderId && ids.Contains(l.RecId)).ToDictionaryAsync(l => l.RecId, ct);
            var accepted = await _execution.AcceptedQtyAsync(ids, ct);
            foreach (var input in cmd.Lines)
            {
                if (!lines.TryGetValue(input.OrderLineId, out var line))
                {
                    errors.Add($"Pozycja {input.OrderLineId} nie należy do tego zamówienia.");
                    continue;
                }
                var label = $"Pozycja {line.LineNumber}: ";
                if (line.SalesLineStatus == SalesOrderConfirmationService.CancelledLineStatus)
                    errors.Add(label + "pozycja jest anulowana.");
                else if (line.UnitId == null)
                    errors.Add(label + "pozycja nie ma jednostki; ilość jest w jednostce zamówienia.");
                else
                {
                    var open = line.Qty - line.QtyCancelled - accepted.GetValueOrDefault(line.RecId);
                    if (input.Qty > open)
                        errors.Add(label + $"ilość {input.Qty:0.####} przekracza pozostałą {Math.Max(0m, open):0.####} (zamówiono {line.Qty:0.####}, anulowano {line.QtyCancelled:0.####}, zaakceptowano {accepted.GetValueOrDefault(line.RecId):0.####}).");
                }
            }
            if (errors.Count > 0)
                return new(FulfillmentOutcome.Invalid, null, errors);

            var next = (await _db.SalesFulfillments.Where(f => f.SalesOrderRecId == cmd.OrderId).MaxAsync(f => (int?)f.FulfillmentNo, ct) ?? 0) + 1;
            var entry = new SalesFulfillment
            {
                DataAreaId = cmd.DataAreaId, SalesOrderRecId = cmd.OrderId, FulfillmentNo = next, RequestKey = cmd.RequestKey, ActualDate = cmd.ActualDate,
                Notes = string.IsNullOrWhiteSpace(cmd.Notes) ? null : cmd.Notes.Trim(), ConfirmedDateTime = DateTime.UtcNow,
                ConfirmedByEmployeeId = cmd.EmployeeId, ConfirmedByAccount = cmd.Account,
                Lines = cmd.Lines.Select(l => new SalesFulfillmentLine
                {
                    SalesOrderLineRecId = l.OrderLineId, Qty = l.Qty, Kind = l.Kind!,
                    DeliveryPlace = l.Kind == FulfillmentKinds.Goods ? Clean(l.DeliveryPlace) : null,
                    ProofReference = Clean(l.ProofReference),
                    ServiceDescription = l.Kind == FulfillmentKinds.Service ? Clean(l.ServiceDescription) : null,
                    AcceptedByPerson = l.Kind == FulfillmentKinds.Service ? Clean(l.AcceptedByPerson) : null
                }).ToList()
            };
            _db.SalesFulfillments.Add(entry);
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
                : Fail(FulfillmentOutcome.Conflict, "Wpis realizacji został zmieniony równolegle. Odśwież stronę i ponów operację.");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void ValidateShape(ConfirmFulfillmentCommand cmd, List<string> errors)
    {
        if (cmd.Lines.Count == 0)
            errors.Add("Wybierz co najmniej jedną pozycję do potwierdzenia.");
        if (cmd.ActualDate > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            errors.Add("Data dostawy lub wykonania nie może być z przyszłości.");
        foreach (var dup in cmd.Lines.GroupBy(l => l.OrderLineId).Where(g => g.Count() > 1))
            errors.Add($"Pozycja {dup.Key} występuje w jednym wpisie więcej niż raz.");
        foreach (var l in cmd.Lines)
        {
            var label = $"Pozycja {l.OrderLineId}: ";
            if (l.Qty <= 0) errors.Add(label + "ilość musi być dodatnia.");
            else if (decimal.Round(l.Qty, 4) != l.Qty) errors.Add(label + "ilość może mieć najwyżej 4 miejsca po przecinku.");
            if (l.Kind == FulfillmentKinds.Goods)
            {
                if (string.IsNullOrWhiteSpace(l.DeliveryPlace)) errors.Add(label + "dostawa towaru wymaga miejsca lub odbiorcy.");
            }
            else if (l.Kind == FulfillmentKinds.Service)
            {
                if (string.IsNullOrWhiteSpace(l.ServiceDescription)) errors.Add(label + "akceptacja usługi wymaga opisu wykonanego zakresu.");
                if (string.IsNullOrWhiteSpace(l.AcceptedByPerson)) errors.Add(label + "akceptacja usługi wymaga osoby akceptującej.");
            }
            else errors.Add(label + "wskaż rodzaj: towar albo usługa.");
        }
    }

    private Task<SalesFulfillment?> FindByKeyAsync(long orderId, Guid key, CancellationToken ct)
        => _db.SalesFulfillments.AsNoTracking().FirstOrDefaultAsync(f => f.SalesOrderRecId == orderId && f.RequestKey == key, ct)!;
}
