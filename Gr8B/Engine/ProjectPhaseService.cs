using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

/// <summary>Stabilne kody faz projektu (spec. 04, 7.3). Logika opiera się na kodach, nie na RecId słownika.</summary>
public static class ProjectPhaseCodes
{
    public const string Created = "CREATED";
    public const string InProgress = "IN_PROGRESS";
    public const string Executed = "EXECUTED";
    public const string Closed = "CLOSED";
    public const string OnHold = "ON_HOLD";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlyList<string> All = new[] { Created, InProgress, Executed, Closed, OnHold, Cancelled };

    public static string NameOf(string? code) => code switch
    {
        Created => "Utworzony",
        InProgress => "W realizacji",
        Executed => "Wykonany",
        Closed => "Zamknięty",
        OnHold => "Wstrzymany",
        Cancelled => "Anulowany",
        _ => code ?? "-"
    };

    /// <summary>Projekt w tej fazie może być celem nowego zamówienia (spec. 05, OP-02): nie wstrzymany, zamknięty ani anulowany.</summary>
    public static bool AcceptsNewOrders(string? code) => code is Created or InProgress or Executed;

    /// <summary>
    /// Dozwolone przejścia: Utworzony → W realizacji → Wykonany → Zamknięty. Wstrzymać można każdą fazę otwartą; wznowienie
    /// wraca do fazy sprzed wstrzymania. Anulować można każdą fazę otwartą. Zamknięty i Anulowany są końcowe.
    /// </summary>
    public static IReadOnlyList<string> AllowedTargets(string phase, string? beforeHold) => phase switch
    {
        Created => new[] { InProgress, OnHold, Cancelled },
        InProgress => new[] { Executed, OnHold, Cancelled },
        Executed => new[] { Closed, OnHold, Cancelled },
        OnHold when beforeHold is Created or InProgress or Executed => new[] { beforeHold, Cancelled },
        OnHold => new[] { Cancelled },
        _ => Array.Empty<string>()
    };
}

/// <summary>
/// Zmiana fazy. <paramref name="ExpectedVersion"/> to wersja wiersza projektu z formularza (xmin): po każdej zmianie projektu,
/// także po cyklu wstrzymanie/wznowienie wracającym do tej samej fazy, stary formularz jest odrzucany jako konflikt.
/// Klucz żądania jest powiązany z treścią (faza docelowa i powód): ten sam klucz z inną treścią jest konfliktem.
/// </summary>
public sealed record ChangeProjectPhaseCommand(
    string DataAreaId, long ProjectId, string ExpectedPhase, string TargetPhase, string? Reason, Guid RequestKey, string Account, bool HasExceptionRight,
    uint? ExpectedVersion = null);

public enum PhaseChangeOutcome { Changed, Repeated, Invalid, Conflict, NotFound }

public sealed record PhaseChangeResult(PhaseChangeOutcome Outcome, IReadOnlyList<string> Errors)
{
    public bool Success => Outcome is PhaseChangeOutcome.Changed or PhaseChangeOutcome.Repeated;
}

public interface IProjectPhaseService
{
    Task<PhaseChangeResult> ChangeAsync(ChangeProjectPhaseCommand command, CancellationToken ct = default);
}

/// <summary>
/// TSK-029: zmiana fazy projektu jako jawna operacja z dziennikiem. Zamknięcie i anulowanie sprawdzają otwarte części
/// (<see cref="ProjectMeasuresService"/>) pod blokadą projektu i jego zamówień, więc równoległa realizacja, zmiana warunków
/// lub potwierdzenie zamówienia nie wejdzie pomiędzy sprawdzenie a zapis. Zamknięcie z otwartymi częściami wymaga prawa
/// <see cref="Gr8B.Security.OperationRights.ProjectCloseWithException"/> i powodu (<see cref="ProjectClosePolicy"/>);
/// anulowanie wymaga powodu i braku otwartych części. Faza nie zmienia statusów dokumentów.
/// </summary>
public sealed class ProjectPhaseService : IProjectPhaseService
{
    public const int MaxReasonLength = 500;

