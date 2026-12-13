using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Tests;

/// <summary>Stały, zweryfikowany kontekst spółki dla testów bez HTTP (zakres zadania).</summary>
internal sealed class FixedCompanyContext(string dataAreaId) : ICompanyContext
{
    public Task<CompanyContextResult> ResolveAsync(bool allowRemembered, CancellationToken ct = default)
        => Task.FromResult(new CompanyContextResult(CompanyContextStatus.Resolved, CompanyContextSource.Explicit,
            new Company { DataAreaId = dataAreaId, CompanyName = dataAreaId, IsActive = true }, dataAreaId));

    public Task<IReadOnlyList<Company>> GetMembershipsAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Company>>(Array.Empty<Company>());

    public void Remember(string dataAreaId) { }

    public IDisposable BeginScope(string dataAreaId, string? onBehalfOfAccountId = null) => new NoopScope();

    private sealed class NoopScope : IDisposable { public void Dispose() { } }
}

internal static class TestCompanies
{
    /// <summary>Tworzy spółkę testową, jeśli jej nie ma (bez seedowania w aplikacji).</summary>
    public static async Task EnsureCompanyAsync(this AppDbContext db, string dataAreaId, string? name = null)
    {
        if (!await db.Companies.AnyAsync(c => c.DataAreaId == dataAreaId))
        {
            db.Companies.Add(new Company { DataAreaId = dataAreaId, CompanyName = name ?? dataAreaId, IsActive = true });
            await db.SaveChangesAsync();
        }
    }
}
