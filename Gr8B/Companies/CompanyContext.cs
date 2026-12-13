using System.Security.Claims;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;

namespace Gr8B.Companies;

public enum CompanyContextStatus { Resolved, Missing, UnknownCompany, InactiveCompany, NotMember }

/// <summary>Skąd pochodzi spółka: jawnie z żądania albo z zapamiętanego wyboru (tylko odczyty).</summary>
public enum CompanyContextSource { None, Explicit, Remembered }

public sealed record CompanyContextResult(
    CompanyContextStatus Status, CompanyContextSource Source, Company? Company, string? RequestedCode)
{
    public bool Resolved => Status == CompanyContextStatus.Resolved;
}

public static class CompanyContextNames
{
    public const string Header = "X-Company";
    public const string FormField = "__Company";
    public const string Query = "company";
    public const string Cookie = "gr8b.company";
    public const string ItemKey = "Gr8B.Company";
}

/// <summary>
/// Zweryfikowany kontekst spółki bieżącego żądania (OP-01). Członkostwo jest sprawdzane w bazie przy
/// każdym żądaniu: cofnięcie działa od następnej operacji, a brak członkostwa nie jest zastępowany
/// żadną spółką domyślną. Rola Admin nie daje dostępu do spółek.
/// </summary>
public interface ICompanyContext
{
    /// <param name="allowRemembered">Odczyty mogą użyć zapamiętanego wyboru; zapisy wymagają jawnej spółki w żądaniu.</param>
    Task<CompanyContextResult> ResolveAsync(bool allowRemembered, CancellationToken ct = default);

    Task<IReadOnlyList<Company>> GetMembershipsAsync(CancellationToken ct = default);

    void Remember(string dataAreaId);

    /// <summary>
    /// Jawny kontekst zadania w tle lub eksportu (poza żądaniem HTTP). Ma pierwszeństwo przed żądaniem i nie dziedziczy
    /// spółki z niczego innego. Z <paramref name="onBehalfOfAccountId"/> członkostwo konta jest sprawdzane przy każdym
    /// ResolveAsync (cofnięcie w trakcie zadania zatrzymuje kolejne operacje); bez konta to zadanie systemowe
    /// (spółka musi istnieć i być aktywna). Zwolnienie przywraca poprzedni kontekst.
    /// </summary>
    IDisposable BeginScope(string dataAreaId, string? onBehalfOfAccountId = null);
}

public sealed class HttpCompanyContext : ICompanyContext
{
    private readonly IHttpContextAccessor _accessor;
    private readonly AppDbContext _db;
    private readonly Dictionary<bool, CompanyContextResult> _cache = new();

    // Jawny kontekst zadania płynie z wykonaniem asynchronicznym; nie zależy od HttpContext.
    private static readonly AsyncLocal<JobScope?> Ambient = new();

    private sealed record JobScope(string DataAreaId, string? AccountId);

    public HttpCompanyContext(IHttpContextAccessor accessor, AppDbContext db)
    {
        _accessor = accessor;
        _db = db;
    }

    public static string? Normalize(string? code)
        => string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();

    public async Task<CompanyContextResult> ResolveAsync(bool allowRemembered, CancellationToken ct = default)
    {
        var job = Ambient.Value;
        if (job != null)
            return await VerifyJobAsync(job, ct); // bez pamięci podręcznej: cofnięcie działa przy kolejnym wywołaniu

        if (_cache.TryGetValue(allowRemembered, out var cached))
            return cached;

        var http = _accessor.HttpContext;
        var userId = http?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        CompanyContextResult result;
        if (http == null || string.IsNullOrEmpty(userId) || http.User.Identity?.IsAuthenticated != true)
        {
            result = new(CompanyContextStatus.Missing, CompanyContextSource.None, null, null);
        }
        else
        {
            var code = Normalize(await ExplicitAsync(http.Request, ct));
            var source = CompanyContextSource.Explicit;
            if (code == null && allowRemembered)
            {
                code = Normalize(http.Request.Cookies[CompanyContextNames.Cookie]);
                source = CompanyContextSource.Remembered;
            }
            result = code == null
                ? new(CompanyContextStatus.Missing, CompanyContextSource.None, null, null)
                : await VerifyAsync(userId, code, source, ct);
        }

        _cache[allowRemembered] = result;
        if (result.Resolved)
            http!.Items[CompanyContextNames.ItemKey] = result.Company;
        return result;
    }

