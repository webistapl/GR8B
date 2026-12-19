using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

public sealed record ReportOperationCommand(string DataAreaId, long OrderId, long OperationId, DateOnly ReportDate, decimal Hours, bool IsFinal, string? Notes, Guid RequestKey, long EmployeeId, string Account);

public sealed record ReportOutputCommand(string DataAreaId, long OrderId, DateOnly ReportDate, decimal GoodQty, decimal ScrapQty, string? ScrapReason, string? Notes, Guid RequestKey, long EmployeeId, string Account);

/// <summary><see cref="AcceptSurplus"/>: jawna decyzja o przyjęciu nadwyżki ponad ilość zlecenia (wymaga osobnego prawa po stronie wywołującego).</summary>
public sealed record DecideOutputCommand(string DataAreaId, long ReportId, bool Approve, bool AcceptSurplus, string? Reason, long EmployeeId, string Account);

public sealed record ReverseProductionReportCommand(string DataAreaId, long ReportId, bool IsOutput, string? Reason, long EmployeeId, string Account);

/// <summary>
/// Operacja w podsumowaniu. <paramref name="WorkCardHours"/> to zaakceptowana praca (po odwróceniach) kart zleceń pracy powiązanych
/// z tą operacją (OP11-B): każda karta jest liczona raz, w tej operacji, a nie jako osobne wykonanie projektu.
/// </summary>
public sealed record ProductionOperationSummary(long OperationId, int No, string Name, decimal PlannedHours, decimal ReportedHours, bool Done, decimal WorkCardHours = 0m);

/// <summary>Podsumowanie wykonania: wynik liczy się tylko ze zgłoszeń zatwierdzonych i nieodwróconych; godziny to czas jawnie zgłoszony, bez kosztu.</summary>
public sealed record ProductionSummary(decimal PlannedQty, decimal ApprovedGood, decimal ApprovedScrap, decimal SurplusQty, decimal PendingGood, decimal PendingScrap, IReadOnlyList<ProductionOperationSummary> Operations)
{
    public decimal RemainingQty => Math.Max(0m, PlannedQty - ApprovedGood);
}

public interface IProductionExecutionService
{
    Task<ProductionResult> ReportOperationAsync(ReportOperationCommand command, CancellationToken ct = default);
    Task<ProductionResult> ReportOutputAsync(ReportOutputCommand command, CancellationToken ct = default);
    Task<ProductionResult> DecideOutputAsync(DecideOutputCommand command, CancellationToken ct = default);
    Task<ProductionResult> ReverseAsync(ReverseProductionReportCommand command, CancellationToken ct = default);
    Task<ProductionSummary?> SummaryAsync(string dataAreaId, long orderId, CancellationToken ct = default);
}

/// <summary>
/// US-025: raportowanie wykonania produkcji. Operacje i wynik wyrobu to osobne dzienniki: zakończenie operacji nie uznaje wyrobu
/// za gotowy. Wynik (dobre/braki) zgłasza wykonawca, a zatwierdza kierownik (z jawną decyzją o nadwyżce). Wszystko idzie pod
/// blokadą zlecenia i tylko dla zlecenia zwolnionego lub rozpoczętego z tej samej spółki. Serwis nie dotyka sprzedaży: ilość
/// rozliczalna powstaje wyłącznie z potwierdzenia realizacji (dostawy) klientowi.
/// </summary>
public sealed class ProductionExecutionService : IProductionExecutionService
{
    private readonly AppDbContext _db;
    public ProductionExecutionService(AppDbContext db) => _db = db;

    private static ProductionResult Fail(WorkOrderOutcome outcome, params string[] errors) => new(outcome, null, null, errors);
    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
    private static bool Decimals(decimal v, int n) => decimal.Round(v, n) == v;

