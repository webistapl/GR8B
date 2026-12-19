using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

/// <summary>
/// Reguła dostępu do kart (US-027): wykonawcą karty jest osoba, która ją zgłasza. Prawo WorkExecution.Submit pozwala zapisać,
/// poprawić, przekazać i wycofać kartę, w której wykonawcą jest zgłaszający. Zapis za innego pracownika oraz zmiana albo
/// przekazanie cudzej karty wymagają dodatkowo prawa WorkExecution.SubmitForOthers (<c>ActsForOthers</c>); bez niego odmowa
/// (Forbidden). Autor wpisu (<c>CreatedBy*</c>, <c>ChangedBy*</c>) i wykonawca są zapisywane osobno.
/// </summary>
public static class WorkCardAccess
{
    public const string Denied = "Wykonawcą karty może być tylko zgłaszający. Zapis, zmiana lub przekazanie za innego pracownika wymaga osobnego prawa.";
    public static bool MayAct(long actorEmployeeId, long executorEmployeeId, bool actsForOthers) => actsForOthers || actorEmployeeId == executorEmployeeId;
}

public sealed record WorkCardDraft(long ExecutorEmployeeId, DateOnly WorkDate, decimal Hours, decimal? Qty, string? UnitCode, string? Result, string? Comment);

public sealed record CreateWorkCardCommand(string DataAreaId, long WorkOrderId, Guid RequestKey, WorkCardDraft Data, long EmployeeId, string Account, bool ActsForOthers = false);

public sealed record UpdateWorkCardCommand(string DataAreaId, long CardId, uint Version, WorkCardDraft Data, long EmployeeId, string Account, bool ActsForOthers = false);

public enum WorkCardAction { Submit, Approve, Reject, Withdraw, Reverse }

public sealed record WorkCardTransition(string DataAreaId, long CardId, uint Version, WorkCardAction Action, string? Reason, long EmployeeId, string Account, bool ActsForOthers = false);

public sealed record WorkCardResult(WorkOrderOutcome Outcome, long? CardId, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is WorkOrderOutcome.Ok or WorkOrderOutcome.Repeated;
}

/// <summary>Zatwierdzona praca zlecenia: suma godzin kart zaakceptowanych i nieodwróconych, każda karta liczona raz.</summary>
public sealed record WorkProgress(decimal ApprovedHours, int ApprovedCards, int UnresolvedCards);

public interface IWorkExecutionReader
{
    Task<WorkProgress> ProgressAsync(long workOrderId, CancellationToken ct = default);
}

public interface IWorkCardService
{
    Task<WorkCardResult> CreateAsync(CreateWorkCardCommand command, CancellationToken ct = default);
    Task<WorkCardResult> UpdateAsync(UpdateWorkCardCommand command, CancellationToken ct = default);
    Task<WorkCardResult> TransitionAsync(WorkCardTransition command, CancellationToken ct = default);
}

/// <summary>Karty niezaakceptowane i nierozstrzygnięte (robocze, przekazane, odrzucone) blokują zamknięcie zlecenia.</summary>
public sealed class WorkCardReader : IWorkCardReader, IWorkExecutionReader
{
    private readonly AppDbContext _db;

    public WorkCardReader(AppDbContext db) => _db = db;

    public async Task<int> UnresolvedCardCountAsync(long workOrderId, CancellationToken ct = default)
        => await _db.WorkExecutionCards.AsNoTracking().CountAsync(c => c.WorkOrderRecId == workOrderId
            && (c.Status == WorkExecutionStatuses.Draft || c.Status == WorkExecutionStatuses.Submitted || c.Status == WorkExecutionStatuses.Rejected), ct);

    public async Task<WorkProgress> ProgressAsync(long workOrderId, CancellationToken ct = default)
    {
        var approved = await _db.WorkExecutionCards.AsNoTracking()
            .Where(c => c.WorkOrderRecId == workOrderId && c.Status == WorkExecutionStatuses.Approved
                        && !_db.WorkExecutionReversals.Any(r => r.CardRecId == c.RecId))
            .GroupBy(_ => 1).Select(g => new { Hours = g.Sum(x => x.Hours), Count = g.Count() }).FirstOrDefaultAsync(ct);
        return new WorkProgress(approved?.Hours ?? 0m, approved?.Count ?? 0, await UnresolvedCardCountAsync(workOrderId, ct));
    }
}

