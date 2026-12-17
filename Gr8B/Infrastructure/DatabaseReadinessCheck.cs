using Gr8B.Data;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Gr8B.Infrastructure;

public sealed class DatabaseReadinessCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var business = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Zapytania do obu schematów sprawdzają także uprawnienia roli aplikacji i wykonanie migracji bazowych.
        await auth.Users.AsNoTracking().AnyAsync(cancellationToken);
        await business.Companies.AsNoTracking().AnyAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