    private async Task<ProductionResult?> LockAndCheckAsync(string company, long orderId, bool requireExecutionState, Action<ProductionOrder>? with, CancellationToken ct)
    {
        await ProductionOrderLocks.LockAsync(_db, orderId, ct);
        var order = await _db.ProductionOrders.InCompany(company).SingleAsync(o => o.RecId == orderId, ct);
        if (requireExecutionState && !ProductionRules.AcceptsExecution(order.Status))
            return Fail(WorkOrderOutcome.Invalid, $"Wykonanie jest możliwe tylko dla zlecenia zwolnionego lub rozpoczętego (obecny stan: {ProductionStatuses.Label(order.Status)}).");
        with?.Invoke(order);
        return null;
    }

    private void MarkStarted(ProductionOrder order, long employeeId, string account)
    {
        if (order.Status != ProductionStatuses.Released) return;
        _db.ProductionOrderStatusChanges.Add(new ProductionOrderStatusChange
        {
            ProductionOrderRecId = order.RecId, Action = "Start", FromStatus = order.Status, ToStatus = ProductionStatuses.Started, ChangedDateTime = DateTime.UtcNow,
            ChangedByEmployeeId = employeeId, ChangedByAccount = account
        });
        order.Status = ProductionStatuses.Started;
    }

