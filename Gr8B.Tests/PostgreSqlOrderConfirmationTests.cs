using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Gr8B.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-026 / OP-02: atomowe potwierdzenie zamówienia z projektem, idempotencja, konflikty i bramka profilu finansowego.</summary>
public class PostgreSqlOrderConfirmationTests
{
    private const string Pwd = "Tests-Passw0rd!";

    internal sealed class OpenGate : IFinanceProfileGate
    {
        public Func<Task>? BeforeReturn { get; init; }
        public async Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default)
        {
            if (BeforeReturn != null) await BeforeReturn();
            return null;
        }
    }

    internal sealed class Ctx
    {
        public required PostgreSqlCompanyKeysTests.TemporaryDb Db { get; init; }
        public required PostgreSqlCompanyKeysTests.Fixtures F { get; init; }
        public long Employee { get; init; }
        public long Item { get; init; }
        public long Unit { get; init; }
        public long ConfirmedStatus { get; init; }
        public long Priority { get; init; }
        public int BaseProjects { get; init; }
    }

    internal static async Task<Ctx> SetupAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        await db.EnsureOrderFixturesAsync();
        var quotation = await db.AddQuotationAsync("DEV1", "ITEM-FIX", f.Cust1, null);
        var quotationLine = await db.AddLineAsync("DEV1", quotation, 1);
        await using var app = db.NewApp();
        var item = await app.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.RecId == quotationLine);
        var unit = await app.InventTables.AsNoTracking().Where(i => i.RecId == item.ItemId).Select(i => i.UnitId).SingleAsync();
        app.SalesOrderStatuses.Add(new SalesOrderStatus { StatusId = 3, StatusCode = OrderStatusCodes.Revision, StatusName = "Zmiana warunków", IsActive = true, IsDefault = false });
        var confirmed = new SalesOrderStatus { StatusId = 2, StatusCode = SalesOrderConfirmationService.ConfirmedStatusCode, StatusName = "Potwierdzone", IsActive = true, IsDefault = false };
        app.SalesOrderStatuses.Add(confirmed);
        app.NumberSequences.Add(new NumberSequence
        {
            Code = "PRJ", DataAreaId = "DEV1", Format = "PRJ-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow
        });
        await app.SaveChangesAsync();
        return new Ctx { Db = db, F = f, Employee = employee, Item = item.ItemId, Unit = unit, ConfirmedStatus = confirmed.RecId, Priority = await app.ProjectPrioryties.Select(p => p.RecId).FirstAsync(), BaseProjects = await app.ProjTables.CountAsync() };
    }

    /// <summary>Zamówienie robocze z walutą i dwiema pozycjami (2 x 10 x 90% = 18 oraz 1 x 5 = 5; razem 23).</summary>
    internal static async Task<long> OrderAsync(Ctx c, string number, long? cust = null, string company = "DEV1", bool lines = true)
    {
        var id = await c.Db.AddOrderAsync(company, number, cust ?? c.F.Cust1, null, c.Employee);
        await using var app = c.Db.NewApp();
        var order = await app.SalesOrders.SingleAsync(o => o.RecId == id);
        order.CurrencyCode = c.Db.Currency;
        if (lines)
        {
            app.SalesOrderLines.AddRange(Line(id, 1, 2m, 10m, 10m, c), Line(id, 2, 1m, 5m, 0m, c));
            order.TotalAmount = 23m;
        }
        await app.SaveChangesAsync();
        return id;
    }

    internal static SalesOrderLine Line(long order, int no, decimal qty, decimal price, decimal pct, Ctx c) => new()
    {
        SalesOrderId = order, ItemId = c.Item, UnitId = c.Unit, LineNumber = no, Qty = qty, QtyOrdered = qty, SalesPrice = price,
        DiscountPercentage = pct, TotalLineAmount = SalesOrderConfirmationService.LineTotal(qty, price, pct), CreatedDateTime = DateTime.UtcNow
    };

    internal static ConfirmOrderCommand Cmd(Ctx c, long order, uint version, Guid? key = null, long? existing = null, string? newName = "", string company = "DEV1")
        => new(company, order, version, key ?? Guid.NewGuid(), new DateOnly(2026, 12, 20), "uwagi", existing,
            existing == null ? new ProjectDraft(newName == "" ? "Projekt " + order : newName, null, null, null, c.Priority) : null, c.Employee, "editor");

    internal static async Task<uint> VersionAsync(Ctx c, long order)
    {
        await using var app = c.Db.NewApp();
        return (await app.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).Version;
    }

    internal static SalesOrderConfirmationService Service(AppDbContext app, IFinanceProfileGate? gate = null, IOrderExecutionReader? execution = null)
        => new(app, new NumberSequenceService(app), gate ?? new OpenGate(), execution);

    internal static async Task<(int Projects, int Confirmations)> CountsAsync(Ctx c)
    {
        await using var app = c.Db.NewApp();
        return (await app.ProjTables.CountAsync() - c.BaseProjects, await app.SalesOrderConfirmations.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Confirmation_with_new_project_is_atomic_and_snapshots_the_order(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var order = await OrderAsync(c, "SO-A");
        var version = await VersionAsync(c, order);

        await using var app = db.NewApp();
        var result = await Service(app).ConfirmAsync(Cmd(c, order, version));
        Assert.Equal(ConfirmOutcome.Confirmed, result.Outcome);

        await using var read = db.NewApp();
        var o = await read.SalesOrders.AsNoTracking().SingleAsync(x => x.RecId == order);
        var project = await read.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == result.ProjectId);
        Assert.Equal(c.ConfirmedStatus, o.SalesOrderStatus);
        Assert.Equal(project.RecId, o.ProjId);
        Assert.Equal((c.F.Cust1, "DEV1", "Projekt " + order, db.Currency), (project.CustId, project.DataAreaId, project.ProjName, project.CurrencyCode));
        Assert.False(string.IsNullOrWhiteSpace(project.ProjId));
        Assert.Equal(c.Employee, project.ManagerId); // domyślnie opiekun zamówienia

        var confirmation = await read.SalesOrderConfirmations.AsNoTracking().Include(x => x.Lines).SingleAsync();
        Assert.Equal((1, true, project.RecId, 23m, "SO-A"), (confirmation.VersionNo, confirmation.ProjectCreated, confirmation.ProjectRecId, confirmation.TotalAmount, confirmation.SalesOrderNumber));
        Assert.Equal(new DateOnly(2026, 12, 20), confirmation.ConfirmationDate);
        Assert.Equal(new[] { 18m, 5m }, confirmation.Lines.OrderBy(l => l.LineNumber).Select(l => l.TotalLineAmount).ToArray());
        Assert.All(confirmation.Lines, l => Assert.False(string.IsNullOrEmpty(l.ItemName)));

        // Późniejsza zmiana kartoteki i pozycji nie zmienia migawki.
        await using (var edit = db.NewApp())
        {
            (await edit.InventTables.SingleAsync(i => i.RecId == c.Item)).ItemName = "Zmieniona nazwa";
            (await edit.SalesOrderLines.FirstAsync(l => l.SalesOrderId == order && l.LineNumber == 1)).SalesPrice = 999m;
            await edit.SaveChangesAsync();
        }
        await using var after = db.NewApp();
        var snap = await after.SalesOrderConfirmationLines.AsNoTracking().SingleAsync(l => l.LineNumber == 1);
        Assert.Equal((10m, 18m), (snap.SalesPrice, snap.TotalLineAmount));
        Assert.NotEqual("Zmieniona nazwa", snap.ItemName);

        // Dziennik jest chroniony kluczami: druga wersja 1 dla zamówienia jest odrzucona.
        after.SalesOrderConfirmations.Add(new SalesOrderConfirmation
        {
            DataAreaId = "DEV1", SalesOrderRecId = order, VersionNo = 1, RequestKey = Guid.NewGuid(), ConfirmationDate = new DateOnly(2026, 12, 21),
            ConfirmedDateTime = DateTime.UtcNow, ConfirmedByEmployeeId = c.Employee, ConfirmedByAccount = "x", ProjectRecId = project.RecId,
            CustId = c.F.Cust1, CurrencyCode = db.Currency, SalesOrderNumber = "SO-A"
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => after.SaveChangesAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Two_orders_of_the_same_customer_join_one_existing_project(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var first = await OrderAsync(c, "SO-1");
        var second = await OrderAsync(c, "SO-2");
        await using var app = db.NewApp();
        var one = await Service(app).ConfirmAsync(Cmd(c, first, await VersionAsync(c, first)));
        Assert.True(one.Success);

        await using var app2 = db.NewApp();
        var two = await Service(app2).ConfirmAsync(Cmd(c, second, await VersionAsync(c, second), existing: one.ProjectId));
        Assert.Equal(ConfirmOutcome.Confirmed, two.Outcome);
        Assert.Equal(one.ProjectId, two.ProjectId);

        await using var read = db.NewApp();
        Assert.Equal(1, await read.ProjTables.CountAsync() - c.BaseProjects); // OP02-B: bez nowego projektu
        Assert.Equal(2, await read.SalesOrders.CountAsync(o => o.ProjId == one.ProjectId));
        Assert.Equal(new[] { true, false }, (await read.SalesOrderConfirmations.OrderBy(x => x.RecId).Select(x => x.ProjectCreated).ToListAsync()).ToArray());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Foreign_or_invalid_project_and_bad_orders_are_rejected_without_partial_writes(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var cust3 = await db.AddCustomerAsync("DEV1", "C3");
        var otherCustomerProject = await db.AddProjectAsync("DEV1", "OWN-C3", cust3);
        var otherCompanyProject = await db.AddProjectAsync("DEV2", "OWN-D2", c.F.Cust2);
        var order = await OrderAsync(c, "SO-C");
        var noLines = await OrderAsync(c, "SO-NOL", lines: false);
        var version = await VersionAsync(c, order);

        async Task<ConfirmOrderResult> Try(ConfirmOrderCommand cmd)
        {
            await using var app = db.NewApp();
            return await Service(app).ConfirmAsync(cmd);
        }
        var baseline = await CountsAsync(c);

        // OP02-C: projekt innego klienta, innej spółki, nieistniejący, brak wyboru i oba wybory naraz.
        foreach (var existing in new long[] { otherCustomerProject, otherCompanyProject, 999999 })
            Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, order, version, existing: existing))).Outcome);
        Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, order, version) with { NewProject = null })).Outcome);
        Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, order, version, existing: otherCustomerProject) with { NewProject = new ProjectDraft("X", null, null, null, c.Priority) })).Outcome);
        Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, order, version, newName: "  "))).Outcome);
        Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, order, version, newName: "Project OWN-C3"))).Outcome); // nazwa istnieje w spółce
        Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, noLines, await VersionAsync(c, noLines)))).Outcome); // brak pozycji
        Assert.Equal(ConfirmOutcome.NotFound, (await Try(Cmd(c, order, version, company: "DEV2"))).Outcome); // zamówienie innej spółki
        Assert.Equal(baseline, await CountsAsync(c));
        await using (var read = db.NewApp())
            Assert.Null((await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).ProjId);

        // Klient wycofany i niespójna kwota pozycji blokują potwierdzenie.
        await using (var edit = db.NewApp())
        {
            (await edit.CustTables.SingleAsync(x => x.RecId == c.F.Cust1)).IsActive = false;
            await edit.SaveChangesAsync();
        }
        Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, order, version))).Outcome);
        await using (var edit = db.NewApp())
        {
            (await edit.CustTables.SingleAsync(x => x.RecId == c.F.Cust1)).IsActive = true;
            (await edit.SalesOrderLines.FirstAsync(l => l.SalesOrderId == order && l.LineNumber == 1)).TotalLineAmount = 1m;
            await edit.SaveChangesAsync();
        }
        Assert.Equal(ConfirmOutcome.Invalid, (await Try(Cmd(c, order, version))).Outcome);
        Assert.Equal(baseline, await CountsAsync(c));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Stale_version_is_a_conflict_and_a_late_change_rolls_back_the_new_project(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var order = await OrderAsync(c, "SO-D");
        var stale = await VersionAsync(c, order);
        await using (var edit = db.NewApp()) // druga osoba zmienia zamówienie po otwarciu formularza
        {
            (await edit.SalesOrders.SingleAsync(o => o.RecId == order)).Description = "zmiana";
            await edit.SaveChangesAsync();
        }
        await using (var app = db.NewApp())
            Assert.Equal(ConfirmOutcome.Conflict, (await Service(app).ConfirmAsync(Cmd(c, order, stale))).Outcome); // OP02-D
        Assert.Equal((0, 0), await CountsAsync(c));

        // Zmiana już po walidacji, tuż przed zapisem: projekt utworzony w transakcji nie może pozostać.
        var fresh = await VersionAsync(c, order);
        var racing = new OpenGate
        {
            BeforeReturn = async () =>
            {
                await using var other = db.NewApp();
                (await other.SalesOrders.SingleAsync(o => o.RecId == order)).Description = "wyścig";
                await other.SaveChangesAsync();
            }
        };
        await using (var app = db.NewApp())
            Assert.Equal(ConfirmOutcome.Conflict, (await Service(app, racing).ConfirmAsync(Cmd(c, order, fresh))).Outcome);
        Assert.Equal((0, 0), await CountsAsync(c));
        await using var read = db.NewApp();
        var o = await read.SalesOrders.AsNoTracking().SingleAsync(x => x.RecId == order);
        Assert.Null(o.ProjId);
        Assert.NotEqual(c.ConfirmedStatus, o.SalesOrderStatus);

        // Po odświeżeniu potwierdzenie przechodzi, a drugie, nowe potwierdzenie tego samego zamówienia jest konfliktem.
        await using (var app = db.NewApp())
            Assert.True((await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)))).Success);
        await using (var app = db.NewApp())
            Assert.Equal(ConfirmOutcome.Conflict, (await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)))).Outcome);
        Assert.Equal((1, 1), await CountsAsync(c));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Retry_after_lost_response_returns_the_previous_result_and_parallel_requests_create_one_result(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var order = await OrderAsync(c, "SO-E");
        var version = await VersionAsync(c, order);
        var key = Guid.NewGuid();

        // OP02-E: ponowienie po poprawnym zapisie, także ze starą wersją, zwraca ten sam wynik bez duplikatu.
        await using (var app = db.NewApp())
        {
            var first = await Service(app).ConfirmAsync(Cmd(c, order, version, key));
            Assert.Equal(ConfirmOutcome.Confirmed, first.Outcome);
            await using var app2 = db.NewApp();
            var again = await Service(app2).ConfirmAsync(Cmd(c, order, version, key));
            Assert.Equal((ConfirmOutcome.Repeated, first.ConfirmationId, first.ProjectId), (again.Outcome, again.ConfirmationId, again.ProjectId));
        }
        Assert.Equal((1, 1), await CountsAsync(c));

        // Dwie równoległe sesje z tym samym kluczem na nowym zamówieniu: jeden wynik, jeden projekt.
        var order2 = await OrderAsync(c, "SO-E2");
        var v2 = await VersionAsync(c, order2);
        var key2 = Guid.NewGuid();
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
        {
            await using var app = db.NewApp();
            return await Service(app).ConfirmAsync(Cmd(c, order2, v2, key2));
        }));
        Assert.All(results, r => Assert.True(r.Success, r.Outcome + ": " + string.Join(";", r.Errors)));
        Assert.Single(results.Select(r => r.ConfirmationId).Distinct());
        Assert.Equal((2, 2), await CountsAsync(c));

        // Dwie równoległe sesje z różnymi kluczami: dokładnie jedno potwierdzenie, drugie kontrolowany konflikt.
        var order3 = await OrderAsync(c, "SO-E3");
        var v3 = await VersionAsync(c, order3);
        var race = await Task.WhenAll(Enumerable.Range(0, 2).Select(async i =>
        {
            await using var app = db.NewApp();
            return await Service(app).ConfirmAsync(Cmd(c, order3, v3, newName: "Race " + i));
        }));
        Assert.Equal(1, race.Count(r => r.Outcome == ConfirmOutcome.Confirmed));
        Assert.Equal(1, race.Count(r => r.Outcome == ConfirmOutcome.Conflict));
        Assert.Equal((3, 3), await CountsAsync(c)); // przegrany nie zostawił projektu
    }

    [Fact]
    public async Task Finance_profile_gate_blocks_by_default_and_opens_only_for_a_test_profile_outside_production()
    {
        IConfiguration Config(bool enabled) => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Finance:TestProfileEnabled"] = enabled.ToString() }).Build();
        IHostEnvironment Env(string name) => new FakeEnv(name);

        Assert.NotNull(await new ConfigurationFinanceProfileGate(Config(false), Env("Development")).RejectionAsync("DEV1"));
        Assert.NotNull(await new ConfigurationFinanceProfileGate(Config(true), Env("Production")).RejectionAsync("DEV1"));
        Assert.NotNull(await new ConfigurationFinanceProfileGate(Config(true), Env("Staging")).RejectionAsync("DEV1"));
        Assert.Null(await new ConfigurationFinanceProfileGate(Config(true), Env("Development")).RejectionAsync("DEV1"));
        Assert.Null(await new ConfigurationFinanceProfileGate(Config(true), Env("Testing")).RejectionAsync("DEV1"));
    }

    private sealed class FakeEnv(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Gr8B";
        public string ContentRootPath { get; set; } = "/";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Unapproved_profile_blocks_confirmation_without_writing(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var order = await OrderAsync(c, "SO-G");
        var closed = new ConfigurationFinanceProfileGate(new ConfigurationBuilder().Build(), new FakeEnv("Development"));
        await using var app = db.NewApp();
        var result = await Service(app, closed).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)));
        Assert.Equal(ConfirmOutcome.Blocked, result.Outcome);
        Assert.Contains("US-032", result.Errors.Single());
        Assert.Equal((0, 0), await CountsAsync(c));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_confirmation_requires_the_right_the_company_and_an_approved_profile(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var order = await OrderAsync(c, "SO-H");
        var order2 = await OrderAsync(c, "SO-H2");
        string email;
        await using (var read = db.NewApp())
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == c.Employee)).Email!;
        var user = email.Split('@')[0];

        void Npgsql<TContext>(IServiceCollection s, string schema) where TContext : DbContext
        {
            s.RemoveAll<DbContextOptions<TContext>>();
            foreach (var d in s.Where(d => d.ServiceType.IsGenericType && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                         && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
                s.Remove(d);
            s.AddDbContext<TContext>(o => o.UseNpgsql(db.ConnectionString, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
        }
        var gateOpen = false;
        using var factory = new AppFactory(configure: s =>
        {
            Npgsql<AuthDbContext>(s, "auth");
            Npgsql<AppDbContext>(s, "erp");
            s.RemoveAll<IFinanceProfileGate>();
            s.AddSingleton<IFinanceProfileGate>(new ToggleGate(() => gateOpen));
        });
        var account = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        long dev1;
        await using (var read = db.NewApp())
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(account, dev1, true);

        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);

        // Bez prawa SalesOrder.Confirm: odmowa formularza i zapisu.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/SalesOrders/Confirm/{order}?company=DEV1")).StatusCode);

        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesOrderConfirm, "adm", null));

        var prio = c.Priority;
        async Task<(string Html, Dictionary<string, string> Fields)> FormAsync(long id)
        {
            var resp = await client.GetAsync($"/SalesOrders/Confirm/{id}?company=DEV1");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var html = await resp.Content.ReadAsStringAsync();
            var fields = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(html, "<input[^>]*>"))
            {
                var name = Regex.Match(m.Value, "name=\"([^\"]+)\"");
                var type = Regex.Match(m.Value, "type=\"([^\"]+)\"");
                if (!name.Success || type.Success && type.Groups[1].Value == "radio") continue;
                var value = Regex.Match(m.Value, "value=\"([^\"]*)\"");
                fields[name.Groups[1].Value] = value.Success ? WebUtility.HtmlDecode(value.Groups[1].Value) : "";
            }
            fields["ProjectMode"] = "new";
            fields["NewProjectName"] = "Projekt HTTP " + id;
            fields["NewProjectPriorityId"] = prio.ToString();
            fields["ConfirmationDate"] = "2026-12-20";
            return (html, fields);
        }

        var (html, fields) = await FormAsync(order);
        Assert.Contains("SO-H", html);

        // Profil niezatwierdzony: serwer odrzuca potwierdzenie, nic nie powstaje.
        var blocked = await client.PostAsync($"/SalesOrders/Confirm?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Equal((0, 0), await CountsAsync(c));

        // Profil zatwierdzony: potwierdzenie przechodzi, a powtórzenie tego samego formularza nie dubluje wyniku.
        gateOpen = true;
        var ok = await client.PostAsync($"/SalesOrders/Confirm?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        var retry = await client.PostAsync($"/SalesOrders/Confirm?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, retry.StatusCode);
        Assert.Equal((1, 1), await CountsAsync(c));
        await using (var read = db.NewApp())
            Assert.Equal(c.ConfirmedStatus, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).SalesOrderStatus);

        // Potwierdzone zamówienie jest zablokowane do edycji, formularz potwierdzenia nie otwiera się drugi raz.
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync($"/SalesOrders/Confirm/{order}?company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync($"/SalesOrders/Edit/{order}?company=DEV1")).StatusCode);
        Assert.Contains("potwierdzone", await client.GetStringAsync($"/SalesOrders/Details/{order}?company=DEV1"));

        // Obca spółka: brak członkostwa w DEV2 oznacza odmowę, a podmieniony identyfikator zamówienia innej spółki to 404 w DEV1.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/SalesOrders/Confirm/{order2}?company=DEV2")).StatusCode);
        var (_, fields2) = await FormAsync(order2);
        fields2["OrderId"] = "999999";
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync("/SalesOrders/Confirm?company=DEV1", new FormUrlEncodedContent(fields2))).StatusCode);
        Assert.Equal((1, 1), await CountsAsync(c));
    }

    private sealed class ToggleGate(Func<bool> open) : IFinanceProfileGate
    {
        public Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default)
            => Task.FromResult<string?>(open() ? null : ConfigurationFinanceProfileGate.NotApproved);
    }
}
