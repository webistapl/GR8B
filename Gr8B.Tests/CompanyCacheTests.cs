using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Companies;
using Gr8B.Services;
using Microsoft.AspNetCore.Mvc;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

// Kontroler próbny: lookup przez ICompanyCache; fabryka zlicza wywołania i zwraca dane „tej spółki".
[Route("probe/cache")]
public class ProbeCompanyCacheController : Controller
{
    public static readonly ConcurrentDictionary<string, int> Calls = new();

    private readonly ICompanyCache _cache;
    public ProbeCompanyCacheController(ICompanyCache cache) => _cache = cache;

    [HttpGet("{scope}/{name}")]
    public async Task<IActionResult> Get(string scope, string name)
    {
        var s = scope == "shared" ? CompanyCacheScope.Shared : CompanyCacheScope.Company;
        var value = await _cache.GetOrCreateAsync(name, s, () =>
        {
            Calls.AddOrUpdate(name, 1, (_, n) => n + 1);
            var company = HttpContext.Items[CompanyContextNames.ItemKey] as Gr8B.Models.Company;
            return Task.FromResult("data:" + (company?.DataAreaId ?? "none"));
        });
        return Content(value);
    }
}

public class CompanyCacheTests
{
    private const string Pwd = "Test!2345abc";

    private sealed record Env(AppFactory Factory, HttpClient Client, string UserId, long A, long B);