    public async Task<ProductionResult> ReportOperationAsync(ReportOperationCommand cmd, CancellationToken ct = default)
    {
        if (!await _db.ProductionOrders.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(o => o.RecId == cmd.OrderId, ct))
            return Fail(WorkOrderOutcome.NotFound, "Zlecenie produkcyjne nie istnieje w tej spółce.");
        var errors = new List<string>();
        if (cmd.Hours < 0 || !Decimals(cmd.Hours, 2)) errors.Add("Godziny muszą być nieujemne (najwyżej 2 miejsca po przecinku).");
        if (cmd.ReportDate > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)) errors.Add("Data wykonania nie może być z przyszłości.");
        if (cmd.RequestKey == Guid.Empty) errors.Add("Brak klucza operacji.");
        var notes = Clean(cmd.Notes);
        if (notes?.Length > 500) errors.Add("Uwagi mogą mieć najwyżej 500 znaków.");
        if (errors.Count > 0) return new(WorkOrderOutcome.Invalid, null, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            ProductionOrder? order = null;
            var denied = await LockAndCheckAsync(cmd.DataAreaId, cmd.OrderId, false, o => order = o, ct);
            var stored = await StoredOperationAsync(cmd, ct);
            if (stored != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return RepeatOrConflict(SameOperation(stored, cmd, notes), cmd.OrderId, order!.OrderNo);
            }
            if (!ProductionRules.AcceptsExecution(order!.Status))
                denied = Fail(WorkOrderOutcome.Invalid, $"Wykonanie jest możliwe tylko dla zlecenia zwolnionego lub rozpoczętego (obecny stan: {ProductionStatuses.Label(order.Status)}).");
            if (denied != null) { await tx.RollbackAsync(CancellationToken.None); return denied; }
            if (!await _db.ProductionOrderOperations.AnyAsync(o => o.ProductionOrderRecId == cmd.OrderId && o.RecId == cmd.OperationId, ct))
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, "Wskaż operację tego zlecenia.");
            }
            _db.ProductionOperationReports.Add(new ProductionOperationReport
            {
                DataAreaId = cmd.DataAreaId, ProductionOrderRecId = cmd.OrderId, OperationRecId = cmd.OperationId, ReportDate = cmd.ReportDate, Hours = cmd.Hours, IsFinal = cmd.IsFinal,
                Notes = notes, RequestKey = cmd.RequestKey, ReportedDateTime = DateTime.UtcNow, ReportedByEmployeeId = cmd.EmployeeId, ReportedByAccount = cmd.Account
            });
            MarkStarted(order, cmd.EmployeeId, cmd.Account);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, cmd.OrderId, order.OrderNo, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505", ConstraintName: OperationKeyConstraint })
        {
            // Wpis z tym kluczem zapisano równolegle: sukces tylko, jeśli to ta sama operacja tej samej osoby.
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var stored = await StoredOperationAsync(cmd, CancellationToken.None);
            return RepeatOrConflict(stored != null && SameOperation(stored, cmd, notes), cmd.OrderId, null);
        }
    }

    public async Task<ProductionResult> ReportOutputAsync(ReportOutputCommand cmd, CancellationToken ct = default)
    {
        if (!await _db.ProductionOrders.AsNoTracking().InCompany(cmd.DataAreaId).AnyAsync(o => o.RecId == cmd.OrderId, ct))
            return Fail(WorkOrderOutcome.NotFound, "Zlecenie produkcyjne nie istnieje w tej spółce.");
        var errors = new List<string>();
        if (cmd.GoodQty < 0 || cmd.ScrapQty < 0 || cmd.GoodQty + cmd.ScrapQty <= 0 || !Decimals(cmd.GoodQty, 4) || !Decimals(cmd.ScrapQty, 4))
            errors.Add("Podaj ilość dobrą i/lub braki (nieujemne, najwyżej 4 miejsca po przecinku, razem większe od zera).");
        var scrapReason = Clean(cmd.ScrapReason);
        if (cmd.ScrapQty > 0 && scrapReason == null) errors.Add("Braki wymagają podania przyczyny.");
        if (cmd.ReportDate > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)) errors.Add("Data wykonania nie może być z przyszłości.");
        if (cmd.RequestKey == Guid.Empty) errors.Add("Brak klucza operacji.");
        var notes = Clean(cmd.Notes);
        if (notes?.Length > 500 || scrapReason?.Length > 500) errors.Add("Uwagi i przyczyna mogą mieć najwyżej 500 znaków.");
        if (errors.Count > 0) return new(WorkOrderOutcome.Invalid, null, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            ProductionOrder? order = null;
            await LockAndCheckAsync(cmd.DataAreaId, cmd.OrderId, false, o => order = o, ct);
            var stored = await StoredOutputAsync(cmd, ct);
            if (stored != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return RepeatOrConflict(SameOutput(stored, cmd, scrapReason, notes), cmd.OrderId, order!.OrderNo);
            }
            if (!ProductionRules.AcceptsExecution(order!.Status))
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, $"Wykonanie jest możliwe tylko dla zlecenia zwolnionego lub rozpoczętego (obecny stan: {ProductionStatuses.Label(order.Status)}).");
            }
            _db.ProductionOutputReports.Add(new ProductionOutputReport
            {
                DataAreaId = cmd.DataAreaId, ProductionOrderRecId = cmd.OrderId, ReportDate = cmd.ReportDate, GoodQty = cmd.GoodQty, ScrapQty = cmd.ScrapQty, ScrapReason = scrapReason,
                Notes = notes, RequestKey = cmd.RequestKey, Status = ProductionReportStatuses.Reported, ReportedDateTime = DateTime.UtcNow,
                ReportedByEmployeeId = cmd.EmployeeId, ReportedByAccount = cmd.Account
            });
            MarkStarted(order, cmd.EmployeeId, cmd.Account);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, cmd.OrderId, order.OrderNo, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505", ConstraintName: OutputKeyConstraint })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var stored = await StoredOutputAsync(cmd, CancellationToken.None);
            return RepeatOrConflict(stored != null && SameOutput(stored, cmd, scrapReason, notes), cmd.OrderId, null);
        }
    }

    private const string OperationKeyConstraint = "UQ_ProductionOperationReport_Order_RequestKey";
    private const string OutputKeyConstraint = "UQ_ProductionOutputReport_Order_RequestKey";

    /// <summary>Komunikat, gdy klucz formularza jest już zapisany z inną treścią lub przez inną osobę.</summary>
    public const string DifferentRepeatMessage = "Ten formularz został już zapisany z inną treścią albo przez inną osobę; nowych danych nie zapisano. Odśwież stronę i zgłoś je ponownie.";

    private static ProductionResult RepeatOrConflict(bool same, long orderId, string? orderNo) => same
        ? new(WorkOrderOutcome.Repeated, orderId, orderNo, Array.Empty<string>())
        : Fail(WorkOrderOutcome.Conflict, DifferentRepeatMessage);

    private Task<ProductionOperationReport?> StoredOperationAsync(ReportOperationCommand cmd, CancellationToken ct)
        => _db.ProductionOperationReports.AsNoTracking().FirstOrDefaultAsync(r => r.ProductionOrderRecId == cmd.OrderId && r.RequestKey == cmd.RequestKey, ct);

    private Task<ProductionOutputReport?> StoredOutputAsync(ReportOutputCommand cmd, CancellationToken ct)
        => _db.ProductionOutputReports.AsNoTracking().FirstOrDefaultAsync(r => r.ProductionOrderRecId == cmd.OrderId && r.RequestKey == cmd.RequestKey, ct);

    /// <summary>Ponowienie to ta sama operacja: ta sama operacja zlecenia, data, godziny, zakończenie, uwagi i zgłaszający.</summary>
    private static bool SameOperation(ProductionOperationReport r, ReportOperationCommand cmd, string? notes)
        => r.OperationRecId == cmd.OperationId && r.ReportDate == cmd.ReportDate && r.Hours == cmd.Hours && r.IsFinal == cmd.IsFinal
           && r.Notes == notes && r.ReportedByEmployeeId == cmd.EmployeeId && r.ReportedByAccount == cmd.Account;

    /// <summary>Ponowienie to ten sam wynik: data, ilość dobra, braki z przyczyną, uwagi i zgłaszający.</summary>
    private static bool SameOutput(ProductionOutputReport r, ReportOutputCommand cmd, string? scrapReason, string? notes)
        => r.ReportDate == cmd.ReportDate && r.GoodQty == cmd.GoodQty && r.ScrapQty == cmd.ScrapQty && r.ScrapReason == scrapReason
           && r.Notes == notes && r.ReportedByEmployeeId == cmd.EmployeeId && r.ReportedByAccount == cmd.Account;

    public async Task<ProductionResult> DecideOutputAsync(DecideOutputCommand cmd, CancellationToken ct = default)
    {
        var info = await _db.ProductionOutputReports.AsNoTracking().Where(r => r.DataAreaId == cmd.DataAreaId && r.RecId == cmd.ReportId).Select(r => new { r.ProductionOrderRecId }).FirstOrDefaultAsync(ct);
        if (info == null) return Fail(WorkOrderOutcome.NotFound, "Zgłoszenie wyniku nie istnieje w tej spółce.");
        var reason = Clean(cmd.Reason);
        if (!cmd.Approve && reason == null) return Fail(WorkOrderOutcome.Invalid, "Odrzucenie wymaga powodu.");
        if (reason?.Length > 500) return Fail(WorkOrderOutcome.Invalid, "Powód może mieć najwyżej 500 znaków.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            ProductionOrder? order = null;
            await LockAndCheckAsync(cmd.DataAreaId, info.ProductionOrderRecId, false, o => order = o, ct);
            var report = await _db.ProductionOutputReports.SingleAsync(r => r.RecId == cmd.ReportId, ct);
            if (report.Status != ProductionReportStatuses.Reported)
            {
                // Ponowienie uznajemy tylko dla dokładnie tej samej decyzji tej samej osoby, która nadal obowiązuje.
                // Przeciwna decyzja, inny powód, nadwyżka bez zgody, inny decydent albo odwrócony raport to konflikt:
                // wołający nie może dostać sukcesu za decyzję, której nie zapisano.
                var reversed = await _db.ProductionReportReversals.AnyAsync(v => v.OutputReportRecId == report.RecId, ct);
                await tx.RollbackAsync(CancellationToken.None);
                if (!reversed && SameDecision(report, cmd, reason))
                    return new(WorkOrderOutcome.Repeated, order!.RecId, order.OrderNo, Array.Empty<string>());
                var done = report.Status == ProductionReportStatuses.Approved ? "zatwierdzone" : "odrzucone";
                return Fail(WorkOrderOutcome.Conflict, reversed
                    ? $"Zgłoszenie zostało już {done} i odwrócone; decyzja nie została zapisana. Odśwież stronę."
                    : $"Zgłoszenie zostało już {done} ({report.DecidedByAccount}, {report.DecidedDateTime:yyyy-MM-dd HH:mm} UTC); Twoja decyzja nie została zapisana. Odśwież stronę.");
            }
            if (!ProductionRules.AcceptsExecution(order!.Status))
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, $"Decyzja jest możliwa tylko dla zlecenia zwolnionego lub rozpoczętego (obecny stan: {ProductionStatuses.Label(order.Status)}).");
            }
            if (cmd.Approve)
            {
                var approved = await _db.ProductionOutputReports.Where(r => r.ProductionOrderRecId == order.RecId && r.Status == ProductionReportStatuses.Approved
                    && !_db.ProductionReportReversals.Any(v => v.OutputReportRecId == r.RecId)).SumAsync(r => (decimal?)r.GoodQty, ct) ?? 0m;
                var over = Math.Min(report.GoodQty, Math.Max(0m, approved + report.GoodQty - order.Qty));
                if (over > 0 && !cmd.AcceptSurplus)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, $"Nadwyżka: zatwierdzono {approved:0.####} z {order.Qty:0.####}, a to zgłoszenie dodaje {report.GoodQty:0.####} (ponad zlecenie {over:0.####}). Nadwyżka wymaga jawnej decyzji.");
                }
                report.Status = ProductionReportStatuses.Approved;
                report.SurplusQty = over;
            }
            else
            {
                report.Status = ProductionReportStatuses.Rejected;
            }
            report.DecidedDateTime = DateTime.UtcNow; report.DecidedByEmployeeId = cmd.EmployeeId; report.DecidedByAccount = cmd.Account; report.DecisionReason = reason;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.OrderNo, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Zgłoszenie zostało zmienione równolegle. Odśwież stronę.");
        }
    }

    /// <summary>Czy zapisana decyzja jest tą samą operacją: ten sam kierunek, decydent i powód; zatwierdzenie z nadwyżką tylko przy jawnej zgodzie na nadwyżkę.</summary>
    private static bool SameDecision(ProductionOutputReport report, DecideOutputCommand cmd, string? reason)
    {
        if (report.DecidedByEmployeeId != cmd.EmployeeId || report.DecidedByAccount != cmd.Account) return false;
        if (cmd.Approve)
            return report.Status == ProductionReportStatuses.Approved && (report.SurplusQty == 0m || cmd.AcceptSurplus) && report.DecisionReason == reason;
        return report.Status == ProductionReportStatuses.Rejected && report.DecisionReason == reason;
    }

    public async Task<ProductionResult> ReverseAsync(ReverseProductionReportCommand cmd, CancellationToken ct = default)
    {
        long? orderId = cmd.IsOutput
            ? await _db.ProductionOutputReports.AsNoTracking().Where(r => r.DataAreaId == cmd.DataAreaId && r.RecId == cmd.ReportId).Select(r => (long?)r.ProductionOrderRecId).FirstOrDefaultAsync(ct)
            : await _db.ProductionOperationReports.AsNoTracking().Where(r => r.DataAreaId == cmd.DataAreaId && r.RecId == cmd.ReportId).Select(r => (long?)r.ProductionOrderRecId).FirstOrDefaultAsync(ct);
        if (orderId == null) return Fail(WorkOrderOutcome.NotFound, "Zgłoszenie nie istnieje w tej spółce.");
        var reason = Clean(cmd.Reason);
        if (reason == null) return Fail(WorkOrderOutcome.Invalid, "Podaj powód odwrócenia.");
        if (reason.Length > 500) return Fail(WorkOrderOutcome.Invalid, "Powód może mieć najwyżej 500 znaków.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            ProductionOrder? order = null;
            await LockAndCheckAsync(cmd.DataAreaId, orderId.Value, false, o => order = o, ct);
            var already = cmd.IsOutput
                ? await _db.ProductionReportReversals.AnyAsync(v => v.OutputReportRecId == cmd.ReportId, ct)
                : await _db.ProductionReportReversals.AnyAsync(v => v.OperationReportRecId == cmd.ReportId, ct);
            if (already)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return new(WorkOrderOutcome.Repeated, order!.RecId, order.OrderNo, Array.Empty<string>());
            }
            if (!ProductionRules.AcceptsExecution(order!.Status))
            {
                await tx.RollbackAsync(CancellationToken.None);
                return Fail(WorkOrderOutcome.Invalid, $"Odwrócenie jest możliwe tylko dla zlecenia zwolnionego lub rozpoczętego (obecny stan: {ProductionStatuses.Label(order.Status)}).");
            }
            if (cmd.IsOutput)
            {
                var status = await _db.ProductionOutputReports.AsNoTracking().Where(r => r.RecId == cmd.ReportId).Select(r => r.Status).SingleAsync(ct);
                if (status != ProductionReportStatuses.Approved)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return Fail(WorkOrderOutcome.Invalid, "Odwrócić można tylko zatwierdzone zgłoszenie wyniku; oczekujące zatwierdź lub odrzuć.");
                }
            }
            _db.ProductionReportReversals.Add(new ProductionReportReversal
            {
                DataAreaId = cmd.DataAreaId, OutputReportRecId = cmd.IsOutput ? cmd.ReportId : null, OperationReportRecId = cmd.IsOutput ? null : cmd.ReportId, Reason = reason,
                ReversedDateTime = DateTime.UtcNow, ReversedByEmployeeId = cmd.EmployeeId, ReversedByAccount = cmd.Account
            });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, order.RecId, order.OrderNo, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return new(WorkOrderOutcome.Repeated, orderId, null, Array.Empty<string>());
        }
    }

    public async Task<ProductionSummary?> SummaryAsync(string dataAreaId, long orderId, CancellationToken ct = default)
    {
        var order = await _db.ProductionOrders.AsNoTracking().InCompany(dataAreaId).Where(o => o.RecId == orderId).Select(o => new { o.Qty }).FirstOrDefaultAsync(ct);
        if (order == null) return null;
        var outputs = await _db.ProductionOutputReports.AsNoTracking().Where(r => r.ProductionOrderRecId == orderId && !_db.ProductionReportReversals.Any(v => v.OutputReportRecId == r.RecId))
            .Select(r => new { r.Status, r.GoodQty, r.ScrapQty, r.SurplusQty }).ToListAsync(ct);
        var approved = outputs.Where(o => o.Status == ProductionReportStatuses.Approved).ToList();
        var pending = outputs.Where(o => o.Status == ProductionReportStatuses.Reported).ToList();
        var ops = await _db.ProductionOrderOperations.AsNoTracking().Where(o => o.ProductionOrderRecId == orderId).OrderBy(o => o.OperationNo).ToListAsync(ct);
        var reports = await _db.ProductionOperationReports.AsNoTracking().Where(r => r.ProductionOrderRecId == orderId && !_db.ProductionReportReversals.Any(v => v.OperationReportRecId == r.RecId))
            .Select(r => new { r.OperationRecId, r.Hours, r.IsFinal }).ToListAsync(ct);
        var cardHours = await _db.WorkExecutionCards.AsNoTracking()
            .Where(c => c.Status == WorkExecutionStatuses.Approved && !_db.WorkExecutionReversals.Any(r => r.CardRecId == c.RecId))
            .Join(_db.WorkOrders.AsNoTracking().Where(w => w.ProductionOrderRecId == orderId), c => c.WorkOrderRecId, w => w.RecId, (c, w) => new { w.ProductionOperationRecId, c.Hours })
            .GroupBy(x => x.ProductionOperationRecId).Select(g => new { g.Key, Hours = g.Sum(x => x.Hours) }).ToDictionaryAsync(x => x.Key!.Value, x => x.Hours, ct);
        return new ProductionSummary(order.Qty, approved.Sum(o => o.GoodQty), approved.Sum(o => o.ScrapQty), approved.Sum(o => o.SurplusQty), pending.Sum(o => o.GoodQty), pending.Sum(o => o.ScrapQty),
            ops.Select(o => new ProductionOperationSummary(o.RecId, o.OperationNo, o.Name, o.PlannedHours, reports.Where(r => r.OperationRecId == o.RecId).Sum(r => r.Hours), reports.Any(r => r.OperationRecId == o.RecId && r.IsFinal),
                cardHours.GetValueOrDefault(o.RecId))).ToList());
    }
}
