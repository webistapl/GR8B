using System.Data;
using Gr8B.Data;
using Gr8B.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Gr8B.Security;

public sealed class BootstrapOptions
{
    public bool Enabled { get; set; }
    public string? AdminUserName { get; set; }
    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
}

public enum BootstrapStatus
{
    Created,
    AlreadyExists,
    Disabled,
    InvalidConfiguration,
    Conflict,
    Failed
}

public sealed record BootstrapResult(BootstrapStatus Status, string Message)
{
    /// <summary>Kod zakończenia procesu: 0 tylko dla utworzenia lub istniejącego administratora.</summary>
    public int ExitCode => Status is BootstrapStatus.Created or BootstrapStatus.AlreadyExists ? 0 : 1;
}

/// <summary>
/// Jawna komenda <c>--bootstrap-admin</c>. Jedyne miejsce, które tworzy role i pierwszego administratora.
/// Operacja jest atomowa (jedna transakcja Serializable) i idempotentna: gdy administrator istnieje,
/// nic nie zmienia i nie resetuje hasła. Kolizja nazwy lub e-maila nie promuje innego konta.
/// </summary>
public class AdminBootstrapper
{
    private readonly AuthDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly BootstrapOptions _options;

    public AdminBootstrapper(
        AuthDbContext db,
        UserManager<ApplicationUser> users,
        RoleManager<IdentityRole> roles,
        IOptions<BootstrapOptions> options)
    {
        _db = db;
        _users = users;
        _roles = roles;
        _options = options.Value;
    }

    public async Task<BootstrapResult> RunAsync(CancellationToken ct = default)
    {
        if (!_options.Enabled)
            return new(BootstrapStatus.Disabled, "Bootstrap jest wyłączony. Ustaw Bootstrap:Enabled=true w konfiguracji spoza repozytorium.");

        if (string.IsNullOrWhiteSpace(_options.AdminUserName)
            || string.IsNullOrWhiteSpace(_options.AdminEmail)
            || string.IsNullOrEmpty(_options.AdminPassword))
            return new(BootstrapStatus.InvalidConfiguration,
                "Brak Bootstrap:AdminUserName, Bootstrap:AdminEmail lub Bootstrap:AdminPassword w konfiguracji.");

        try
        {
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(() => RunInTransactionAsync(ct));
        }
        catch (Exception ex)
        {
            // Bez szczegółów konfiguracji w komunikacie; transakcja została wycofana.
            return new(BootstrapStatus.Failed, $"Bootstrap nie powiódł się: {ex.GetType().Name}.");
        }
    }

    private async Task<BootstrapResult> RunInTransactionAsync(CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var adminRoleName = AuthorizationPolicies.AdminRole;
        var adminRole = await _roles.FindByNameAsync(adminRoleName);
        if (adminRole != null)
        {
            var admins = await _users.GetUsersInRoleAsync(adminRoleName);
            if (admins.Count > 0)
                return new(BootstrapStatus.AlreadyExists, "Administrator już istnieje. Nie wprowadzono zmian.");
        }

        if (await _users.FindByNameAsync(_options.AdminUserName!) != null
            || await _users.FindByEmailAsync(_options.AdminEmail!) != null)
            return new(BootstrapStatus.Conflict,
                "Konto o podanej nazwie lub e-mailu już istnieje i nie jest administratorem. Nie nadano uprawnień.");

        foreach (var role in new[] { adminRoleName }.Concat(AuthorizationPolicies.BusinessRoles))
        {
            if (await _roles.RoleExistsAsync(role)) continue;
            var created = await _roles.CreateAsync(new IdentityRole(role));
            if (!created.Succeeded)
                return Failed("tworzenie roli", created);
        }

        var admin = new ApplicationUser
        {
            UserName = _options.AdminUserName,
            Email = _options.AdminEmail,
            EmailConfirmed = true
        };

        var createUser = await _users.CreateAsync(admin, _options.AdminPassword!);
        if (!createUser.Succeeded)
            return Failed("tworzenie konta", createUser);

        var addRole = await _users.AddToRoleAsync(admin, adminRoleName);
        if (!addRole.Succeeded)
            return Failed("nadanie roli", addRole);

        await tx.CommitAsync(ct);
        return new(BootstrapStatus.Created, "Utworzono role oraz konto administratora.");
    }

    private static BootstrapResult Failed(string step, IdentityResult result)
        => new(BootstrapStatus.Failed,
            $"Bootstrap nie powiódł się ({step}): {string.Join("; ", result.Errors.Select(e => e.Code))}. Transakcję wycofano.");
}
