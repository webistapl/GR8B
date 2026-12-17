using System.Net;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;
using static Gr8B.Tests.PostgreSqlOrderConfirmationTests;

namespace Gr8B.Tests;

/// <summary>US-026 / OP-11: zlecenia pracy projektu — źródła, stany, powody, wersje i współbieżność.</summary>
public class PostgreSqlWorkOrderTests
{
    private const string Pwd = "Tests-Passw0rd!";
    internal static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    internal static async Task<Ctx> SetupWithNumbersAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var c = await SetupAsync(db);
        await using var app = db.NewApp();
        app.NumberSequences.Add(new NumberSequence { Code = "WRK", DataAreaId = "DEV1", Format = "ZP-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow });
        (await app.ProjTables.SingleAsync(p => p.RecId == c.F.Proj1)).IsActive = true; // projekt z fixture jest domyślnie nieaktywny
        await app.SaveChangesAsync();
        return c;
    }

    internal static WorkOrderDraft Draft(Ctx c, long? project = null, long? source = null, string? name = "Montaż", string? scope = "Zakres prac", decimal? hours = 8m)
        => new(project ?? c.F.Proj1, name, scope, c.Employee, Today, Today.AddDays(5), hours, source);

    internal static async Task<WorkOrderResult> Create(Ctx c, WorkOrderDraft data, Guid? key = null, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        return await new WorkOrderService(app, new NumberSequenceService(app)).CreateAsync(new CreateWorkOrderCommand(company, key ?? Guid.NewGuid(), data, c.Employee, "mgr"));
    }

    internal static async Task<WorkOrderResult> Do(Ctx c, long id, WorkOrderAction action, string? reason = null, uint? version = null, IWorkCardReader? cards = null, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        var v = version ?? (await app.WorkOrders.AsNoTracking().SingleAsync(w => w.RecId == id)).Version;
        return await new WorkOrderService(app, new NumberSequenceService(app), cards).TransitionAsync(new WorkOrderTransition(company, id, v, action, reason, c.Employee, "mgr"));
    }

    internal static async Task<WorkOrder> ReadAsync(Ctx c, long id)
    {
        await using var app = c.Db.NewApp();
        return await app.WorkOrders.AsNoTracking().SingleAsync(w => w.RecId == id);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Standalone_work_order_without_production_can_be_released(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var created = await Create(c, Draft(c));
        Assert.True(created.Success, string.Join(";", created.Errors));
        Assert.Equal("ZP-0001", created.WorkOrderNo);
        var w = await ReadAsync(c, created.WorkOrderId!.Value);
        Assert.Equal((WorkOrderStatuses.Draft, null, c.F.Proj1, "mgr"), (w.Status, w.SalesOrderLineRecId, w.ProjectRecId, w.CreatedByAccount));
        Assert.False(WorkOrderRules.AcceptsExecution(w.Status)); // szkic nie przyjmuje wykonania

        Assert.True((await Do(c, w.RecId, WorkOrderAction.Release)).Success);
        Assert.True(WorkOrderRules.AcceptsExecution((await ReadAsync(c, w.RecId)).Status));
        await using var r = c.Db.NewApp();
        var log = await r.WorkOrderStatusChanges.AsNoTracking().OrderBy(h => h.RecId).Select(h => h.Action + ":" + h.FromStatus + ">" + h.ToStatus).ToListAsync();
        Assert.Equal(new[] { "Create:>Draft", "Release:Draft>Released" }, log);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Sources_and_references_must_belong_to_the_same_company_and_project(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ConfirmedOrderAsync(c, "SO-W1");
        var (orderProject, line) = order;

        Assert.True((await Create(c, Draft(c, orderProject, line))).Success);          // źródło sprzedażowe tego projektu
        var otherProject = await Create(c, Draft(c, c.F.Proj1, line));                 // projekt inny niż projekt zamówienia
        Assert.Contains("innego projektu", otherProject.Errors.Single());
        var foreignProject = await db.AddProjectAsync("DEV2", "W-DEV2", c.F.Cust2);
        Assert.Contains("Projekt nie istnieje w tej spółce.", (await Create(c, Draft(c, foreignProject))).Errors);
        Assert.Contains("Pozycja sprzedaży nie istnieje w tej spółce.", (await Create(c, Draft(c, orderProject, line), company: "DEV2")).Errors);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c, orderProject, 999999))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c) with { ResponsibleEmployeeId = 999999 })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c, name: " "))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c, scope: ""))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c) with { PlannedEnd = Today.AddDays(-1) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c, hours: -1m))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c, hours: 1.005m))).Outcome);

        await using (var app = c.Db.NewApp())
        {
            (await app.ProjTables.SingleAsync(p => p.RecId == c.F.Proj1)).IsActive = false;
            await app.SaveChangesAsync();
        }
        Assert.Contains("Projekt jest nieaktywny.", (await Create(c, Draft(c))).Errors);
        await using var r = c.Db.NewApp();
        Assert.Equal(1, await r.WorkOrders.CountAsync());
    }

    private static async Task<(long Project, long Line)> ConfirmedOrderAsync(Ctx c, string number)
    {
        var id = await OrderAsync(c, number);
        await using (var app = c.Db.NewApp())
            Assert.Equal(ConfirmOutcome.Confirmed, (await Service(app).ConfirmAsync(Cmd(c, id, await VersionAsync(c, id)))).Outcome);
        await using var read = c.Db.NewApp();
        var project = (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == id)).ProjId!.Value;
        var line = await read.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == id).OrderBy(l => l.LineNumber).Select(l => l.RecId).FirstAsync();
        return (project, line);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task State_machine_requires_reasons_and_blocks_execution_when_held(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var id = (await Create(c, Draft(c))).WorkOrderId!.Value;

        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(c, id, WorkOrderAction.Hold, "x")).Outcome);    // z roboczego nie wstrzymamy
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(c, id, WorkOrderAction.Close)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(c, id, WorkOrderAction.Resume)).Outcome);
        Assert.True((await Do(c, id, WorkOrderAction.Release)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(c, id, WorkOrderAction.Release)).Outcome);       // nie dwa razy

        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(c, id, WorkOrderAction.Hold, "  ")).Outcome);    // powód wymagany
        Assert.True((await Do(c, id, WorkOrderAction.Hold, "brak materiału")).Success);
        var held = await ReadAsync(c, id);
        Assert.Equal((WorkOrderStatuses.OnHold, "brak materiału"), (held.Status, held.StatusReason));
        Assert.False(WorkOrderRules.AcceptsExecution(held.Status));                                      // wstrzymanie blokuje wykonanie
        Assert.True((await Do(c, id, WorkOrderAction.Resume)).Success);
        Assert.True(WorkOrderRules.AcceptsExecution((await ReadAsync(c, id)).Status));

        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(c, id, WorkOrderAction.Cancel)).Outcome);        // powód wymagany
        Assert.True((await Do(c, id, WorkOrderAction.Cancel, "zadanie zbędne")).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(c, id, WorkOrderAction.Release)).Outcome);       // stan końcowy
        Assert.Equal(WorkOrderOutcome.NotFound, (await Do(c, id, WorkOrderAction.Release, company: "DEV2")).Outcome);

        // Edycja treści tylko w stanie roboczym.
        await using var app = c.Db.NewApp();
        var upd = await new WorkOrderService(app, new NumberSequenceService(app)).UpdateAsync(new UpdateWorkOrderCommand("DEV1", id, (await ReadAsync(c, id)).Version, Draft(c, name: "Zmiana"), c.Employee, "mgr"));
        Assert.Equal(WorkOrderOutcome.Invalid, upd.Outcome);
        await using var r = c.Db.NewApp();
        Assert.Equal(new[] { "Create", "Release", "Hold", "Resume", "Cancel" }, await r.WorkOrderStatusChanges.AsNoTracking().OrderBy(h => h.RecId).Select(h => h.Action).ToListAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Draft_can_be_edited_with_version_check_and_closing_respects_open_cards(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var id = (await Create(c, Draft(c))).WorkOrderId!.Value;
        var v = (await ReadAsync(c, id)).Version;

        async Task<WorkOrderResult> Edit(uint version, string name)
        {
            await using var app = c.Db.NewApp();
            return await new WorkOrderService(app, new NumberSequenceService(app)).UpdateAsync(new UpdateWorkOrderCommand("DEV1", id, version, Draft(c, name: name), c.Employee, "mgr"));
        }
        Assert.True((await Edit(v, "Nowa nazwa")).Success);
        Assert.Equal("Nowa nazwa", (await ReadAsync(c, id)).Name);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Edit(v, "Stara wersja")).Outcome);                  // przestarzały token
        Assert.Equal(WorkOrderOutcome.Conflict, (await Do(c, id, WorkOrderAction.Release, version: v)).Outcome);
        Assert.Equal("Nowa nazwa", (await ReadAsync(c, id)).Name);

        Assert.True((await Do(c, id, WorkOrderAction.Release)).Success);
        var blocked = await Do(c, id, WorkOrderAction.Close, cards: new OpenCards(2));
        Assert.Equal(WorkOrderOutcome.Invalid, blocked.Outcome);
        Assert.Contains("2 niezaakceptowanych", blocked.Errors.Single());
        Assert.Equal(WorkOrderStatuses.Released, (await ReadAsync(c, id)).Status);
        Assert.True((await Do(c, id, WorkOrderAction.Close, cards: new OpenCards(0))).Success);
        Assert.Equal(WorkOrderStatuses.Closed, (await ReadAsync(c, id)).Status);
    }

    private sealed class OpenCards(int count) : IWorkCardReader
    {
        public Task<int> UnresolvedCardCountAsync(long workOrderId, CancellationToken ct = default) => Task.FromResult(count);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_requests_stay_consistent(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);

        var key = Guid.NewGuid();
        var same = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Create(c, Draft(c), key)));
        Assert.All(same, r => Assert.True(r.Success, string.Join(";", r.Errors)));
        Assert.Single(same.Select(r => r.WorkOrderId).Distinct());
        var many = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Create(c, Draft(c))));
        Assert.All(many, r => Assert.True(r.Success, string.Join(";", r.Errors)));
        Assert.Equal(4, many.Select(r => r.WorkOrderNo).Distinct().Count());

        // Dwa równoległe zwolnienia tej samej wersji: dokładnie jedno skutkuje, drugie dostaje konflikt albo odmowę stanu.
        var id = many[0].WorkOrderId!.Value;
        var v = (await ReadAsync(c, id)).Version;
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Do(c, id, WorkOrderAction.Release, version: v)));
        Assert.Equal(1, results.Count(r => r.Success));
        await using var r = c.Db.NewApp();
        Assert.Equal(1, await r.WorkOrderStatusChanges.CountAsync(h => h.WorkOrderRecId == id && h.Action == "Release"));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Missing_number_sequence_and_database_constraints(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db); // bez numeracji WRK
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(c, Draft(c))).Outcome);
        await using (var none = c.Db.NewApp())
            Assert.Equal(0, await none.WorkOrders.CountAsync());

        await using (var app = c.Db.NewApp())
        {
            app.NumberSequences.Add(new NumberSequence { Code = "WRK", DataAreaId = "DEV1", Format = "ZP-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow });
            await app.SaveChangesAsync();
        }
        async Task<string> Insert(Action<WorkOrder> adjust)
        {
            await using var app = c.Db.NewApp();
            var w = new WorkOrder
            {
                DataAreaId = "DEV1", WorkOrderNo = "X-" + Guid.NewGuid().ToString("N")[..6], RequestKey = Guid.NewGuid(), ProjectRecId = c.F.Proj1, Name = "n", Scope = "s",
                ResponsibleEmployeeId = c.Employee, PlannedStart = Today, PlannedEnd = Today, Status = "Draft", CreatedDateTime = DateTime.UtcNow, CreatedByEmployeeId = c.Employee, CreatedByAccount = "x"
            };
            adjust(w);
            app.WorkOrders.Add(w);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ex.InnerException!.Message;
        }
        Assert.Contains("CK_WorkOrder_Status", await Insert(w => w.Status = "Done"));
        Assert.Contains("CK_WorkOrder_Dates", await Insert(w => w.PlannedEnd = Today.AddDays(-1)));
        Assert.Contains("CK_WorkOrder_Reason", await Insert(w => w.Status = "OnHold"));
        Assert.Contains("CK_WorkOrder_Text", await Insert(w => w.Scope = " "));
        Assert.Contains("FK_WorkOrder_Project", await Insert(w => w.DataAreaId = "DEV2")); // projekt z innej spółki
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_requires_separate_rights_for_maintaining_and_releasing(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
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
            s.AddDbContext<TContext>(x => x.UseNpgsql(db.ConnectionString, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
        }
        using var factory = new AppFactory(configure: s => { Npgsql<AuthDbContext>(s, "auth"); Npgsql<AppDbContext>(s, "erp"); });
        var account = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        long dev1;
        await using (var read = db.NewApp())
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(account, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);
        var token = FormToken(await client.GetStringAsync("/Company/Select"));

        Dictionary<string, string> Form(string name) => new()
        {
            ["__RequestVerificationToken"] = token, ["RequestKey"] = Guid.NewGuid().ToString(), ["ProjectId"] = c.F.Proj1.ToString(), ["Name"] = name, ["Scope"] = "Zakres",
            ["ResponsibleEmployeeId"] = c.Employee.ToString(), ["PlannedStart"] = Today.ToString("yyyy-MM-dd"), ["PlannedEnd"] = Today.AddDays(3).ToString("yyyy-MM-dd")
        };
        Task<HttpResponseMessage> Post(string path, Dictionary<string, string> f) => client.PostAsync(path + "?company=DEV1", new FormUrlEncodedContent(f));

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/WorkOrders/Create?company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/WorkOrders/Create", Form("Zadanie"))).StatusCode);

        async Task Grant(string right)
        {
            using var scope = factory.Services.CreateScope();
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>().GrantAsync(dev1, account, right, "adm", null));
        }
        await Grant(OperationRights.ProjectMaintain);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/WorkOrders/Create", Form(""))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/WorkOrders/Create", Form("Zadanie HTTP"))).StatusCode);
        long id;
        await using (var read = db.NewApp())
            id = (await read.WorkOrders.AsNoTracking().SingleAsync()).RecId;
        var v = (await ReadAsync(c, id)).Version;

        // Zwolnienie to osobne prawo.
        Dictionary<string, string> Release() => new() { ["__RequestVerificationToken"] = token, ["id"] = id.ToString(), ["version"] = v.ToString(), ["action"] = "Release" };
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/WorkOrders/Transition", Release())).StatusCode);
        Assert.Equal(WorkOrderStatuses.Draft, (await ReadAsync(c, id)).Status);
        await Grant(OperationRights.WorkOrderRelease);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/WorkOrders/Transition", Release())).StatusCode);
        Assert.Equal(WorkOrderStatuses.Released, (await ReadAsync(c, id)).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await Post("/WorkOrders/Transition", Release())).StatusCode); // przestarzała wersja

        var details = WebUtility.HtmlDecode(await client.GetStringAsync($"/WorkOrders/Details/{id}?company=DEV1"));
        Assert.Contains("ZP-0001", details);
        Assert.Contains("Released", details);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/WorkOrders/Details/{id}?company=DEV2")).StatusCode);
    }
}