    public async Task<IReadOnlyList<Company>> GetMembershipsAsync(CancellationToken ct = default)
    {
        var userId = _accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Array.Empty<Company>();
        return await (from m in _db.CompanyMemberships.AsNoTracking()
                      join c in _db.Companies.AsNoTracking() on m.CompanyRecId equals c.RecId
                      where m.UserId == userId && m.RevokedDateTime == null && c.IsActive
                      orderby c.DataAreaId
                      select c).ToListAsync(ct);
    }

    public IDisposable BeginScope(string dataAreaId, string? onBehalfOfAccountId = null)
    {
        var code = Normalize(dataAreaId) ?? throw new ArgumentException("Zadanie wymaga jawnej spółki.", nameof(dataAreaId));
        var previous = Ambient.Value;
        Ambient.Value = new JobScope(code, string.IsNullOrWhiteSpace(onBehalfOfAccountId) ? null : onBehalfOfAccountId);
        return new Restore(previous);
    }

    private sealed class Restore : IDisposable
    {
        private readonly JobScope? _previous;
        public Restore(JobScope? previous) => _previous = previous;
        public void Dispose() => Ambient.Value = _previous;
    }

    private Task<CompanyContextResult> VerifyJobAsync(JobScope job, CancellationToken ct)
        => job.AccountId == null ? VerifySystemAsync(job.DataAreaId, ct) : VerifyAsync(job.AccountId, job.DataAreaId, CompanyContextSource.Explicit, ct);

    private async Task<CompanyContextResult> VerifySystemAsync(string code, CancellationToken ct)
    {
        var company = await _db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.DataAreaId == code, ct);
        if (company == null)
            return new(CompanyContextStatus.UnknownCompany, CompanyContextSource.Explicit, null, code);
        return company.IsActive
            ? new(CompanyContextStatus.Resolved, CompanyContextSource.Explicit, company, code)
            : new(CompanyContextStatus.InactiveCompany, CompanyContextSource.Explicit, null, code);
    }

    public void Remember(string dataAreaId)
        => _accessor.HttpContext?.Response.Cookies.Append(CompanyContextNames.Cookie, dataAreaId,
            new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, IsEssential = true, Secure = _accessor.HttpContext.Request.IsHttps });

    private async Task<CompanyContextResult> VerifyAsync(string userId, string code, CompanyContextSource source, CancellationToken ct)
    {
        var company = await _db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.DataAreaId == code, ct);
        if (company == null)
            return new(CompanyContextStatus.UnknownCompany, source, null, code);
        if (!company.IsActive)
            return new(CompanyContextStatus.InactiveCompany, source, null, code);
        var member = await _db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyRecId == company.RecId && m.UserId == userId && m.RevokedDateTime == null, ct);
        return member
            ? new(CompanyContextStatus.Resolved, source, company, code)
            : new(CompanyContextStatus.NotMember, source, null, code);
    }

    private static async Task<string?> ExplicitAsync(HttpRequest request, CancellationToken ct)
    {
        if (request.Headers.TryGetValue(CompanyContextNames.Header, out var header) && !StringValues.IsNullOrEmpty(header))
            return header.ToString();
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(ct);
            if (form.TryGetValue(CompanyContextNames.FormField, out var field) && !StringValues.IsNullOrEmpty(field))
                return field.ToString();
        }
        if (request.Query.TryGetValue(CompanyContextNames.Query, out var query) && !StringValues.IsNullOrEmpty(query))
            return query.ToString();
        return null;
    }
}