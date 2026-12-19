using Gr8B.Data;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Gr8B.Infrastructure;

/// <summary>
/// Gotowość wymaga, aby historia migracji obu schematów była dokładnie zgodna z migracjami
/// wbudowanymi w obraz. Kontrola tylko czyta historię: rola aplikacji nie wykonuje DDL ani migracji.
/// </summary>
public sealed class DatabaseReadinessCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await EvaluateAsync(
            scope.ServiceProvider.GetRequiredService<AuthDbContext>(),
            scope.ServiceProvider.GetRequiredService<AppDbContext>(),
            cancellationToken);
    }

    public static async Task<HealthCheckResult> EvaluateAsync(AuthDbContext auth, AppDbContext business, CancellationToken cancellationToken = default)
    {
        var problems = new List<string>();
        await CompareAsync("auth", auth, problems, cancellationToken);
        await CompareAsync("erp", business, problems, cancellationToken);
        if (problems.Count > 0)
            return HealthCheckResult.Unhealthy(string.Join(" ", problems));

        // Zapytania do obu schematów sprawdzają także uprawnienia roli aplikacji.
        await auth.Users.AsNoTracking().AnyAsync(cancellationToken);
        await business.Companies.AsNoTracking().AnyAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }

    private static async Task CompareAsync(string schema, DbContext db, List<string> problems, CancellationToken cancellationToken)
    {
        var expected = db.Database.GetMigrations().ToList();
        var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        var missing = expected.Except(applied, StringComparer.Ordinal).ToList();
        var unknown = applied.Except(expected, StringComparer.Ordinal).ToList();
        if (missing.Count > 0)
            problems.Add($"Schemat {schema}: brak {missing.Count} migracji obrazu (pierwsza: {missing[0]}).");
        if (unknown.Count > 0)
            problems.Add($"Schemat {schema}: {unknown.Count} migracji nieznanych obrazowi (np. {unknown[0]}).");
    }
}
