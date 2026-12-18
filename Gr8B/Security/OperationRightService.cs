using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Security;

public enum RightChangeResult { Changed, Unchanged, NotFound, Invalid, Conflict }

/// <summary>
/// Prawa operacji w spółce (US-035). Kontrola czyta bazę przy każdym wywołaniu (bez pamięci podręcznej):
/// cofnięcie prawa lub członkostwa działa od następnej operacji, także w zadaniu w tle. Admin nie jest obejściem.
/// </summary>
/// <summary>Wynik zastosowania szablonu roli: co nadano, co już było, co pominięto jako cofnięte i co się nie zapisało.</summary>
public sealed record RoleTemplateResult(int Granted, int AlreadyHeld, IReadOnlyList<string> SkippedRevoked, IReadOnlyList<string> Failed)
{
    public string Describe()
    {
        var parts = new List<string> { $"Nadano: {Granted}, już posiadane: {AlreadyHeld}." };
        if (SkippedRevoked.Count > 0)
            parts.Add($"Pominięto cofnięte prawa (ponowne nadanie wymaga jawnej decyzji przy prawie): {string.Join(", ", SkippedRevoked)}.");
        if (Failed.Count > 0)
            parts.Add($"Nie zapisano (odśwież stronę i ponów): {string.Join(", ", Failed)}.");
        return string.Join(" ", parts);
    }
}

public interface IOperationRightService
{
    /// <summary>Prawo przysługuje, gdy spółka jest aktywna, konto jest jej aktywnym członkiem i ma aktywny przydział. Inaczej odmowa.</summary>
    Task<bool> HasAsync(string? accountId, string? dataAreaId, string right, CancellationToken ct = default);

    Task<RightChangeResult> GrantAsync(long companyRecId, string userId, string right, string actorId, uint? version, string? source = null, CancellationToken ct = default);

    Task<RightChangeResult> RevokeAsync(long companyRecId, string userId, string right, string actorId, uint version, CancellationToken ct = default);

    /// <summary>Nadaje kontu w spółce wszystkie prawa szablonu roli, których jeszcze nie ma (każde jako osobny, audytowany przydział).</summary>
    Task<RoleTemplateResult> ApplyRoleTemplateDetailedAsync(long companyRecId, string userId, string roleName, string actorId, CancellationToken ct = default);

    Task<int> ApplyRoleTemplateAsync(long companyRecId, string userId, string roleName, string actorId, CancellationToken ct = default);

    Task<RightChangeResult> AddToMatrixAsync(string roleName, string right, string actorId, CancellationToken ct = default);

    Task<RightChangeResult> RemoveFromMatrixAsync(string roleName, string right, string actorId, CancellationToken ct = default);
}

public sealed class OperationRightService : IOperationRightService
{
    private readonly AppDbContext _db;

    public OperationRightService(AppDbContext db) => _db = db;

