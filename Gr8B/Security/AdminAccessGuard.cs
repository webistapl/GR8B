using System.Data;
using Gr8B.Data;
using Gr8B.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Security;

public enum AdminOperationStatus
{
    Succeeded,
    NotFound,
    SelfProtected,
    LastAdminProtected,
    Failed,
    ConcurrencyConflict
}

public sealed record AdminOperationResult(AdminOperationStatus Status, string? Error = null)
{
    public bool Succeeded => Status == AdminOperationStatus.Succeeded;
}

/// <summary>
/// Operacje odbierające dostęp (usunięcie, blokada konta). Sprawdzenie warunków i zapis
/// wykonywane są w jednej transakcji Serializable; konflikt wycofuje operację.
/// Chroni własne konto oraz ostatniego aktywnego administratora.
/// Konflikt serializacji PostgreSQL (40001, 40P01) ponawia całą transakcję z ponownym sprawdzeniem
/// warunków, najwyżej <see cref="MaxAttempts"/> razy; po wyczerpaniu zwraca ConcurrencyConflict bez zmian.
/// Współbieżność na rzeczywistym PostgreSQL weryfikuje PostgreSqlAdminGuardConcurrencyTests (TSK-063).
/// </summary>
public class AdminAccessGuard
{
    public const int MaxAttempts = 3;

    private readonly AuthDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AdminAccessGuard(AuthDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public Task<AdminOperationResult> DeleteUserAsync(string targetId, string? actingUserId, CancellationToken ct = default)
        => RunAsync(targetId, actingUserId, _ => true, (u, _) => _users.DeleteAsync(u), ct);

    /// <summary>Przełącza blokadę. Odblokowanie nie odbiera dostępu, więc nie podlega ochronie.</summary>
    public Task<AdminOperationResult> ToggleLockoutAsync(string targetId, string? actingUserId, CancellationToken ct = default)
        => RunAsync(targetId, actingUserId, u => !IsLocked(u, DateTimeOffset.UtcNow), async (u, locking) =>
        {
            if (locking)
            {
                u.LockoutEnabled = true;
                u.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
            }
            else
            {
                u.LockoutEnd = null;
            }
            return await _users.UpdateAsync(u);
        }, ct);

    private async Task<AdminOperationResult> RunAsync(
        string targetId,
        string? actingUserId,
        Func<ApplicationUser, bool> revokesAccess,
        Func<ApplicationUser, bool, Task<IdentityResult>> operation,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(targetId))
            return new AdminOperationResult(AdminOperationStatus.NotFound);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await _db.Database.CreateExecutionStrategy().ExecuteAsync(
                    () => AttemptAsync(targetId, actingUserId, revokesAccess, operation, attempt, ct));
            }
            catch (Exception ex) when (IsConcurrencyConflict(ex))
            {
                // Transakcja została wycofana; nic nie zostało zapisane.
                if (attempt >= MaxAttempts)
                    return new AdminOperationResult(AdminOperationStatus.ConcurrencyConflict,
                        "Operacja została odrzucona z powodu równoległej zmiany. Odśwież listę i spróbuj ponownie.");

                // Losowe opóźnienie rosnące z numerem próby rozbija synchroniczne ponowienia dwóch sesji,
                // które inaczej mogłyby ponownie wejść w ten sam konflikt serializacji.
                await Task.Delay(Random.Shared.Next(15, 60) * attempt, ct);
            }
        }
    }

    /// <summary>
    /// Punkt synchronizacji dla testów współbieżności: wywoływany po sprawdzeniu warunków,
    /// a przed zapisem, w ramach otwartej transakcji. W produkcji nic nie robi.
    /// </summary>
    protected virtual Task AfterChecksAsync(int attempt, CancellationToken ct) => Task.CompletedTask;

    private async Task<AdminOperationResult> AttemptAsync(
        string targetId,
        string? actingUserId,
        Func<ApplicationUser, bool> revokesAccess,
        Func<ApplicationUser, bool, Task<IdentityResult>> operation,
        int attempt,
        CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var user = await _users.FindByIdAsync(targetId);
        if (user == null)
            return new AdminOperationResult(AdminOperationStatus.NotFound);

        var revokes = revokesAccess(user);
        if (revokes)
        {
            if (string.Equals(user.Id, actingUserId, StringComparison.Ordinal))
                return new AdminOperationResult(AdminOperationStatus.SelfProtected,
                    "Nie można usunąć ani zablokować własnego konta.");

            var activeAdmins = await GetActiveAdminIdsAsync(ct);
            if (activeAdmins.Contains(user.Id) && !activeAdmins.Any(id => id != user.Id))
                return new AdminOperationResult(AdminOperationStatus.LastAdminProtected,
                    "Nie można usunąć ani zablokować ostatniego aktywnego administratora.");
        }

        await AfterChecksAsync(attempt, ct);

        var result = await operation(user, revokes);
        if (!result.Succeeded)
            return new AdminOperationResult(AdminOperationStatus.Failed,
                string.Join(", ", result.Errors.Select(e => e.Description)));

        await tx.CommitAsync(ct);
        return new AdminOperationResult(AdminOperationStatus.Succeeded);
    }

    private static bool IsConcurrencyConflict(Exception ex)
    {
        for (var e = ex; e != null; e = e.InnerException!)
        {
            if (e is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected })
                return true;
            if (e.InnerException == null) break;
        }
        return false;
    }
    private async Task<HashSet<string>> GetActiveAdminIdsAsync(CancellationToken ct)
    {
        var admins = await (
            from u in _db.Users.AsNoTracking()
            join ur in _db.UserRoles on u.Id equals ur.UserId
            join r in _db.Roles on ur.RoleId equals r.Id
            where r.NormalizedName == AuthorizationPolicies.AdminRole.ToUpperInvariant()
            select new { u.Id, u.LockoutEnabled, u.LockoutEnd }).ToListAsync(ct);

        // Filtr po stronie klienta: porównania DateTimeOffset nie są przenośne między providerami.
        var now = DateTimeOffset.UtcNow;
        return admins
            .Where(a => !(a.LockoutEnabled && a.LockoutEnd.HasValue && a.LockoutEnd.Value > now))
            .Select(a => a.Id)
            .ToHashSet();
    }

    private static bool IsLocked(ApplicationUser u, DateTimeOffset now)
        => u.LockoutEnabled && u.LockoutEnd.HasValue && u.LockoutEnd.Value > now;
}