/// <summary>
/// US-027 / OP-11: karta wykonania pracy. Nowa karta tylko na zleceniu zwolnionym; przekazana karta jest zablokowana do edycji
/// i trafia do akceptacji; odrzucenie wymaga powodu, a poprawa zaakceptowanej karty to odwrócenie z powodem i nowy wpis
/// (oryginał zostaje). Akceptacja nie zmienia wpisanego czasu i nie tworzy wykonania sprzedaży ani dokumentu roboczego.
/// </summary>
public sealed class WorkCardService : IWorkCardService
{
    private readonly AppDbContext _db;

    public WorkCardService(AppDbContext db) => _db = db;

    private static WorkCardResult Fail(WorkOrderOutcome outcome, params string[] errors) => new(outcome, null, errors);

    public async Task<WorkCardResult> CreateAsync(CreateWorkCardCommand cmd, CancellationToken ct = default)
    {
        var order = await _db.WorkOrders.AsNoTracking().InCompany(cmd.DataAreaId).FirstOrDefaultAsync(w => w.RecId == cmd.WorkOrderId, ct);
        if (order == null)
            return Fail(WorkOrderOutcome.NotFound, "Zlecenie pracy nie istnieje w tej spółce.");
        if (!WorkCardAccess.MayAct(cmd.EmployeeId, cmd.Data.ExecutorEmployeeId, cmd.ActsForOthers))
            return Fail(WorkOrderOutcome.Forbidden, WorkCardAccess.Denied);
        var again = await FindByKeyAsync(cmd.WorkOrderId, cmd.RequestKey, ct);
        if (again != null)
            return new(WorkOrderOutcome.Repeated, again.RecId, Array.Empty<string>());
        var errors = await ValidateAsync(cmd.Data, ct);
        if (errors.Count > 0)
            return new(WorkOrderOutcome.Invalid, null, errors);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await WorkOrderLocks.LockAsync(_db, cmd.DataAreaId, cmd.WorkOrderId, ct);
            again = await FindByKeyAsync(cmd.WorkOrderId, cmd.RequestKey, ct);
            if (again != null)
                return new(WorkOrderOutcome.Repeated, again.RecId, Array.Empty<string>());
            var work = await _db.WorkOrders.AsNoTracking().Where(w => w.RecId == cmd.WorkOrderId).Select(w => new { w.Status, w.ProductionOrderRecId }).SingleAsync(ct);
            var status = work.Status;
            if (!WorkOrderRules.AcceptsExecution(status))
                return Fail(WorkOrderOutcome.Invalid, $"Nowe wykonanie można zapisać tylko na zleceniu zwolnionym (stan: {status}).");
            if (work.ProductionOrderRecId != null)
            {
                // OP11-B: praca operacji produkcji podlega bramce wykonania zlecenia produkcyjnego (jak raport operacji).
                await ProductionOrderLocks.LockAsync(_db, work.ProductionOrderRecId.Value, ct);
                var production = await _db.ProductionOrders.AsNoTracking().Where(p => p.RecId == work.ProductionOrderRecId).Select(p => p.Status).SingleAsync(ct);
                if (!ProductionRules.AcceptsExecution(production))
                    return Fail(WorkOrderOutcome.Invalid,
                        $"Praca operacji produkcji jest możliwa tylko dla zlecenia produkcyjnego zwolnionego lub rozpoczętego (obecny stan: {ProductionStatuses.Label(production)}).");
            }

            var next = (await _db.WorkExecutionCards.Where(c => c.WorkOrderRecId == cmd.WorkOrderId).MaxAsync(c => (int?)c.CardNo, ct) ?? 0) + 1;
            var d = cmd.Data;
            var card = new WorkExecutionCard
            {
                DataAreaId = cmd.DataAreaId, WorkOrderRecId = cmd.WorkOrderId, CardNo = next, RequestKey = cmd.RequestKey, ExecutorEmployeeId = d.ExecutorEmployeeId,
                WorkDate = d.WorkDate, Hours = d.Hours, Qty = d.Qty, UnitCode = Clean(d.UnitCode), Result = d.Result!.Trim(), Comment = Clean(d.Comment),
                Status = WorkExecutionStatuses.Draft, CreatedByEmployeeId = cmd.EmployeeId, CreatedByAccount = cmd.Account, CreatedDateTime = DateTime.UtcNow
            };
            _db.WorkExecutionCards.Add(card);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, card.RecId, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var winner = await FindByKeyAsync(cmd.WorkOrderId, cmd.RequestKey, ct);
            return winner != null
                ? new(WorkOrderOutcome.Repeated, winner.RecId, Array.Empty<string>())
                : Fail(WorkOrderOutcome.Conflict, "Karta została zmieniona równolegle. Odśwież stronę i ponów operację.");
        }
    }

    public async Task<WorkCardResult> UpdateAsync(UpdateWorkCardCommand cmd, CancellationToken ct = default)
    {
        var card = await _db.WorkExecutionCards.InCompany(cmd.DataAreaId).FirstOrDefaultAsync(c => c.RecId == cmd.CardId, ct);
        if (card == null)
            return Fail(WorkOrderOutcome.NotFound, "Karta wykonania nie istnieje w tej spółce.");
        if (!WorkCardAccess.MayAct(cmd.EmployeeId, card.ExecutorEmployeeId, cmd.ActsForOthers) || !WorkCardAccess.MayAct(cmd.EmployeeId, cmd.Data.ExecutorEmployeeId, cmd.ActsForOthers))
            return Fail(WorkOrderOutcome.Forbidden, WorkCardAccess.Denied);
        if (card.Status is not (WorkExecutionStatuses.Draft or WorkExecutionStatuses.Rejected))
            return Fail(WorkOrderOutcome.Invalid, "Kartę można edytować tylko w stanie roboczym lub po odrzuceniu. Przekazana karta wraca do poprawy przez wycofanie lub odrzucenie.");
        var errors = await ValidateAsync(cmd.Data, ct);
        if (errors.Count > 0)
            return new(WorkOrderOutcome.Invalid, null, errors);
        var d = cmd.Data;
        _db.Entry(card).Property(c => c.Version).OriginalValue = cmd.Version;
        card.ExecutorEmployeeId = d.ExecutorEmployeeId; card.WorkDate = d.WorkDate; card.Hours = d.Hours; card.Qty = d.Qty;
        card.UnitCode = Clean(d.UnitCode); card.Result = d.Result!.Trim(); card.Comment = Clean(d.Comment);
        return await SaveAsync(card.RecId, ct);
    }

    public async Task<WorkCardResult> TransitionAsync(WorkCardTransition cmd, CancellationToken ct = default)
    {
        var card = await _db.WorkExecutionCards.InCompany(cmd.DataAreaId).FirstOrDefaultAsync(c => c.RecId == cmd.CardId, ct);
        if (card == null)
            return Fail(WorkOrderOutcome.NotFound, "Karta wykonania nie istnieje w tej spółce.");
        if (card.Version != cmd.Version)
            return Fail(WorkOrderOutcome.Conflict, "Karta została zmieniona przez inną osobę. Odśwież stronę i sprawdź stan.");
        if (cmd.Action is WorkCardAction.Submit or WorkCardAction.Withdraw && !WorkCardAccess.MayAct(cmd.EmployeeId, card.ExecutorEmployeeId, cmd.ActsForOthers))
            return Fail(WorkOrderOutcome.Forbidden, WorkCardAccess.Denied);
        var reason = string.IsNullOrWhiteSpace(cmd.Reason) ? null : cmd.Reason.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await WorkOrderLocks.LockAsync(_db, cmd.DataAreaId, card.WorkOrderRecId, ct);
            var orderStatus = await _db.WorkOrders.AsNoTracking().Where(w => w.RecId == card.WorkOrderRecId).Select(w => w.Status).SingleAsync(ct);
            _db.Entry(card).Property(c => c.Version).OriginalValue = cmd.Version;

            string? error = null;
            switch (cmd.Action)
            {
                case WorkCardAction.Submit:
                    if (card.Status is not (WorkExecutionStatuses.Draft or WorkExecutionStatuses.Rejected)) error = "Przekazać można kartę roboczą lub odrzuconą (po poprawie).";
                    else if (!WorkOrderRules.AcceptsExecution(orderStatus)) error = $"Zlecenie nie przyjmuje nowego wykonania (stan: {orderStatus}).";
                    else
                    {
                        card.Status = WorkExecutionStatuses.Submitted; card.StatusReason = null;
                        AddReview(card, "Submit", null, cmd);
                    }
                    break;
                case WorkCardAction.Approve:
                case WorkCardAction.Reject:
                    if (card.Status != WorkExecutionStatuses.Submitted) error = "Decyzję można podjąć tylko dla karty przekazanej do akceptacji.";
                    else if (orderStatus is not (WorkOrderStatuses.Released or WorkOrderStatuses.OnHold)) error = $"Zlecenie w stanie {orderStatus} nie przyjmuje decyzji o kartach.";
                    else if (cmd.Action == WorkCardAction.Reject && reason == null) error = "Podaj powód odrzucenia.";
                    else if (cmd.Action == WorkCardAction.Approve)
                    {
                        card.Status = WorkExecutionStatuses.Approved; card.StatusReason = null;
                        AddReview(card, "Approve", reason, cmd);
                    }
                    else
                    {
                        card.Status = WorkExecutionStatuses.Rejected; card.StatusReason = reason;
                        AddReview(card, "Reject", reason, cmd);
                    }
                    break;
                case WorkCardAction.Withdraw:
                    if (card.Status is not (WorkExecutionStatuses.Draft or WorkExecutionStatuses.Rejected or WorkExecutionStatuses.Submitted)) error = "Wycofać można kartę roboczą, przekazaną lub odrzuconą.";
                    else if (reason == null) error = "Podaj powód wycofania.";
                    else
                    {
                        card.Status = WorkExecutionStatuses.Withdrawn; card.StatusReason = reason;
                        AddReview(card, "Withdraw", reason, cmd);
                    }
                    break;
                default: // Reverse: korekta zaakceptowanej karty
                    if (card.Status != WorkExecutionStatuses.Approved) error = "Odwrócić można tylko kartę zaakceptowaną.";
                    else if (reason == null) error = "Podaj powód odwrócenia.";
                    else if (await _db.WorkExecutionReversals.AnyAsync(r => r.CardRecId == card.RecId, ct)) error = "Karta została już odwrócona.";
                    else
                    {
                        _db.WorkExecutionReversals.Add(new WorkExecutionReversal
                        {
                            CardRecId = card.RecId, Reason = reason, ReversedDateTime = DateTime.UtcNow, ReversedByEmployeeId = cmd.EmployeeId, ReversedByAccount = cmd.Account
                        });
                    }
                    break;
            }
            if (error != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
                _db.ChangeTracker.Clear();
                return Fail(WorkOrderOutcome.Invalid, error);
            }
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(WorkOrderOutcome.Ok, card.RecId, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Karta została zmieniona przez inną osobę. Odśwież stronę i sprawdź stan.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Karta została zmieniona równolegle. Odśwież stronę i sprawdź stan.");
        }
    }

    private void AddReview(WorkExecutionCard card, string action, string? reason, WorkCardTransition cmd)
        => _db.WorkExecutionReviews.Add(new WorkExecutionReview
        {
            CardRecId = card.RecId, Action = action, Reason = reason, ChangedDateTime = DateTime.UtcNow, ChangedByEmployeeId = cmd.EmployeeId, ChangedByAccount = cmd.Account
        });

    private async Task<WorkCardResult> SaveAsync(long id, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return new(WorkOrderOutcome.Ok, id, Array.Empty<string>());
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return Fail(WorkOrderOutcome.Conflict, "Karta została zmieniona przez inną osobę. Odśwież stronę i sprawdź stan.");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<List<string>> ValidateAsync(WorkCardDraft d, CancellationToken ct)
    {
        var errors = new List<string>();
        if (d.Hours <= 0 || d.Hours > 24) errors.Add("Czas pracy musi być większy od 0 i nie większy niż 24 godziny.");
        else if (decimal.Round(d.Hours, 2) != d.Hours) errors.Add("Czas pracy może mieć najwyżej 2 miejsca po przecinku.");
        if (d.WorkDate > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)) errors.Add("Data pracy nie może być z przyszłości.");
        if (string.IsNullOrWhiteSpace(d.Result)) errors.Add("Podaj wynik pracy.");
        if (d.Qty != null && (d.Qty <= 0 || decimal.Round(d.Qty.Value, 4) != d.Qty)) errors.Add("Ilość musi być dodatnia i mieć najwyżej 4 miejsca po przecinku.");
        if ((d.Qty == null) != string.IsNullOrWhiteSpace(d.UnitCode)) errors.Add("Ilość i jednostka podawane są razem.");
        if (!await _db.Employees.AsNoTracking().AnyAsync(e => e.RecId == d.ExecutorEmployeeId && e.IsActive, ct))
            errors.Add("Wykonawca nie istnieje lub jest nieaktywny.");
        return errors;
    }

    private Task<WorkExecutionCard?> FindByKeyAsync(long workOrderId, Guid key, CancellationToken ct)
        => _db.WorkExecutionCards.AsNoTracking().FirstOrDefaultAsync(c => c.WorkOrderRecId == workOrderId && c.RequestKey == key, ct);
}
