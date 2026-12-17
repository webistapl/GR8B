using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Data;
using Gr8B.Models;
using Gr8B.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

// Kontroler próbny (AppFactory(withProbe: true)): dwa chronione przejścia z osobnymi prawami (D16: rozdzielne, łączone przydziałem).
[Route("probe/rights")]
public class ProbeRightsController : Controller
{
    [HttpPost("confirm"), RequireOperationRight(OperationRights.SalesFulfillmentConfirm)]
    public IActionResult Confirm() => Content("confirmed");

    [HttpPost("approve"), RequireOperationRight(OperationRights.SalesProposalApprove)]
    public IActionResult Approve() => Content("approved");

    [HttpGet("read"), RequireOperationRight(OperationRights.SalesOrderMaintain)]
    public IActionResult Read() => Content("read");
}

/// <summary>TSK-065: prawa operacji w spółce — domyślna odmowa, zakres spółki, odebranie przed kolejną operacją, audyt, ekran administracji.</summary>
public class PostgreSqlOperationRightsTests
{
    private const string Pwd = "Tests-Passw0rd!";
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

    private static async Task MemberAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string user, long company, bool active = true)
    {
        await using var app = db.NewApp();
        app.CompanyMemberships.Add(new CompanyMembership
        {
            UserId = user, CompanyRecId = company, CreatedDateTime = DateTime.UtcNow, RevokedDateTime = active ? null : DateTime.UtcNow
        });
        await app.SaveChangesAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Rights_default_to_deny_are_company_scoped_and_independent(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, dev2) = await CompaniesAsync(db);
        foreach (var u in new[] { "u-confirm", "u-approve", "u-both", "u-none" })
        {
            await MemberAsync(db, u, dev1);
            await MemberAsync(db, u, dev2);
        }

        await using var app = db.NewApp();
        var svc = new OperationRightService(app);
        Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u-confirm", Confirm, "adm", null));
        Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u-approve", Approve, "adm", null));
        Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u-both", Confirm, "adm", null));
        Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u-both", Approve, "adm", null));

        // Domyślnie odmowa i rozdzielność dwóch praw.
        Assert.False(await svc.HasAsync("u-none", "DEV1", Confirm));
        Assert.False(await svc.HasAsync("u-none", "DEV1", Approve));
        Assert.True(await svc.HasAsync("u-confirm", "DEV1", Confirm));
        Assert.False(await svc.HasAsync("u-confirm", "DEV1", Approve));
        Assert.False(await svc.HasAsync("u-approve", "DEV1", Confirm));
        Assert.True(await svc.HasAsync("u-approve", "DEV1", Approve));
        Assert.True(await svc.HasAsync("u-both", "dev1", Confirm));
        Assert.True(await svc.HasAsync("u-both", "DEV1", Approve));

        // Przydział ma zakres spółki; nieznane prawo, brak konta i brak spółki to odmowa.
        Assert.False(await svc.HasAsync("u-both", "DEV2", Confirm));
        Assert.False(await svc.HasAsync("u-both", "NOPE", Confirm));
        Assert.False(await svc.HasAsync("u-both", "DEV1", "Made.Up"));
        Assert.False(await svc.HasAsync(null, "DEV1", Confirm));
        Assert.False(await svc.HasAsync("u-both", null, Confirm));

        // Prawo nadaje się tylko aktywnemu członkowi; poza spółką przydział nie powstaje.
        Assert.Equal(RightChangeResult.NotFound, await svc.GrantAsync(dev1, "stranger", Confirm, "adm", null));
        Assert.Equal(RightChangeResult.Invalid, await svc.GrantAsync(dev1, "u-none", "Made.Up", "adm", null));
        Assert.Equal(RightChangeResult.Unchanged, await svc.GrantAsync(dev1, "u-confirm", Confirm, "adm", null));

        // Cofnięcie członkostwa działa od razu, mimo aktywnego przydziału.
        await using (var other = db.NewApp())
        {
            var m = await other.CompanyMemberships.SingleAsync(x => x.UserId == "u-both" && x.CompanyRecId == dev1);
            m.RevokedDateTime = DateTime.UtcNow;
            await other.SaveChangesAsync();
        }
        Assert.False(await svc.HasAsync("u-both", "DEV1", Confirm));

        // Nieaktywna spółka też odmawia.
        await using (var other = db.NewApp())
        {
            (await other.Companies.SingleAsync(c => c.RecId == dev1)).IsActive = false;
            await other.SaveChangesAsync();
        }
        Assert.False(await svc.HasAsync("u-confirm", "DEV1", Confirm));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Changes_are_audited_versioned_and_revocation_applies_to_the_next_check(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, _) = await CompaniesAsync(db);
        await MemberAsync(db, "u1", dev1);

        await using var app = db.NewApp();
        var svc = new OperationRightService(app);
        Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u1", Confirm, "adm", null));
        var v1 = (await db.NewApp().OperationRightAssignments.AsNoTracking().SingleAsync()).Version;

        // Odebranie wymaga bieżącej wersji; nieaktualna to konflikt, bez zapisu.
        Assert.Equal(RightChangeResult.Conflict, await svc.RevokeAsync(dev1, "u1", Confirm, "adm", v1 + 1000));
        Assert.True(await svc.HasAsync("u1", "DEV1", Confirm));
        Assert.Equal(RightChangeResult.Changed, await svc.RevokeAsync(dev1, "u1", Confirm, "adm2", v1));
        Assert.False(await svc.HasAsync("u1", "DEV1", Confirm));

        // Ponowne nadanie cofniętego przydziału wymaga tokenu strony.
        Assert.Equal(RightChangeResult.Conflict, await svc.GrantAsync(dev1, "u1", Confirm, "adm", null));
        var v2 = (await db.NewApp().OperationRightAssignments.AsNoTracking().SingleAsync()).Version;
        Assert.Equal(RightChangeResult.Conflict, await svc.GrantAsync(dev1, "u1", Confirm, "adm", v2 + 1000));
        Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u1", Confirm, "adm3", v2));
        Assert.True(await svc.HasAsync("u1", "DEV1", Confirm));

        // Dziennik: nadanie, odebranie, nadanie, z wykonawcami; przydział zachowuje jeden wiersz.
        await using var read = db.NewApp();
        var log = await read.OperationRightChangeLogs.AsNoTracking().OrderBy(l => l.RecId).ToListAsync();
        Assert.Equal(new[] { "Grant", "Revoke", "Grant" }, log.Select(l => l.Action));
        Assert.Equal(new[] { "adm", "adm2", "adm3" }, log.Select(l => l.ActorUserId));
        Assert.All(log, l => { Assert.Equal("Assignment", l.Kind); Assert.Equal(dev1, l.CompanyRecId); Assert.Equal(Confirm, l.RightCode); });
        var row = await read.OperationRightAssignments.AsNoTracking().SingleAsync();
        Assert.Null(row.RevokedDateTime);
        Assert.Equal("adm3", row.GrantedBy);

        // Ograniczenia bazy: pusty kod prawa i niespójne odebranie są odrzucane.
        await using var bad = db.NewApp();
        bad.OperationRightAssignments.Add(new OperationRightAssignment
        {
            CompanyRecId = dev1, UserId = "u1", RightCode = " ", GrantedDateTime = DateTime.UtcNow, GrantedBy = "adm"
        });
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => bad.SaveChangesAsync());
        Assert.Contains("CK_OperationRightAssignment_Code", ex.InnerException!.Message);
        await using var bad2 = db.NewApp();
        bad2.OperationRightAssignments.Add(new OperationRightAssignment
        {
            CompanyRecId = dev1, UserId = "u1", RightCode = "X.Y", GrantedDateTime = DateTime.UtcNow, GrantedBy = "adm", RevokedDateTime = DateTime.UtcNow
        });
        ex = await Assert.ThrowsAsync<DbUpdateException>(() => bad2.SaveChangesAsync());
        Assert.Contains("CK_OperationRightAssignment_Revoke", ex.InnerException!.Message);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Role_matrix_is_a_template_that_does_not_grant_access_by_itself(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, dev2) = await CompaniesAsync(db);
        await MemberAsync(db, "u1", dev1);
        await MemberAsync(db, "u1", dev2);

        await using var app = db.NewApp();
        var svc = new OperationRightService(app);
        Assert.Equal(RightChangeResult.Changed, await svc.AddToMatrixAsync("Sprzedaż", Confirm, "adm"));
        Assert.Equal(RightChangeResult.Unchanged, await svc.AddToMatrixAsync("Sprzedaż", Confirm, "adm"));
        Assert.Equal(RightChangeResult.Invalid, await svc.AddToMatrixAsync("Sprzedaż", "Made.Up", "adm"));
        Assert.Equal(RightChangeResult.Changed, await svc.AddToMatrixAsync("Sprzedaż", OperationRights.SalesOrderMaintain, "adm"));

        // Sama macierz nie daje dostępu.
        Assert.False(await svc.HasAsync("u1", "DEV1", Confirm));

        // Zastosowanie szablonu w jednej spółce tworzy osobne, audytowane przydziały tylko tam.
        Assert.Equal(2, await svc.ApplyRoleTemplateAsync(dev1, "u1", "Sprzedaż", "adm"));
        Assert.Equal(0, await svc.ApplyRoleTemplateAsync(dev1, "u1", "Sprzedaż", "adm"));
        Assert.True(await svc.HasAsync("u1", "DEV1", Confirm));
        Assert.False(await svc.HasAsync("u1", "DEV2", Confirm));
        Assert.False(await svc.HasAsync("u1", "DEV1", Approve));

        // Zmiana szablonu nie zmienia istniejących przydziałów (jawne odebranie jest osobną operacją).
        Assert.Equal(RightChangeResult.Changed, await svc.RemoveFromMatrixAsync("Sprzedaż", Confirm, "adm"));
        Assert.True(await svc.HasAsync("u1", "DEV1", Confirm));

        await using var read = db.NewApp();
        var log = await read.OperationRightChangeLogs.AsNoTracking().ToListAsync();
        Assert.Equal(3, log.Count(l => l.Kind == "Matrix"));
        Assert.Equal(2, log.Count(l => l.Kind == "Assignment" && l.Source == "Role:Sprzedaż"));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Role_template_keeps_revocations_and_reports_the_partial_result(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, _) = await CompaniesAsync(db);
        await MemberAsync(db, "u1", dev1);
        await using var app = db.NewApp();
        var svc = new OperationRightService(app);
        Assert.Equal(RightChangeResult.Changed, await svc.AddToMatrixAsync("Sprzedaż", Confirm, "adm"));
        Assert.Equal(RightChangeResult.Changed, await svc.AddToMatrixAsync("Sprzedaż", OperationRights.SalesOrderMaintain, "adm"));
        Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, "u1", Confirm, "adm", null));
        uint version;
        await using (var read = db.NewApp())
            version = (await read.OperationRightAssignments.AsNoTracking().SingleAsync(a => a.RightCode == Confirm)).Version;
        Assert.Equal(RightChangeResult.Changed, await svc.RevokeAsync(dev1, "u1", Confirm, "adm", version));

        // jedno prawo nowe, drugie wcześniej cofnięte: nowe się nadaje, cofnięte zostaje cofnięte i jest wskazane
        var result = await svc.ApplyRoleTemplateDetailedAsync(dev1, "u1", "Sprzedaż", "adm");
        Assert.Equal((1, 0), (result.Granted, result.AlreadyHeld));
        Assert.Equal(new[] { Confirm }, result.SkippedRevoked);
        Assert.Empty(result.Failed);
        Assert.Contains("Pominięto cofnięte prawa", result.Describe());
        Assert.Contains(Confirm, result.Describe());
        Assert.False(await svc.HasAsync("u1", "DEV1", Confirm));
        Assert.True(await svc.HasAsync("u1", "DEV1", OperationRights.SalesOrderMaintain));

        // ponowne zastosowanie niczego nie zmienia, a cofnięte prawo wraca tylko jawną decyzją z tokenem wersji
        var again = await svc.ApplyRoleTemplateDetailedAsync(dev1, "u1", "Sprzedaż", "adm");
        Assert.Equal((0, 1), (again.Granted, again.AlreadyHeld));
        Assert.Equal(RightChangeResult.Conflict, await svc.GrantAsync(dev1, "u1", Confirm, "adm", null));
    }

    private sealed record Session(HttpClient Client, string AccountId, string Token);

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_operations_are_denied_by_default_and_rights_are_enforced_on_the_server(string variable)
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

        async Task<Session> LoginUserAsync(string name, params string[] roles)
        {
            var id = await factory.SeedUserAsync(name, Pwd, roles);
            var client = NewClient(factory);
            Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, name, Pwd)).StatusCode);
            return new Session(client, id, FormToken(await client.GetStringAsync("/Company/Select")));
        }

        var admin = await LoginUserAsync("rights-admin", "Admin");
        var confirmer = await LoginUserAsync("rights-confirm", "Sprzedaż");
        var approver = await LoginUserAsync("rights-approve", "Sprzedaż");
        var both = await LoginUserAsync("rights-both", "Sprzedaż");
        var plain = await LoginUserAsync("rights-plain", "Sprzedaż");
        foreach (var s in new[] { admin, confirmer, approver, both, plain })
            await MemberAsync(db, s.AccountId, dev1);
        await MemberAsync(db, confirmer.AccountId, dev2); // członek drugiej spółki bez przydziału w niej

        async Task<HttpStatusCode> PostAsync(Session s, string action, string company)
        {
            var resp = await s.Client.PostAsync($"/probe/rights/{action}?company={company}", new FormUrlEncodedContent(
                new Dictionary<string, string> { ["__RequestVerificationToken"] = s.Token }));
            return resp.StatusCode;
        }

        using (var scope = factory.Services.CreateScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<IOperationRightService>();
            Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, confirmer.AccountId, Confirm, admin.AccountId, null));
            Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, approver.AccountId, Approve, admin.AccountId, null));
            Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, both.AccountId, Confirm, admin.AccountId, null));
            Assert.Equal(RightChangeResult.Changed, await svc.GrantAsync(dev1, both.AccountId, Approve, admin.AccountId, null));
        }

        // Domyślna odmowa: konto bez przydziału i Admin (nie jest obejściem).
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(plain, "confirm", "DEV1"));
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(plain, "approve", "DEV1"));
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(admin, "confirm", "DEV1"));
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(admin, "approve", "DEV1"));

        // Rozdzielenie potwierdzenia realizacji od zatwierdzenia rozliczenia; konto z obydwoma prawami robi oba.
        Assert.Equal(HttpStatusCode.OK, await PostAsync(confirmer, "confirm", "DEV1"));
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(confirmer, "approve", "DEV1"));
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(approver, "confirm", "DEV1"));
        Assert.Equal(HttpStatusCode.OK, await PostAsync(approver, "approve", "DEV1"));
        Assert.Equal(HttpStatusCode.OK, await PostAsync(both, "confirm", "DEV1"));
        Assert.Equal(HttpStatusCode.OK, await PostAsync(both, "approve", "DEV1"));

        // Obca spółka (brak członkostwa) i spółka, w której prawo nie zostało nadane; zmiana spółki nie przenosi prawa.
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(both, "confirm", "DEV2"));
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(confirmer, "confirm", "DEV2"));
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(confirmer, "confirm", ""));

        // Odebranie prawa działa przy kolejnej operacji tej samej sesji.
        using (var scope = factory.Services.CreateScope())
        {
            var svc = scope.ServiceProvider.GetRequiredService<IOperationRightService>();
            var v = (await db.NewApp().OperationRightAssignments.AsNoTracking()
                .SingleAsync(a => a.UserId == both.AccountId && a.RightCode == Approve)).Version;
            Assert.Equal(RightChangeResult.Changed, await svc.RevokeAsync(dev1, both.AccountId, Approve, admin.AccountId, v));
        }
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(both, "approve", "DEV1"));
        Assert.Equal(HttpStatusCode.OK, await PostAsync(both, "confirm", "DEV1"));

        // Odebranie członkostwa działa przy kolejnej operacji mimo aktywnego przydziału.
        await factory.SetMembershipAsync(confirmer.AccountId, dev1, false);
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(confirmer, "confirm", "DEV1"));
    }

    private static Dictionary<string, string> FormFields(string html, string formAction)
    {
        var forms = Regex.Matches(html, "<form[^>]*action=\"" + Regex.Escape(formAction) + "[^\"]*\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
        Assert.True(forms.Count > 0, "Brak formularza " + formAction);
        var fields = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(forms[0].Groups[1].Value, "<input[^>]*>"))
        {
            var name = Regex.Match(m.Value, "name=\"([^\"]+)\"");
            if (!name.Success) continue;
            var value = Regex.Match(m.Value, "value=\"([^\"]*)\"");
            fields[name.Groups[1].Value] = value.Success ? WebUtility.HtmlDecode(value.Groups[1].Value) : "";
        }
        return fields;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Admin_screen_grants_and_revokes_with_audit_and_non_admin_cannot_escalate(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var (dev1, _) = await CompaniesAsync(db);

        using var factory = new AppFactory(configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        await factory.InitializeAuthAsync();
        var adminId = await factory.SeedUserAsync("scr-admin", Pwd, "Admin");
        var targetId = await factory.SeedUserAsync("scr-target", Pwd, "Sprzedaż");
        var sellerId = await factory.SeedUserAsync("scr-seller", Pwd, "Sprzedaż");
        await MemberAsync(db, targetId, dev1);
        await MemberAsync(db, sellerId, dev1);

        var adminClient = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(adminClient, "scr-admin", Pwd)).StatusCode);
        var memberUrl = $"/Admin/Companies/{dev1}/Rights/Member/{targetId}";

        // Nadanie z ekranu: formularz niesie token antiforgery; zapis jest audytowany kontem administratora.
        var page = await adminClient.GetStringAsync(memberUrl);
        Assert.Contains(Confirm, page);
        var grant = FormFields(page, $"/Admin/Companies/{dev1}/Rights/Grant");
        grant["right"] = Confirm;
        var resp = await adminClient.PostAsync($"/Admin/Companies/{dev1}/Rights/Grant", new FormUrlEncodedContent(grant));
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        await using (var read = db.NewApp())
        {
            var row = await read.OperationRightAssignments.AsNoTracking().SingleAsync();
            Assert.Equal((targetId, Confirm, adminId), (row.UserId, row.RightCode, row.GrantedBy));
        }

        // Odebranie z ekranu wymaga tokenu wersji; brak wersji to 400, nieaktualna to 409.
        page = await adminClient.GetStringAsync(memberUrl);
        var revoke = FormFields(page, $"/Admin/Companies/{dev1}/Rights/Revoke");
        var noVersion = new Dictionary<string, string>(revoke); noVersion.Remove("version");
        Assert.Equal(HttpStatusCode.BadRequest, (await adminClient.PostAsync($"/Admin/Companies/{dev1}/Rights/Revoke", new FormUrlEncodedContent(noVersion))).StatusCode);
        var stale = new Dictionary<string, string>(revoke) { ["version"] = "1" };
        Assert.Equal(HttpStatusCode.Conflict, (await adminClient.PostAsync($"/Admin/Companies/{dev1}/Rights/Revoke", new FormUrlEncodedContent(stale))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await adminClient.PostAsync($"/Admin/Companies/{dev1}/Rights/Revoke", new FormUrlEncodedContent(revoke))).StatusCode);

        // Nieznane prawo z sfałszowanego formularza jest odrzucone.
        grant["right"] = "Made.Up";
        Assert.Equal(HttpStatusCode.BadRequest, (await adminClient.PostAsync($"/Admin/Companies/{dev1}/Rights/Grant", new FormUrlEncodedContent(grant))).StatusCode);

        // Historia pokazuje nadanie i odebranie.
        var history = await adminClient.GetStringAsync($"/Admin/Companies/{dev1}/Rights/History");
        Assert.Contains("nadanie", history);
        Assert.Contains("odebranie", history);
        Assert.Contains("scr-target", history);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/Admin/OperationRights/Matrix")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync($"/Admin/Companies/{dev1}/Rights")).StatusCode);

        // Brak eskalacji: zwykłe konto (nawet z członkostwem) nie nadaje sobie praw ani nie czyta ekranu.
        var seller = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(seller, "scr-seller", Pwd)).StatusCode);
        var token = FormToken(await seller.GetStringAsync("/Company/Select"));
        var attempt = await seller.PostAsync($"/Admin/Companies/{dev1}/Rights/Grant", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["userId"] = sellerId, ["right"] = Approve, ["__RequestVerificationToken"] = token
        }));
        Assert.NotEqual(HttpStatusCode.OK, attempt.StatusCode);
        Assert.DoesNotContain("/Rights/Member", attempt.Headers.Location?.ToString() ?? "");
        Assert.NotEqual(HttpStatusCode.OK, (await seller.GetAsync($"/Admin/Companies/{dev1}/Rights")).StatusCode);
        await using (var read = db.NewApp())
            Assert.DoesNotContain(await read.OperationRightAssignments.AsNoTracking().ToListAsync(), a => a.UserId == sellerId);
    }
}
