using System.Net;
using Gr8B.Companies;
using Gr8B.Data.Configurations;
using Gr8B.Infrastructure.Extensions;
using Gr8B.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>Tabele spółek z konfiguracji produkcyjnych (SQLite nie utworzy pełnego modelu ERP).</summary>
public sealed class CompanyTablesContext : DbContext
{
    public CompanyTablesContext(DbContextOptions<CompanyTablesContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new CompanyEntityConfiguration());
        modelBuilder.ApplyConfiguration(new CompanyMembershipEntityConfiguration());
        modelBuilder.ApplyDefaultRecIdKey();
        // SQLite nie ma xmin: kolumna rowversion dostaje tylko DDL-owy default (model aplikacji nadal traktuje ją jako generowaną).
        modelBuilder.Entity<Company>().Property(e => e.Version).HasDefaultValueSql("1");
        modelBuilder.Entity<CompanyMembership>().Property(e => e.Version).HasDefaultValueSql("1");
    }
}

// Kontroler próbny (AppFactory(withProbe: true)): akcja objęta [RequireCompany], jak przyszłe ekrany spółkowe.
[Route("probe/company")]
public class ProbeCompanyController : Controller
{
    private string Current => ((Company)HttpContext.Items[CompanyContextNames.ItemKey]!).DataAreaId;

    [HttpGet, RequireCompany]
    public IActionResult Read() => Content("read:" + Current);

    [HttpPost, RequireCompany]
    public IActionResult Write() => Content("wrote:" + Current);
}

public class CompanyContextTests
{
    private const string Pwd = "Test!2345abc";

    private sealed record Env(AppFactory Factory, HttpClient Client, string UserId, long A, long B, string Token);