    private readonly AppDbContext _db;
    private readonly IProjectMeasuresService _measures;

    public ProjectPhaseService(AppDbContext db, IProjectMeasuresService measures)
    {
        _db = db;
        _measures = measures;
    }

    public async Task<PhaseChangeResult> ChangeAsync(ChangeProjectPhaseCommand cmd, CancellationToken ct = default)
    {
        if (!await _db.ProjTables.InCompany(cmd.DataAreaId).AnyAsync(p => p.RecId == cmd.ProjectId, ct))
            return Fail(PhaseChangeOutcome.NotFound, "Projekt nie istnieje w tej spółce.");
        var reason = string.IsNullOrWhiteSpace(cmd.Reason) ? null : cmd.Reason.Trim();
        if (reason?.Length > MaxReasonLength)
            return Fail(PhaseChangeOutcome.Invalid, $"Powód może mieć najwyżej {MaxReasonLength} znaków.");

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await LockAsync<ProjTable>("FOR UPDATE", new[] { cmd.ProjectId }, ct);
            var project = await _db.ProjTables.InCompany(cmd.DataAreaId).SingleAsync(p => p.RecId == cmd.ProjectId, ct);
            // Ponowienie rozpoznawane pod blokadą: równoległe identyczne żądanie czeka na pierwsze i widzi jego wpis w dzienniku.
            var repeat = await RepeatOutcomeAsync(cmd, reason, ct);
            if (repeat != null)
            {
                await tx.RollbackAsync(CancellationToken.None);
                _db.ChangeTracker.Clear();
                return repeat;
            }
            if (cmd.ExpectedVersion != null && project.Version != cmd.ExpectedVersion)
                return await RollbackAsync(tx, PhaseChangeOutcome.Conflict,
                    "Projekt został zmieniony od otwarcia formularza (np. wstrzymany i wznowiony). Odśwież kartę i ponów zmianę fazy.");
            if (project.PhaseCode != cmd.ExpectedPhase)
                return await RollbackAsync(tx, PhaseChangeOutcome.Conflict,
                    $"Faza projektu została zmieniona przez inną osobę na „{ProjectPhaseCodes.NameOf(project.PhaseCode)}”. Odśwież kartę.");
            if (!ProjectPhaseCodes.AllowedTargets(project.PhaseCode, project.PhaseBeforeHold).Contains(cmd.TargetPhase))
                return await RollbackAsync(tx, PhaseChangeOutcome.Invalid,
                    $"Z fazy „{ProjectPhaseCodes.NameOf(project.PhaseCode)}” nie można przejść do „{ProjectPhaseCodes.NameOf(cmd.TargetPhase)}”.");

            var isException = false;
            string? openIssues = null;
            if (cmd.TargetPhase is ProjectPhaseCodes.Closed or ProjectPhaseCodes.Cancelled)
            {
                // Zamówienia projektu są blokowane do odczytu: realizacje, odwrócenia i zmiany warunków blokują je do zapisu.
                var orders = await _db.SalesOrders.AsNoTracking().InCompany(cmd.DataAreaId).Where(o => o.ProjId == cmd.ProjectId)
                    .OrderBy(o => o.RecId).Select(o => o.RecId).ToListAsync(ct);
                await LockAsync<SalesOrder>("FOR SHARE", orders, ct);
                var measures = (await _measures.ForProjectAsync(cmd.DataAreaId, cmd.ProjectId, ct))!;
                if (cmd.TargetPhase == ProjectPhaseCodes.Closed)
                {
                    var decision = ProjectClosePolicy.Decide(measures, cmd.HasExceptionRight, reason);
                    if (!decision.Allowed)
                        return await RollbackAsync(tx, PhaseChangeOutcome.Invalid, decision.Error!);
                    isException = decision.IsException;
                }
                else
                {
                    if (reason == null)
                        return await RollbackAsync(tx, PhaseChangeOutcome.Invalid, "Anulowanie projektu wymaga powodu.");
                    if (measures.CloseIssues.Count > 0)
                        return await RollbackAsync(tx, PhaseChangeOutcome.Invalid,
                            $"Projekt ma otwarte części ({measures.CloseIssues.Count}). Zamknij je przed anulowaniem projektu.");
                }
                if (isException)
                    openIssues = Truncate(string.Join("\n", measures.CloseIssues.Select(i => $"{i.Document}: {i.Message}")), 4000);
            }

            var from = project.PhaseCode;
            project.PhaseBeforeHold = cmd.TargetPhase == ProjectPhaseCodes.OnHold ? from : null;
            project.PhaseCode = cmd.TargetPhase;
            project.ModifiedDate = DateTime.UtcNow;
            project.ModifiedBy = cmd.Account;
            _db.ProjectPhaseChanges.Add(new ProjectPhaseChange
            {
                DataAreaId = cmd.DataAreaId, ProjectRecId = project.RecId, RequestKey = cmd.RequestKey, FromPhase = from, ToPhase = cmd.TargetPhase,
                Reason = reason, IsException = isException, OpenIssues = openIssues, ChangedDateTime = DateTime.UtcNow, ChangedByAccount = cmd.Account
            });
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(PhaseChangeOutcome.Changed, Array.Empty<string>());
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            var reason2 = string.IsNullOrWhiteSpace(cmd.Reason) ? null : cmd.Reason.Trim();
            return await RepeatOutcomeAsync(cmd, reason2, ct)
                ?? Fail(PhaseChangeOutcome.Conflict, "Faza projektu została zmieniona równolegle. Odśwież kartę.");
        }
    }

    /// <summary>Blokuje projekt do odczytu na czas transakcji potwierdzenia zamówienia (wyklucza równoległe zamknięcie).</summary>
    internal static async Task LockProjectForShareAsync(AppDbContext db, long projectId, CancellationToken ct)
    {
        var entity = db.Model.FindEntityType(typeof(ProjTable))!;
        await db.Database.ExecuteSqlRawAsync(
            $"SELECT 1 FROM \"{entity.GetSchema()}\".\"{entity.GetTableName()}\" WHERE \"RecId\" = {{0}} FOR SHARE", new object[] { projectId }, ct);
    }

    private async Task LockAsync<T>(string mode, IReadOnlyList<long> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return;
        var entity = _db.Model.FindEntityType(typeof(T))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await _db.Database.ExecuteSqlRawAsync(
            $"SELECT 1 FROM {table} WHERE \"RecId\" = ANY({{0}}) ORDER BY \"RecId\" {mode}", new object[] { ids.ToArray() }, ct);
    }

    /// <summary>
    /// Wpis dziennika z tym samym kluczem: ta sama treść (faza docelowa, powód) to bezpieczne ponowienie, inna treść to konflikt
    /// (klucz nie może zatwierdzić innej zmiany). Brak wpisu: null.
    /// </summary>
    private async Task<PhaseChangeResult?> RepeatOutcomeAsync(ChangeProjectPhaseCommand cmd, string? reason, CancellationToken ct)
    {
        var prior = await _db.ProjectPhaseChanges.AsNoTracking()
            .Where(c => c.ProjectRecId == cmd.ProjectId && c.RequestKey == cmd.RequestKey && c.DataAreaId == cmd.DataAreaId)
            .Select(c => new { c.ToPhase, c.Reason }).FirstOrDefaultAsync(ct);
        if (prior == null) return null;
        return prior.ToPhase == cmd.TargetPhase && prior.Reason == reason
            ? new(PhaseChangeOutcome.Repeated, Array.Empty<string>())
            : Fail(PhaseChangeOutcome.Conflict, "Ten formularz zmiany fazy został już użyty z inną treścią. Odśwież kartę.");
    }

    private async Task<PhaseChangeResult> RollbackAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx, PhaseChangeOutcome outcome, string error)
    {
        await tx.RollbackAsync(CancellationToken.None);
        _db.ChangeTracker.Clear();
        return Fail(outcome, error);
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];

    private static PhaseChangeResult Fail(PhaseChangeOutcome outcome, string error) => new(outcome, new[] { error });
}
