using System.Net;
using Gr8B.Data;
using Gr8B.Models;
using Gr8B.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-066: macierz praw, odebranie uprawnień i próby eskalacji między spółkami na prawdziwym PostgreSQL i przez HTTP.</summary>
public class PostgreSqlOperationRightsIsolationTests
{
    // Hasło generowane przy każdym uruchomieniu testu; w repozytorium nie ma stałego hasła.
    private static readonly string Pwd = "Aa1!" + Guid.NewGuid().ToString("N");
    private const string Confirm = OperationRights.SalesFulfillmentConfirm;
    private const string Approve = OperationRights.SalesProposalApprove;

    private static void UseNpgsql<TContext>(IServiceCollection services, string connection, string schema) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                     && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                     && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
            services.Remove(d);
        services.AddDbContext<TContext>(o => o.UseNpgsql(connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    }

    private static async Task<(long Dev1, long Dev2)> CompaniesAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var read = db.NewApp();
        var all = await read.Companies.AsNoTracking().ToListAsync();
        return (all.Single(c => c.DataAreaId == "DEV1").RecId, all.Single(c => c.DataAreaId == "DEV2").RecId);
    }

    private static async Task MemberAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string user, long company)
    {
        await using var app = db.NewApp();
        app.CompanyMemberships.Add(new CompanyMembership { UserId = user, CompanyRecId = company, CreatedDateTime = DateTime.UtcNow });
        await app.SaveChangesAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Every_catalog_right_is_granted_alone_and_scoped_to_its_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, dev2) = await CompaniesAsync(db);
        await MemberAsync(db, "u", dev1);
        await MemberAsync(db, "u", dev2);

        await using var app = db.NewApp();
        var svc = new OperationRightService(app);
        foreach (var granted in OperationRights.All)
        {
            Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u", granted.Code, "adm", null));
            foreach (var probe in OperationRights.All)
            {
                Assert.Equal(probe.Code == granted.Code, await svc.HasAsync("u", "DEV1", probe.Code));
                Assert.False(await svc.HasAsync("u", "DEV2", probe.Code), $"{probe.Code} nie może przeciekać do DEV2");
            }
            var v = (await db.NewApp().OperationRightAssignments.AsNoTracking()
                .SingleAsync(a => a.CompanyRecId == dev1 && a.RightCode == granted.Code)).Version;
            Assert.Equal(RightChangeResult.Changed, await svc.RevokeAsync(dev1, "u", granted.Code, "adm", v));
            Assert.False(await svc.HasAsync("u", "DEV1", granted.Code));
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Two_assignment_sets_in_two_companies_stay_independent(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, dev2) = await CompaniesAsync(db);
        foreach (var u in new[] { "a", "b" })
        {
            await MemberAsync(db, u, dev1);
            await MemberAsync(db, u, dev2);
        }
        await using var app = db.NewApp();
        var svc = new OperationRightService(app);
        // DEV1: a=Confirm, b=Approve. DEV2: a=Approve, b=oba.
        await svc.GrantAsync(dev1, "a", Confirm, "adm", null);
        await svc.GrantAsync(dev1, "b", Approve, "adm", null);
        await svc.GrantAsync(dev2, "a", Approve, "adm", null);
        await svc.GrantAsync(dev2, "b", Confirm, "adm", null);
        await svc.GrantAsync(dev2, "b", Approve, "adm", null);

        (string, string, bool, bool)[] expected =
        {
            ("a", "DEV1", true, false), ("b", "DEV1", false, true),
            ("a", "DEV2", false, true), ("b", "DEV2", true, true)
        };
        foreach (var (u, c, conf, appr) in expected)
        {
            Assert.Equal(conf, await svc.HasAsync(u, c, Confirm));
            Assert.Equal(appr, await svc.HasAsync(u, c, Approve));
        }

        // Odebranie w DEV1 nie rusza DEV2, a wiersz drugiej spółki nie pasuje do odebrania z pierwszej (brak przecieku przez wersję).
        await using var read = db.NewApp();
        var dev2Row = await read.OperationRightAssignments.AsNoTracking().SingleAsync(x => x.CompanyRecId == dev2 && x.UserId == "a" && x.RightCode == Approve);
        Assert.Equal(RightChangeResult.NotFound, await svc.RevokeAsync(dev1, "a", Approve, "adm", dev2Row.Version));
        var dev1Row = await read.OperationRightAssignments.AsNoTracking().SingleAsync(x => x.CompanyRecId == dev1 && x.UserId == "a" && x.RightCode == Confirm);
        Assert.Equal(RightChangeResult.Changed, await svc.RevokeAsync(dev1, "a", Confirm, "adm", dev1Row.Version));
        Assert.False(await svc.HasAsync("a", "DEV1", Confirm));
        Assert.True(await svc.HasAsync("a", "DEV2", Approve));
        Assert.True(await svc.HasAsync("b", "DEV2", Confirm));

        // Dziennik każdej spółki zawiera tylko jej zmiany.
        await using var log = db.NewApp();
        Assert.All(await log.OperationRightChangeLogs.AsNoTracking().Where(l => l.CompanyRecId == dev1).ToListAsync(), l => Assert.Equal(dev1, l.CompanyRecId));
        Assert.Equal(3, await log.OperationRightChangeLogs.CountAsync(l => l.CompanyRecId == dev2));
        Assert.Equal(3, await log.OperationRightChangeLogs.CountAsync(l => l.CompanyRecId == dev1)); // 2 nadania + 1 odebranie

        // Grant dla konta spoza spółki nie tworzy przydziału ani wpisu dziennika.
        var before = await log.OperationRightChangeLogs.CountAsync();
        Assert.Equal(RightChangeResult.NotFound, await svc.GrantAsync(dev1, "outsider", Confirm, "adm", null));
        Assert.Equal(before, await db.NewApp().OperationRightChangeLogs.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_rejects_swapped_company_context_and_missing_right(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, dev2) = await CompaniesAsync(db);

        using var factory = new AppFactory(withProbe: true, configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        await factory.InitializeAuthAsync();
        // u1: członek obu spółek, Confirm tylko w DEV1. u2: członek tylko DEV2 z Confirm w DEV2.
        var u1 = await factory.SeedUserAsync("iso-u1", Pwd, "Sprzedaż");
        var u2 = await factory.SeedUserAsync("iso-u2", Pwd, "Sprzedaż");
        await MemberAsync(db, u1, dev1);
        await MemberAsync(db, u1, dev2);
        await MemberAsync(db, u2, dev2);
        using (var scope = factory.Services.CreateScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<IOperationRightService>();
            Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, u1, Confirm, "adm", null));
            Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev2, u2, Confirm, "adm", null));
        }

        async Task<(HttpClient, string)> LoginUserAsync(string name)
        {
            var c = NewClient(factory);
            Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(c, name, Pwd)).StatusCode);
            return (c, FormToken(await c.GetStringAsync("/Company/Select")));
        }
        var (c1, t1) = await LoginUserAsync("iso-u1");
        var (c2, t2) = await LoginUserAsync("iso-u2");

        Task<HttpResponseMessage> Post(HttpClient c, string token, string url, string? header = null, string? formCompany = null)
        {
            var form = new Dictionary<string, string> { ["__RequestVerificationToken"] = token };
            if (formCompany != null) form["__Company"] = formCompany;
            var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) };
            if (header != null) req.Headers.Add("X-Company", header);
            return c.SendAsync(req);
        }

        // Poprawny kontekst.
        Assert.Equal(HttpStatusCode.OK, (await Post(c1, t1, "/probe/rights/confirm?company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(c2, t2, "/probe/rights/confirm?company=DEV2")).StatusCode);

        // Podmiana spółki: nagłówek i pole formularza mają pierwszeństwo przed query i nie przenoszą prawa.
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c1, t1, "/probe/rights/confirm?company=DEV1", header: "DEV2")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c1, t1, "/probe/rights/confirm?company=DEV1", formCompany: "DEV2")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c1, t1, "/probe/rights/confirm?company=DEV2")).StatusCode);
        // Konto spoza spółki: prawo innego konta w tej spółce nie pomaga, a cudza spółka jest odrzucona.
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c2, t2, "/probe/rights/confirm?company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c2, t2, "/probe/rights/confirm", header: "DEV1")).StatusCode);
        // Nieistniejąca spółka i brak jawnej spółki w zapisie.
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c1, t1, "/probe/rights/confirm?company=NOPE")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(c1, t1, "/probe/rights/confirm")).StatusCode);
        // Brak prawa (Approve) w żadnej ze spółek konta.
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c1, t1, "/probe/rights/approve?company=DEV1")).StatusCode);

        // Zapamiętana spółka (cookie po wyborze) nie wystarcza do zapisu i nie przenosi prawa z innej spółki.
        var select = await c1.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["company"] = "DEV1", ["returnUrl"] = "/", ["__RequestVerificationToken"] = t1
        }));
        Assert.Equal(HttpStatusCode.Redirect, select.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(c1, t1, "/probe/rights/confirm")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c1.GetAsync("/probe/rights/read")).StatusCode); // brak SalesOrder.Maintain w DEV1

        // Cofnięcie przydziału w DEV1 odrzuca kolejny zapis w tej samej sesji; DEV2 u drugiego konta bez zmian.
        using (var scope = factory.Services.CreateScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<IOperationRightService>();
            var v = (await db.NewApp().OperationRightAssignments.AsNoTracking().SingleAsync(a => a.UserId == u1)).Version;
            Assert.Equal(RightChangeResult.Changed, await svc.RevokeAsync(dev1, u1, Confirm, "adm", v));
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(c1, t1, "/probe/rights/confirm?company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(c2, t2, "/probe/rights/confirm?company=DEV2")).StatusCode);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Admin_screen_cannot_grant_across_companies_or_to_non_members(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, dev2) = await CompaniesAsync(db);

        using var factory = new AppFactory(configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        await factory.InitializeAuthAsync();
        await factory.SeedUserAsync("iso-admin", Pwd, "Admin");
        var onlyDev2 = await factory.SeedUserAsync("iso-only2", Pwd, "Sprzedaż");
        await MemberAsync(db, onlyDev2, dev2);

        var admin = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(admin, "iso-admin", Pwd)).StatusCode);
        var token = FormToken(await admin.GetStringAsync("/Company/Select"));

        // Konto będące członkiem tylko DEV2 nie dostaje przydziału w DEV1; w DEV2 dostaje.
        var bad = await admin.PostAsync($"/Admin/Companies/{dev1}/Rights/Grant", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = onlyDev2, ["right"] = Confirm, ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.NotFound, bad.StatusCode);
        Assert.Empty(await db.NewApp().OperationRightAssignments.AsNoTracking().ToListAsync());
        var ok = await admin.PostAsync($"/Admin/Companies/{dev2}/Rights/Grant", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = onlyDev2, ["right"] = Confirm, ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);

        // Odebranie przez identyfikator innej spółki nie działa; historia DEV1 nie zawiera zmian DEV2.
        var v = (await db.NewApp().OperationRightAssignments.AsNoTracking().SingleAsync()).Version;
        var wrong = await admin.PostAsync($"/Admin/Companies/{dev1}/Rights/Revoke", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = onlyDev2, ["right"] = Confirm, ["version"] = v.ToString(), ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.NotFound, wrong.StatusCode);
        Assert.True(await new OperationRightService(db.NewApp()).HasAsync(onlyDev2, "DEV2", Confirm));
        var history1 = await admin.GetStringAsync($"/Admin/Companies/{dev1}/Rights/History");
        Assert.DoesNotContain("iso-only2", history1);
        Assert.Contains("iso-only2", await admin.GetStringAsync($"/Admin/Companies/{dev2}/Rights/History"));
    }
}