    private static async Task<Env> StartAsync(bool memberA, bool memberB, params string[] roles)
    {
        var f = new AppFactory(withProbe: true);
        await f.InitializeAuthAsync();
        await f.InitializeCompaniesAsync();
        var a = await f.SeedCompanyAsync("AAA", "Spółka A");
        var b = await f.SeedCompanyAsync("BBB", "Spółka B");
        var userId = await f.SeedUserAsync("alice", Pwd, roles);
        if (memberA) await f.SetMembershipAsync(userId, a, true);
        if (memberB) await f.SetMembershipAsync(userId, b, true);
        var client = NewClient(f);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, "alice", Pwd)).StatusCode);
        var token = MetaToken(await client.GetStringAsync("/Company/Select"));
        return new Env(f, client, userId, a, b, token);
    }

    private static Task<HttpResponseMessage> PostProbeAsync(Env e, string? company, string url = "/probe/company")
    {
        var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Add("RequestVerificationToken", e.Token);
        if (company != null) req.Headers.Add(CompanyContextNames.Header, company);
        return e.Client.SendAsync(req);
    }

    private static Task<HttpResponseMessage> SelectAsync(Env e, string company) =>
        e.Client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["company"] = company, ["returnUrl"] = "/probe/company", ["__RequestVerificationToken"] = e.Token
        }));

    [Fact]
    public async Task Company_that_the_account_does_not_belong_to_is_rejected_by_code()
    {
        var e = await StartAsync(memberA: true, memberB: false);
        using var _ = e.Factory;
        Assert.Equal(HttpStatusCode.Forbidden, (await e.Client.GetAsync("/probe/company?company=BBB")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostProbeAsync(e, "BBB")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostProbeAsync(e, "NOPE")).StatusCode);
        var ok = await PostProbeAsync(e, "aaa");
        Assert.Equal("wrote:AAA", await ok.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Selecting_a_company_without_membership_is_rejected_and_nothing_is_remembered()
    {
        var e = await StartAsync(memberA: true, memberB: false);
        using var _ = e.Factory;
        Assert.Equal(HttpStatusCode.Forbidden, (await SelectAsync(e, "BBB")).StatusCode);
        // Brak zapamiętanego wyboru: odczyt bez spółki odsyła do wyboru, nie do żadnej spółki domyślnej.
        var read = await e.Client.GetAsync("/probe/company");
        Assert.Equal(HttpStatusCode.Redirect, read.StatusCode);
        Assert.StartsWith("/Company/Select", read.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Two_tabs_keep_their_own_company_and_a_write_is_never_reassigned()
    {
        var e = await StartAsync(memberA: true, memberB: true);
        using var _ = e.Factory;

        // Karta 1 wybiera A i otwiera formularz; karta 2 (to samo ciasteczko) przełącza się na B.
        var tab1 = await SelectAsync(e, "AAA");
        Assert.Equal(HttpStatusCode.Redirect, tab1.StatusCode);
        Assert.Contains("company=AAA", tab1.Headers.Location!.OriginalString);
        Assert.Equal("read:AAA", await e.Client.GetStringAsync("/probe/company"));
        Assert.Equal(HttpStatusCode.Redirect, (await SelectAsync(e, "BBB")).StatusCode);

        // Odczyt bez jawnej spółki widzi zapamiętane B, ale zapis z formularza karty 1 zostaje w A.
        Assert.Equal("read:BBB", await e.Client.GetStringAsync("/probe/company"));
        Assert.Equal("wrote:AAA", await (await PostProbeAsync(e, "AAA")).Content.ReadAsStringAsync());
        Assert.Equal("wrote:BBB", await (await PostProbeAsync(e, "BBB")).Content.ReadAsStringAsync());
        Assert.Equal("read:AAA", await e.Client.GetStringAsync("/probe/company?company=AAA"));

        // Zapis bez spółki w żądaniu nie przechodzi na zapamiętane B.
        Assert.Equal(HttpStatusCode.BadRequest, (await PostProbeAsync(e, null)).StatusCode);
    }

    [Theory]
    [InlineData("/probe/company?company=AAA", "/probe/company?company=BBB")]
    [InlineData("/probe/company?COMPANY=aaa&company=AAA", "/probe/company?company=BBB")]
    [InlineData("/probe/company?x=1&company=AAA&y=a%20b#top", "/probe/company?x=1&y=a%20b&company=BBB#top")]
    [InlineData("/probe/company#frag", "/probe/company?company=BBB#frag")]
    public async Task Selecting_a_company_replaces_every_previous_company_parameter_in_the_return_url(string returnUrl, string expected)
    {
        var e = await StartAsync(memberA: true, memberB: true);
        using var _ = e.Factory;
        var response = await e.Client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["company"] = "BBB", ["returnUrl"] = returnUrl, ["__RequestVerificationToken"] = e.Token
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!.OriginalString;
        Assert.Equal(expected, location);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(location, "company=", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

        // Przejście kończy się odczytem w wybranej spółce, bez 403 (pojedyncza, dozwolona spółka).
        var read = await e.Client.GetAsync(location.Split('#')[0]);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal("read:BBB", await read.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Return_url_that_is_not_local_is_ignored_and_the_selected_company_is_still_applied()
    {
        var e = await StartAsync(memberA: true, memberB: true);
        using var _ = e.Factory;
        var response = await e.Client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["company"] = "BBB", ["returnUrl"] = "https://evil.example/?company=AAA", ["__RequestVerificationToken"] = e.Token
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!.OriginalString;
        Assert.StartsWith("/Company/Select?company=BBB", location);
        Assert.DoesNotContain("evil.example", location);
    }
    [Fact]
    public async Task Form_field_carries_the_company_in_which_the_form_was_opened()
    {
        var e = await StartAsync(memberA: true, memberB: true);
        using var _ = e.Factory;
        var response = await e.Client.PostAsync("/probe/company", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            [CompanyContextNames.FormField] = "AAA", ["__RequestVerificationToken"] = e.Token
        }));
        Assert.Equal("wrote:AAA", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Revoked_membership_rejects_the_next_operation_without_a_fallback_company()
    {
        var e = await StartAsync(memberA: true, memberB: true);
        using var _ = e.Factory;
        Assert.Equal(HttpStatusCode.Redirect, (await SelectAsync(e, "AAA")).StatusCode);
        Assert.Equal("wrote:AAA", await (await PostProbeAsync(e, "AAA")).Content.ReadAsStringAsync());

        await e.Factory.SetMembershipAsync(e.UserId, e.A, false);

        Assert.Equal(HttpStatusCode.Forbidden, (await PostProbeAsync(e, "AAA")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await e.Client.GetAsync("/probe/company?company=AAA")).StatusCode);
        // Zapamiętane A nie jest już ważne: odesłanie do wyboru, nie ciche przejście na B.
        var read = await e.Client.GetAsync("/probe/company");
        Assert.Equal(HttpStatusCode.Redirect, read.StatusCode);
        Assert.StartsWith("/Company/Select", read.Headers.Location!.OriginalString);

        await e.Factory.SetMembershipAsync(e.UserId, e.A, true);
        Assert.Equal("wrote:AAA", await (await PostProbeAsync(e, "AAA")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Inactive_company_is_rejected_even_with_membership()
    {
        var e = await StartAsync(memberA: true, memberB: true);
        using var _ = e.Factory;
        using (var scope = e.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Gr8B.Models.AppDbContext>();
            (await db.Companies.SingleAsync(c => c.RecId == e.A)).IsActive = false;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await PostProbeAsync(e, "AAA")).StatusCode);
        Assert.Equal("wrote:BBB", await (await PostProbeAsync(e, "BBB")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Admin_role_gives_no_default_access_to_company_data()
    {
        var e = await StartAsync(memberA: false, memberB: false, "Admin");
        using var _ = e.Factory;
        Assert.Equal(HttpStatusCode.Forbidden, (await PostProbeAsync(e, "AAA")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await e.Client.GetAsync("/probe/company?company=BBB")).StatusCode);
        var read = await e.Client.GetAsync("/probe/company");
        Assert.Equal(HttpStatusCode.Redirect, read.StatusCode);
        var page = await e.Client.GetStringAsync("/Company/Select");
        Assert.Contains("nie ma członkostwa w żadnej aktywnej spółce", page);
    }

    [Fact]
    public async Task Layout_shows_the_active_company_and_forms_carry_it()
    {
        var e = await StartAsync(memberA: true, memberB: true, "Admin");
        using var _ = e.Factory;
        var page = await e.Client.GetStringAsync("/Company/Select?company=AAA");
        Assert.Contains("<meta name=\"company-context\" content=\"AAA\"", page);
        Assert.Contains("id=\"company-context-badge\"", page);
        Assert.Contains("badge-primary\">AAA", page);

        // Formularz POST ze strony w kontekście A dopisuje ukryte pole __Company (tag helper).
        var members = await e.Client.GetStringAsync($"/Admin/Companies/{e.A}/Members?company=AAA");
        Assert.Contains("name=\"__Company\" value=\"AAA\"", members);
        // Formularz wyboru spółki jest wyłączony z tego mechanizmu (data-no-company).
        Assert.DoesNotContain("__Company", page.Split("<form", StringSplitOptions.None).Skip(1).FirstOrDefault(s => s.Contains("Company/Select")) ?? "");
    }

    [Fact]
    public async Task Admin_manages_companies_and_membership_without_gaining_access()
    {
        var e = await StartAsync(memberA: false, memberB: false, "Admin");
        using var _ = e.Factory;
        async Task<HttpResponseMessage> Post(string url, Dictionary<string, string> fields)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(fields) };
            req.Headers.Add("RequestVerificationToken", e.Token);
            return await e.Client.SendAsync(req);
        }

        // Kod normalizowany do wielkich liter; niepoprawny i zduplikowany odrzucony.
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/Admin/Companies/Create", new() { ["DataAreaId"] = "ccc1", ["CompanyName"] = "Spółka C" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post("/Admin/Companies/Create", new() { ["DataAreaId"] = "ccc1", ["CompanyName"] = "Dubel" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post("/Admin/Companies/Create", new() { ["DataAreaId"] = "x", ["CompanyName"] = "Za krótki" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post("/Admin/Companies/Create", new() { ["DataAreaId"] = "BAD CODE", ["CompanyName"] = "Spacja" })).StatusCode);

        long c;
        using (var scope = e.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Gr8B.Models.AppDbContext>();
            Assert.Equal(new[] { "AAA", "BBB", "CCC1" }, await db.Companies.OrderBy(x => x.DataAreaId).Select(x => x.DataAreaId).ToArrayAsync());
            c = (await db.Companies.SingleAsync(x => x.DataAreaId == "CCC1")).RecId;
        }

        // Token wersji (xmin) wiersza z bazy testowej; w SQLite ma stałą wartość, więc to tylko kontrakt formularza.
        async Task<string> MemberVersion()
        {
            using var s = e.Factory.Services.CreateScope();
            var d = s.ServiceProvider.GetRequiredService<Gr8B.Models.AppDbContext>();
            return (await d.CompanyMemberships.AsNoTracking().SingleAsync(m => m.CompanyRecId == c && m.UserId == e.UserId)).Version.ToString();
        }
        async Task<string> CompanyVersion()
        {
            using var s = e.Factory.Services.CreateScope();
            var d = s.ServiceProvider.GetRequiredService<Gr8B.Models.AppDbContext>();
            return (await d.Companies.AsNoTracking().SingleAsync(x => x.RecId == c)).Version.ToString();
        }

        // Nadanie (nowy wiersz bez tokenu), ponowne nadanie z tokenem (idempotentne), cofnięcie i ponowne nadanie.
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/Admin/Companies/{c}/Grant", new() { ["userId"] = e.UserId })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post($"/Admin/Companies/{c}/Grant", new() { ["userId"] = e.UserId })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/Admin/Companies/{c}/Grant", new() { ["userId"] = e.UserId, ["version"] = await MemberVersion() })).StatusCode);
        Assert.Equal("wrote:CCC1", await (await PostProbeAsync(e, "CCC1")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await Post($"/Admin/Companies/{c}/Revoke", new() { ["userId"] = e.UserId })).StatusCode);
        Assert.Equal("wrote:CCC1", await (await PostProbeAsync(e, "CCC1")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/Admin/Companies/{c}/Revoke", new() { ["userId"] = e.UserId, ["version"] = await MemberVersion() })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostProbeAsync(e, "CCC1")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/Admin/Companies/{c}/Grant", new() { ["userId"] = e.UserId, ["version"] = await MemberVersion() })).StatusCode);
        Assert.Equal("wrote:CCC1", await (await PostProbeAsync(e, "CCC1")).Content.ReadAsStringAsync());

        // Dezaktywacja spółki wymaga tokenu i zamyka dostęp mimo członkostwa.
        Assert.Equal(HttpStatusCode.BadRequest, (await Post($"/Admin/Companies/{c}/SetActive", new() { ["active"] = "false" })).StatusCode);
        Assert.Equal("wrote:CCC1", await (await PostProbeAsync(e, "CCC1")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/Admin/Companies/{c}/SetActive", new() { ["active"] = "false", ["version"] = await CompanyVersion() })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostProbeAsync(e, "CCC1")).StatusCode);

        using var verify = e.Factory.Services.CreateScope();
        var vdb = verify.ServiceProvider.GetRequiredService<Gr8B.Models.AppDbContext>();
        Assert.Single(await vdb.CompanyMemberships.Where(m => m.CompanyRecId == c).ToListAsync());
    }

    [Fact]
    public async Task Non_admin_cannot_manage_companies()
    {
        var e = await StartAsync(memberA: true, memberB: false, "Sprzedaż");
        using var _ = e.Factory;
        var response = await e.Client.GetAsync("/Admin/Companies");
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }
}