    public async Task<bool> HasAsync(string? accountId, string? dataAreaId, string right, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(accountId) || string.IsNullOrWhiteSpace(dataAreaId) || !OperationRights.IsKnown(right))
            return false;
        var code = dataAreaId.Trim().ToUpperInvariant();
        return await (from c in _db.Companies.AsNoTracking()
                      join m in _db.CompanyMemberships.AsNoTracking() on c.RecId equals m.CompanyRecId
                      join a in _db.OperationRightAssignments.AsNoTracking() on c.RecId equals a.CompanyRecId
                      where c.DataAreaId == code && c.IsActive
                            && m.UserId == accountId && m.RevokedDateTime == null
                            && a.UserId == accountId && a.RightCode == right && a.RevokedDateTime == null
                      select a.RecId).AnyAsync(ct);
    }

    public async Task<RightChangeResult> GrantAsync(long companyRecId, string userId, string right, string actorId, uint? version, string? source = null, CancellationToken ct = default)
    {
        if (!OperationRights.IsKnown(right) || string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(actorId))
            return RightChangeResult.Invalid;
        // Prawo nadaje się tylko aktywnemu członkowi aktywnej spółki: przydział nie zastępuje członkostwa.
        var eligible = await (from c in _db.Companies.AsNoTracking()
                              join m in _db.CompanyMemberships.AsNoTracking() on c.RecId equals m.CompanyRecId
                              where c.RecId == companyRecId && c.IsActive && m.UserId == userId && m.RevokedDateTime == null
                              select c.RecId).AnyAsync(ct);
        if (!eligible)
            return RightChangeResult.NotFound;

        var now = DateTime.UtcNow;
        var row = await _db.OperationRightAssignments.SingleOrDefaultAsync(
            a => a.CompanyRecId == companyRecId && a.UserId == userId && a.RightCode == right, ct);
        if (row == null)
        {
            _db.OperationRightAssignments.Add(new OperationRightAssignment
            {
                CompanyRecId = companyRecId, UserId = userId, RightCode = right, GrantedDateTime = now, GrantedBy = actorId
            });
        }
        else if (row.RevokedDateTime == null)
        {
            return RightChangeResult.Unchanged;
        }
        else
        {
            // Ponowne nadanie cofniętego przydziału wymaga tokenu strony, na której zapadła decyzja.
            if (version == null || row.Version != version.Value)
                return RightChangeResult.Conflict;
            _db.Entry(row).Property(a => a.Version).OriginalValue = version.Value;
            row.RevokedDateTime = null;
            row.RevokedBy = null;
            row.GrantedDateTime = now;
            row.GrantedBy = actorId;
        }
        _db.OperationRightChangeLogs.Add(Log("Assignment", companyRecId, userId, null, right, "Grant", actorId, now, source));
        return await SaveAsync(ct);
    }

    public async Task<RightChangeResult> RevokeAsync(long companyRecId, string userId, string right, string actorId, uint version, CancellationToken ct = default)
    {
        if (!OperationRights.IsKnown(right) || string.IsNullOrWhiteSpace(actorId))
            return RightChangeResult.Invalid;
        var row = await _db.OperationRightAssignments.SingleOrDefaultAsync(
            a => a.CompanyRecId == companyRecId && a.UserId == userId && a.RightCode == right, ct);
        if (row == null)
            return RightChangeResult.NotFound;
        if (row.Version != version)
            return RightChangeResult.Conflict;
        if (row.RevokedDateTime != null)
            return RightChangeResult.Unchanged;
        var now = DateTime.UtcNow;
        _db.Entry(row).Property(a => a.Version).OriginalValue = version;
        row.RevokedDateTime = now;
        row.RevokedBy = actorId;
        _db.OperationRightChangeLogs.Add(Log("Assignment", companyRecId, userId, null, right, "Revoke", actorId, now, null));
        return await SaveAsync(ct);
    }

    public async Task<int> ApplyRoleTemplateAsync(long companyRecId, string userId, string roleName, string actorId, CancellationToken ct = default)
        => (await ApplyRoleTemplateDetailedAsync(companyRecId, userId, roleName, actorId, ct)).Granted;

    /// <summary>
    /// Szablon roli nadaje brakujące prawa, ale nie wznawia cofniętych: ponowne nadanie to jawna decyzja z tokenem wersji
    /// (<see cref="GrantAsync"/>). Wynik wymienia prawa nadane, już posiadane, pominięte jako cofnięte oraz te, których zapis się nie powiódł.
    /// </summary>
    public async Task<RoleTemplateResult> ApplyRoleTemplateDetailedAsync(long companyRecId, string userId, string roleName, string actorId, CancellationToken ct = default)
    {
        var rights = await _db.RoleOperationRights.AsNoTracking()
            .Where(r => r.RoleName == roleName).Select(r => r.RightCode).OrderBy(r => r).ToListAsync(ct);
        var revoked = (await _db.OperationRightAssignments.AsNoTracking()
            .Where(a => a.CompanyRecId == companyRecId && a.UserId == userId && a.RevokedDateTime != null && rights.Contains(a.RightCode))
            .Select(a => a.RightCode).ToListAsync(ct)).ToHashSet();
        int granted = 0, held = 0;
        var skipped = new List<string>();
        var failed = new List<string>();
        foreach (var right in rights)
        {
            if (revoked.Contains(right)) { skipped.Add(right); continue; }
            switch (await GrantAsync(companyRecId, userId, right, actorId, null, "Role:" + roleName, ct))
            {
                case RightChangeResult.Changed: granted++; break;
                case RightChangeResult.Unchanged: held++; break;
                default: failed.Add(right); break;
            }
        }
        return new RoleTemplateResult(granted, held, skipped, failed);
    }

    public async Task<RightChangeResult> AddToMatrixAsync(string roleName, string right, string actorId, CancellationToken ct = default)
    {
        if (!OperationRights.IsKnown(right) || string.IsNullOrWhiteSpace(roleName) || string.IsNullOrWhiteSpace(actorId))
            return RightChangeResult.Invalid;
        if (await _db.RoleOperationRights.AnyAsync(r => r.RoleName == roleName && r.RightCode == right, ct))
            return RightChangeResult.Unchanged;
        _db.RoleOperationRights.Add(new RoleOperationRight { RoleName = roleName, RightCode = right });
        _db.OperationRightChangeLogs.Add(Log("Matrix", null, null, roleName, right, "Grant", actorId, DateTime.UtcNow, null));
        return await SaveAsync(ct);
    }

    public async Task<RightChangeResult> RemoveFromMatrixAsync(string roleName, string right, string actorId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(actorId))
            return RightChangeResult.Invalid;
        var row = await _db.RoleOperationRights.SingleOrDefaultAsync(r => r.RoleName == roleName && r.RightCode == right, ct);
        if (row == null)
            return RightChangeResult.Unchanged;
        _db.RoleOperationRights.Remove(row);
        _db.OperationRightChangeLogs.Add(Log("Matrix", null, null, roleName, right, "Revoke", actorId, DateTime.UtcNow, null));
        return await SaveAsync(ct);
    }

    private static OperationRightChangeLog Log(string kind, long? company, string? user, string? role, string right, string action,
        string actor, DateTime at, string? source)
        => new()
        {
            Kind = kind, CompanyRecId = company, UserId = user, RoleName = role, RightCode = right, Action = action,
            ActorUserId = actor, ChangedDateTime = at, Source = source
        };

    /// <summary>Równoległa zmiana (xmin) lub równoległe nadanie tego samego przydziału kończą się konfliktem; dziennik nie zostaje częściowo zapisany.</summary>
    private async Task<RightChangeResult> SaveAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return RightChangeResult.Changed;
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return RightChangeResult.Conflict;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        {
            _db.ChangeTracker.Clear();
            return RightChangeResult.Conflict;
        }
    }
}