    private static async Task<Env> StartAsync(bool memberA = true, bool memberB = true)
    {
        var f = new AppFactory(withProbe: true);
        await f.InitializeAuthAsync();
        await f.InitializeCompaniesAsync();
        var a = await f.SeedCompanyAsync("AAA", "Spółka A");
        var b = await f.SeedCompanyAsync("BBB", "Spółka B");
        var userId = await f.SeedUserAsync("alice", Pwd);
        if (memberA) await f.SetMembershipAsync(userId, a, true);
        if (memberB) await f.SetMembershipAsync(userId, b, true);
        var client = NewClient(f);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, "alice", Pwd)).StatusCode);
        return new Env(f, client, userId, a, b);
    }

    private static string Fresh() => "n" + Guid.NewGuid().ToString("N");
    private static int CallsOf(string name) => ProbeCompanyCacheController.Calls.GetValueOrDefault(name);

    [Fact]
    public async Task Warm_cache_of_one_company_is_never_served_to_another()
    {
        var e = await StartAsync();
        using var _ = e.Factory;
        var n = Fresh();
        Assert.Equal("data:AAA", await e.Client.GetStringAsync($"/probe/cache/company/{n}?company=AAA"));
        Assert.Equal("data:AAA", await e.Client.GetStringAsync($"/probe/cache/company/{n}?company=AAA")); // trafienie
        Assert.Equal(1, CallsOf(n));
        Assert.Equal("data:BBB", await e.Client.GetStringAsync($"/probe/cache/company/{n}?company=BBB")); // własny wpis, nie A
        Assert.Equal(2, CallsOf(n));
        Assert.Equal("data:AAA", await e.Client.GetStringAsync($"/probe/cache/company/{n}?company=AAA"));
        Assert.Equal(2, CallsOf(n));
    }

    [Fact]
    public async Task Shared_dictionary_is_explicit_and_loaded_once_for_all_companies()
    {
        var e = await StartAsync();
        using var _ = e.Factory;
        var n = Fresh();
        var first = await e.Client.GetStringAsync($"/probe/cache/shared/{n}?company=AAA");
        var second = await e.Client.GetStringAsync($"/probe/cache/shared/{n}?company=BBB");
        Assert.Equal(first, second);
        Assert.Equal(1, CallsOf(n));
    }

    [Fact]
    public async Task Revoked_membership_blocks_a_warm_cache_and_returns_no_data()
    {
        var e = await StartAsync();
        using var _ = e.Factory;
        var n = Fresh();
        Assert.Equal("data:AAA", await e.Client.GetStringAsync($"/probe/cache/company/{n}?company=AAA"));

        await e.Factory.SetMembershipAsync(e.UserId, e.A, false);

        var denied = await e.Client.GetAsync($"/probe/cache/company/{n}?company=AAA");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.DoesNotContain("data:", await denied.Content.ReadAsStringAsync());
        Assert.Equal(1, CallsOf(n));

        // Zapamiętana (ciasteczkiem) spółka z cofniętym członkostwem też nie otwiera cache.
        var select = await e.Client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["company"] = "BBB", ["__RequestVerificationToken"] = MetaToken(await e.Client.GetStringAsync("/Company/Select"))
        }));
        Assert.Equal(HttpStatusCode.Redirect, select.StatusCode);
        Assert.Equal("data:BBB", await e.Client.GetStringAsync($"/probe/cache/company/{n}"));
        await e.Factory.SetMembershipAsync(e.UserId, e.B, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await e.Client.GetAsync($"/probe/cache/company/{n}")).StatusCode);
    }

    [Fact]
    public async Task No_membership_no_context_and_inactive_company_are_refused_without_loading_data()
    {
        var e = await StartAsync(memberA: true, memberB: false);
        using var _ = e.Factory;
        var n = Fresh();
        var notMember = await e.Client.GetAsync($"/probe/cache/company/{n}?company=BBB");
        Assert.Equal(HttpStatusCode.Forbidden, notMember.StatusCode);
        var none = await e.Client.GetAsync($"/probe/cache/company/{n}");
        Assert.Equal(HttpStatusCode.BadRequest, none.StatusCode); // brak spółki, żadnej domyślnej
        Assert.Equal(HttpStatusCode.Forbidden, (await e.Client.GetAsync($"/probe/cache/company/{n}?company=NOPE")).StatusCode);
        Assert.Equal(0, CallsOf(n));

        using (var scope = e.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Gr8B.Models.AppDbContext>();
            (await db.Companies.FindAsync(e.A))!.IsActive = false;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await e.Client.GetAsync($"/probe/cache/company/{n}?company=AAA")).StatusCode);
        Assert.Equal(0, CallsOf(n));
    }

    [Fact]
    public async Task Quotation_screens_require_a_verified_company()
    {
        var e = await StartAsync(memberA: true, memberB: false);
        using var _ = e.Factory;
        var noCompany = await e.Client.GetAsync("/SalesQuotationTables/Create");
        Assert.Equal(HttpStatusCode.Redirect, noCompany.StatusCode);
        Assert.StartsWith("/Company/Select", noCompany.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.Forbidden, (await e.Client.GetAsync("/SalesQuotationTables/Create?company=BBB")).StatusCode);
    }

    [Fact]
    public async Task Background_job_has_an_explicit_company_and_honours_revocation()
    {
        var e = await StartAsync();
        using var _ = e.Factory;
        using var scope = e.Factory.Services.CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<ICompanyCache>();
        var ctx = scope.ServiceProvider.GetRequiredService<ICompanyContext>();
        var n = Fresh();
        Task<string> Load(string label) => cache.GetOrCreateAsync(n, CompanyCacheScope.Company, () => Task.FromResult(label));

        // Bez zakresu i bez żądania: brak kontekstu, nie ma spółki domyślnej.
        await Assert.ThrowsAsync<CompanyContextRequiredException>(() => Load("none"));

        using (ctx.BeginScope("aaa", e.UserId))
        {
            Assert.Equal("A1", await Load("A1"));
            Assert.Equal("A1", await Load("A2")); // trafienie we własnym wpisie spółki
            using (ctx.BeginScope("BBB", e.UserId))
                Assert.Equal("B1", await Load("B1")); // osobny wpis, zakres wewnętrzny ma pierwszeństwo
            Assert.Equal("A1", await Load("A3")); // przywrócony zakres zewnętrzny

            await e.Factory.SetMembershipAsync(e.UserId, e.A, false);
            var ex = await Assert.ThrowsAsync<CompanyContextRequiredException>(() => Load("A4"));
            Assert.Equal(CompanyContextStatus.NotMember, ex.Status);
        }
        await Assert.ThrowsAsync<CompanyContextRequiredException>(() => Load("after")); // zakres zwolniony

        // Zadanie systemowe (bez konta): spółka musi istnieć i być aktywna.
        using (ctx.BeginScope("AAA"))
            Assert.Equal("A1", await Load("S1"));
        using (ctx.BeginScope("MISSING"))
            Assert.Equal(CompanyContextStatus.UnknownCompany, (await ctx.ResolveAsync(false)).Status);
        Assert.Throws<ArgumentException>(() => ctx.BeginScope(" "));
    }

    [Fact]
    public void Dropdown_lists_are_classified_and_only_shared_dictionaries_skip_the_company()
    {
        var shared = DropdownProvider.Scopes.Where(x => x.Value == CompanyCacheScope.Shared).Select(x => x.Key).OrderBy(x => x).ToArray();
        Assert.Equal(new[] { "currencies", "quotationStatuses" }, shared);
        foreach (var name in new[] { "customers", "projects", "salesOrders", "paymentTerms", "deliveryTerms" })
            Assert.Equal(CompanyCacheScope.Company, DropdownProvider.Scopes[name]);
    }

    [Fact]
    public void Application_code_does_not_use_memory_cache_outside_the_company_cache()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Gr8B.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var offenders = Directory.EnumerateFiles(Path.Combine(dir!.FullName, "Gr8B"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin|Migrations)[\\/]"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"\b(IMemoryCache|IDistributedCache|MemoryCache)\b"))
            .Select(f => Path.GetRelativePath(dir.FullName, f).Replace('\\', '/'))
            .Where(f => f != "Gr8B/Companies/CompanyCache.cs")
            .ToArray();
        Assert.Empty(offenders);
    }
}