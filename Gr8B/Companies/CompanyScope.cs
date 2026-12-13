using Gr8B.Models;

namespace Gr8B.Companies;

/// <summary>Rekord należący do jednej spółki (DataAreaId); część złożonych kluczy obcych dokumentów (TSK-011).</summary>
public interface ICompanyOwned
{
    string DataAreaId { get; set; }
}

public static class CompanyScope
{
    /// <summary>Kod zweryfikowanej spółki bieżącego żądania lub zakresu zadania; bez spółki zastępczej.</summary>
    public static async Task<string> CodeAsync(this ICompanyContext company, CancellationToken ct = default)
    {
        var result = await company.ResolveAsync(allowRemembered: true, ct);
        if (!result.Resolved || result.Company == null)
            throw new CompanyContextRequiredException(result.Status, "Operacja wymaga zweryfikowanego kontekstu spółki.");
        return result.Company.DataAreaId;
    }

    public static IQueryable<T> InCompany<T>(this IQueryable<T> query, string dataAreaId) where T : class, ICompanyOwned
        => query.Where(e => e.DataAreaId == dataAreaId);
}
