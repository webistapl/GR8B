using Microsoft.Extensions.Caching.Memory;

namespace Gr8B.Companies;

/// <summary>Zakres danych w pamięci podręcznej: spółkowe (domyślnie) albo jawnie wspólny słownik.</summary>
public enum CompanyCacheScope { Company, Shared }

/// <summary>Dane spółkowe wymagają zweryfikowanego kontekstu spółki; jego brak lub cofnięte członkostwo to odmowa.</summary>
public sealed class CompanyContextRequiredException : Exception
{
    public CompanyContextStatus Status { get; }

    public CompanyContextRequiredException(CompanyContextStatus status, string message) : base(message) => Status = status;
}

/// <summary>
/// Jedyne miejsce, w którym dane aplikacji mogą być trzymane w pamięci podręcznej (TSK-010). Dane spółkowe mają
/// klucz z RecId spółki i są czytane dopiero po weryfikacji członkostwa przy każdym wywołaniu, więc rozgrzany
/// cache jednej spółki nie jest widoczny w innej ani po cofnięciu dostępu. Słowniki wspólne trzeba oznaczyć jawnie.
/// </summary>
public interface ICompanyCache
{
    Task<T> GetOrCreateAsync<T>(string name, CompanyCacheScope scope, Func<Task<T>> factory,
        TimeSpan? ttl = null, CancellationToken ct = default);
}

public sealed class CompanyCache : ICompanyCache
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(60);

    private readonly IMemoryCache _cache;
    private readonly ICompanyContext _company;
    private readonly IHttpContextAccessor _accessor;

    public CompanyCache(IMemoryCache cache, ICompanyContext company, IHttpContextAccessor accessor)
    {
        _cache = cache;
        _company = company;
        _accessor = accessor;
    }

    public async Task<T> GetOrCreateAsync<T>(string name, CompanyCacheScope scope, Func<Task<T>> factory,
        TimeSpan? ttl = null, CancellationToken ct = default)
    {
        string key;
        if (scope == CompanyCacheScope.Shared)
        {
            key = $"shared:{name}";
        }
        else
        {
            // Odczyty mogą użyć zapamiętanego wyboru, zapisy tylko jawnej spółki; zadanie ma własny zakres.
            var method = _accessor.HttpContext?.Request.Method;
            var safe = method == null || HttpMethods.IsGet(method) || HttpMethods.IsHead(method);
            var result = await _company.ResolveAsync(allowRemembered: safe && method != null, ct);
            if (!result.Resolved)
                throw new CompanyContextRequiredException(result.Status,
                    result.Status == CompanyContextStatus.Missing
                        ? "Brak kontekstu spółki dla danych spółkowych."
                        : "Brak dostępu do wskazanej spółki.");
            key = $"company:{result.Company!.RecId}:{name}";
        }

        if (_cache.TryGetValue(key, out T? hit))
            return hit!;

        var value = await factory();
        _cache.Set(key, value, ttl ?? DefaultTtl);
        return value;
    }
}