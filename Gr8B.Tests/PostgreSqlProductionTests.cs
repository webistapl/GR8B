using System.Net;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using static Gr8B.Tests.HttpHelpers;
using static Gr8B.Tests.PostgreSqlPurchaseOrderTests;
using static Gr8B.Tests.PostgreSqlWorkOrderTests;

namespace Gr8B.Tests;

/// <summary>US-024 / TSK-047, TSK-048: planowanie produkcji wyrobu w projekcie.</summary>
public partial class PostgreSqlProductionTests
{
    private const string Pwd = "Tests-Passw0rd!";

    internal sealed record Prod(Setup S, long Comp1, long Comp2);

    private static async Task<long> CloneItemAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, long source, string code, string company = "DEV1")
    {
        await using var app = db.NewApp();
        var item = await app.InventTables.AsNoTracking().SingleAsync(i => i.RecId == source);
        item.RecId = 0; item.DataAreaId = company; item.ItemId = code; item.ItemName = code;
        app.InventTables.Add(item);
        await app.SaveChangesAsync();
        return item.RecId;
    }

    internal static async Task<Prod> SetupProdAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var s = await SetupAsync2(db);
        await using (var app = db.NewApp())
        {
            app.NumberSequences.Add(new NumberSequence { Code = "PRD", DataAreaId = "DEV1", Format = "PR-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow });
            await app.SaveChangesAsync();
        }
        return new Prod(s, await CloneItemAsync(db, s.C.Item, "KOMP-1"), await CloneItemAsync(db, s.C.Item, "KOMP-2"));
    }

    private static readonly TemplateOperationInput[] Ops = { new(10, "Cięcie", 2m), new(20, "Montaż", 4m) };

    private static async Task<ProductionResult> Template(Prod p, long? item = null, decimal baseQty = 1m, TemplateOperationInput[]? ops = null, TemplateComponentInput[]? comps = null)
    {
        await using var app = p.S.C.Db.NewApp();
        return await new ProductionService(app, new NumberSequenceService(app)).SaveTemplateAsync(new SaveTemplateCommand("DEV1", item ?? p.S.C.Item, "Wzorzec", baseQty,
            ops ?? Ops, comps ?? new[] { new TemplateComponentInput(p.Comp1, 3m), new TemplateComponentInput(p.Comp2, 0.5m) }, "planista"));
    }

    private static async Task<ProductionResult> Create(Prod p, decimal qty = 2m, long? source = null, long? template = null, Guid? key = null, string company = "DEV1",
        long? project = null, TemplateOperationInput[]? ops = null, TemplateComponentInput[]? comps = null, long? item = null, DateOnly? end = null, string account = "planista")
    {
        await using var app = p.S.C.Db.NewApp();
        return await new ProductionService(app, new NumberSequenceService(app)).CreateAsync(new CreateProductionCommand(company, key ?? Guid.NewGuid(), project ?? p.S.Project, item ?? p.S.C.Item, qty, source, template,
            Today, end ?? Today.AddDays(7), p.S.C.Employee, ops ?? Array.Empty<TemplateOperationInput>(), comps ?? Array.Empty<TemplateComponentInput>(), p.S.C.Employee, account));
    }

    private static async Task<uint> VersionOf(Prod p, long id)
    {
        await using var app = p.S.C.Db.NewApp();
        return (await app.ProductionOrders.AsNoTracking().SingleAsync(o => o.RecId == id)).Version;
    }

    private static async Task<ProductionResult> Do(Prod p, long id, ProductionAction action, string? reason = null, string company = "DEV1", uint? version = null, IProductionProgressReader? reader = null)
    {
        await using var app = p.S.C.Db.NewApp();
        var v = version ?? await VersionOf(p, id);
        return await new ProductionService(app, new NumberSequenceService(app), reader).TransitionAsync(action, new ProductionActionCommand(company, id, v, reason, p.S.C.Employee, "planista"));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_foreign_items_for_production_headers_and_components(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var foreign = await CloneItemAsync(db, p.S.C.Item, "DEV2-DB", "DEV2");
        Assert.Equal(WorkOrderOutcome.Invalid, (await Template(p, item: foreign)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Template(p, comps: new[] { new TemplateComponentInput(foreign, 1m) })).Outcome);
        var template = (await Template(p)).Id!.Value;
        var order = (await Create(p, template: template)).Id!.Value;

        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        foreach (var (table, key, id) in new[]
        {
            ("ProductionTemplate", "RecId", template), ("ProductionTemplateComponent", "TemplateRecId", template),
            ("ProductionOrder", "RecId", order), ("ProductionOrderComponent", "ProductionOrderRecId", order)
        })
        {
            await using var cmd = new NpgsqlCommand(
                $"""UPDATE erp."{table}" SET "ItemId" = @item WHERE "{key}" = @id""", sql);
            cmd.Parameters.AddWithValue("item", foreign);
            cmd.Parameters.AddWithValue("id", id);
            var ex = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, $"FK_{table}_ItemCompany"), (ex.SqlState, ex.ConstraintName));
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_has_explicit_relations_and_a_scaled_plan_copied_from_the_template(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var tpl = await Template(p, baseQty: 1m);
        Assert.True(tpl.Success, string.Join(";", tpl.Errors));
        var result = await Create(p, qty: 2m, source: p.S.SourceLine, template: tpl.Id);
        Assert.True(result.Success, string.Join(";", result.Errors));
        Assert.Equal("PR-0001", result.Number);

        await using var r = db.NewApp();
        var o = await r.ProductionOrders.AsNoTracking().Include(x => x.Operations).Include(x => x.Components).SingleAsync();
        Assert.Equal(("DEV1", p.S.Project, p.S.SourceLine, p.S.C.Item, p.S.C.Unit, 2m, tpl.Id, ProductionStatuses.Created),
            (o.DataAreaId, o.ProjectRecId, o.SalesOrderLineRecId, o.ItemId, o.UnitId, o.Qty, o.TemplateRecId, o.Status));
        Assert.Equal(new[] { 4m, 8m }, o.Operations.OrderBy(x => x.OperationNo).Select(x => x.PlannedHours));        // godziny × 2 szt.
        Assert.Equal(new[] { 6m, 1m }, o.Components.OrderBy(x => x.LineNo).Select(x => x.QtyRequired));            // 3×2, 0,5×2
        Assert.All(o.Components, c => Assert.Equal(p.S.C.Unit, c.UnitId));                                         // jednostka z kartoteki
        Assert.Equal(1, await r.ProductionOrderStatusChanges.CountAsync());
        Assert.Equal((0, 0), (await r.SalesFulfillments.CountAsync(), await r.SettlementDrafts.CountAsync()));    // zlecenie nie jest wykonaniem sprzedaży
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Later_template_changes_do_not_alter_the_historical_plan(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var v1 = await Template(p);
        var order = (await Create(p, qty: 1m, template: v1.Id)).Id!.Value;

        // nowa wersja wzorca oraz bezpośrednia zmiana wierszy wersji 1 nie zmieniają planu zlecenia
        var v2 = await Template(p, ops: new[] { new TemplateOperationInput(10, "Inne", 99m) }, comps: new[] { new TemplateComponentInput(p.Comp1, 50m) });
        Assert.True(v2.Success);
        await using (var app = db.NewApp())
        {
            foreach (var c in await app.ProductionTemplateComponents.Where(c => c.TemplateRecId == v1.Id).ToListAsync()) c.Qty = 77m;
            foreach (var o in await app.ProductionTemplateOperations.Where(o => o.TemplateRecId == v1.Id).ToListAsync()) o.PlannedHours = 55m;
            await app.SaveChangesAsync();
        }
        await using var r = db.NewApp();
        Assert.Equal(new[] { 3m, 0.5m }, await r.ProductionOrderComponents.Where(c => c.ProductionOrderRecId == order).OrderBy(c => c.LineNo).Select(c => c.QtyRequired).ToListAsync());
        Assert.Equal(new[] { 2m, 4m }, await r.ProductionOrderOperations.Where(o => o.ProductionOrderRecId == order).OrderBy(o => o.OperationNo).Select(o => o.PlannedHours).ToListAsync());
        var templates = await r.ProductionTemplates.AsNoTracking().OrderBy(t => t.VersionNo).ToListAsync();
        Assert.Equal(new[] { (1, false), (2, true) }, templates.Select(t => (t.VersionNo, t.IsActive)));          // wersje przechowywane, aktualna aktywna
        // zlecenie z nowej wersji bierze nową treść
        var order2 = (await Create(p, qty: 2m, template: v2.Id)).Id!.Value;
        Assert.Equal(100m, await r.ProductionOrderComponents.Where(c => c.ProductionOrderRecId == order2).SumAsync(c => c.QtyRequired));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Components_use_plan_quantities_while_the_product_is_limited_by_the_sales_demand(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var tpl = await Template(p);                                                  // 3 i 0,5 komponentu na 1 wyrób
        var first = await Create(p, qty: 1m, source: p.S.SourceLine, template: tpl.Id);
        var second = await Create(p, qty: 1m, source: p.S.SourceLine, template: tpl.Id);   // razem 2 z 2 sprzedanych
        Assert.True(first.Success && second.Success);
        var over = await Create(p, qty: 1m, source: p.S.SourceLine, template: tpl.Id);
        Assert.Equal(WorkOrderOutcome.Invalid, over.Outcome);
        Assert.Contains("PR-0001", over.Errors.Single());                             // lista dotychczasowych przypisań
        Assert.Contains("przekroczenie", over.Errors.Single());

        await using var app = db.NewApp();
        var demand = await new ProductionService(app, new NumberSequenceService(app)).ComponentDemandAsync("DEV1", p.S.Project);
        Assert.Equal(new[] { ("KOMP-1", 6m), ("KOMP-2", 1m) }, demand.Select(d => (d.ItemCode, d.Required)));     // 6 > 2 sprzedanych: brak limitu 1:1
        Assert.Empty(await new ProductionService(app, new NumberSequenceService(app)).ComponentDemandAsync("DEV2", p.S.Project));

        // anulowanie zwalnia zapotrzebowanie i zdejmuje komponenty z zapotrzebowania
        Assert.True((await Do(p, second.Id!.Value, ProductionAction.Cancel, "zbędne")).Success);
        Assert.True((await Create(p, qty: 1m, source: p.S.SourceLine, template: tpl.Id)).Success);
        // równoległe zlecenia nie przekroczą zapotrzebowania
        var (_, other) = await ConfirmedOrderAsync(p.S.C, "SO-P9");
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Create(p, qty: 1m, source: other, template: tpl.Id, project: null)));
        Assert.True(results.Count(x => x.Outcome == WorkOrderOutcome.Ok) <= 2);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Invalid_relations_company_and_double_plan_sources_are_rejected_atomically(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var tpl = await Template(p);
        var foreignProject = await db.AddProjectAsync("DEV2", "P-DEV2", p.S.C.F.Cust2);
        var (_, otherLine) = await ConfirmedOrderAsync(p.S.C, "SO-P2");
        var otherItem = await CloneItemAsync(db, p.S.C.Item, "INNY");

        Assert.Contains("Projekt nie istnieje w tej spółce.", (await Create(p, project: foreignProject)).Errors);
        Assert.Contains("Projekt nie istnieje w tej spółce.", (await Create(p, company: "DEV2")).Errors);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(p, qty: 0m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(p, end: Today.AddDays(-1))).Outcome);
        Assert.Contains("innego projektu", (await Create(p, source: otherLine, template: tpl.Id)).Errors.Single());
        Assert.Contains("innego wyrobu", (await Create(p, source: p.S.SourceLine, item: otherItem, ops: Ops)).Errors.Single());
        Assert.Contains("Wzorzec dotyczy innego wyrobu.", (await Create(p, item: otherItem, template: tpl.Id)).Errors);
        Assert.Contains("Wzorzec nie istnieje w tej spółce.", (await Create(p, template: tpl.Id + 999)).Errors);
        Assert.Contains("nie jedno i drugie", (await Create(p, template: tpl.Id, ops: Ops)).Errors.Single());
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(p, ops: new[] { new TemplateOperationInput(10, "A", 1m), new TemplateOperationInput(10, "B", 1m) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Create(p, ops: Ops, comps: new[] { new TemplateComponentInput(999999, 1m) })).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Template(p, ops: Array.Empty<TemplateOperationInput>())).Outcome);
        await using var r = db.NewApp();
        Assert.Equal(0, await r.ProductionOrders.CountAsync());
        Assert.Equal(1, await r.ProductionTemplates.CountAsync());

        // plan ręczny (bez wzorca) i idempotencja
        var key = Guid.NewGuid();
        var manual = await Create(p, key: key, ops: Ops, comps: new[] { new TemplateComponentInput(p.Comp1, 4m) });
        Assert.True(manual.Success, string.Join(";", manual.Errors));
        var components = new[] { new TemplateComponentInput(p.Comp1, 4m) };
        Assert.Equal(WorkOrderOutcome.Repeated, (await Create(p, key: key, ops: Ops, comps: components)).Outcome);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Create(p, key: key, ops: Ops)).Outcome);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Create(p, key: key, ops: Ops, comps: components, qty: 9m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Create(p, key: key, ops: Ops, comps: components, account: "inny-planista")).Outcome);
        Assert.Equal(1, await r.ProductionOrders.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Only_a_released_order_of_the_same_company_accepts_execution(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var order = (await Create(p, ops: Ops)).Id!.Value;
        async Task<ProductionResult> Guard(string company = "DEV1")
        {
            await using var app = db.NewApp();
            return await new ProductionService(app, new NumberSequenceService(app)).EnsureAcceptsExecutionAsync(company, order);
        }
        Assert.Equal(WorkOrderOutcome.Invalid, (await Guard()).Outcome);                       // utworzone
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(p, order, ProductionAction.Release)).Outcome);   // nie można pominąć planowania
        Assert.True((await Do(p, order, ProductionAction.Plan)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Guard()).Outcome);                       // zaplanowane
        Assert.True((await Do(p, order, ProductionAction.Release)).Success);
        Assert.Equal(WorkOrderOutcome.Ok, (await Guard()).Outcome);                            // zwolnione
        Assert.Equal(WorkOrderOutcome.NotFound, (await Guard("DEV2")).Outcome);                // obca spółka
        Assert.Equal(WorkOrderOutcome.NotFound, (await Do(p, order, ProductionAction.Cancel, "x", "DEV2")).Outcome);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Do(p, order, ProductionAction.Cancel, "x", version: 1)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(p, order, ProductionAction.Cancel, " ")).Outcome);   // powód obowiązkowy
        Assert.True((await Do(p, order, ProductionAction.Cancel, "rezygnacja")).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Guard()).Outcome);                       // anulowane
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(p, order, ProductionAction.Release)).Outcome);

        // zlecenie bez operacji nie przejdzie do planu; wykonane nie da się anulować
        var empty = (await Create(p, ops: Array.Empty<TemplateOperationInput>())).Id;
        Assert.NotNull(empty);
        Assert.Contains("co najmniej jednej operacji", (await Do(p, empty!.Value, ProductionAction.Plan)).Errors.Single());
        var running = (await Create(p, ops: Ops)).Id!.Value;
        Assert.Contains("zgłoszone wykonanie", (await Do(p, running, ProductionAction.Cancel, "x", reader: new BusyReader())).Errors.Single());
        await using var r = db.NewApp();
        Assert.Equal(new[] { "Create", "Plan", "Release", "Cancel" }, await r.ProductionOrderStatusChanges.Where(c => c.ProductionOrderRecId == order).OrderBy(c => c.RecId).Select(c => c.Action).ToListAsync());
    }

    private sealed class BusyReader : IProductionProgressReader
    {
        public Task<bool> HasExecutionAsync(long productionOrderId, CancellationToken ct = default) => Task.FromResult(true);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_constraints_back_the_production_rules(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var tpl = await Template(p);
        var order = (await Create(p, qty: 1m, source: p.S.SourceLine, template: tpl.Id)).Id!.Value;
        async Task<string> Sql(string sql)
        {
            await using var c = new NpgsqlConnection(db.ConnectionString);
            await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, c);
            try { await cmd.ExecuteNonQueryAsync(); return "ok"; }
            catch (PostgresException ex) { return ex.ConstraintName ?? ex.MessageText; }
        }
        Assert.Equal("CK_ProductionOrder_Qty", await Sql($"UPDATE erp.\"ProductionOrder\" SET \"Qty\" = 0 WHERE \"RecId\" = {order}"));
        Assert.Equal("CK_ProductionOrder_Status", await Sql($"UPDATE erp.\"ProductionOrder\" SET \"Status\" = 'Bogus' WHERE \"RecId\" = {order}"));
        Assert.Equal("CK_ProductionOrder_Reason", await Sql($"UPDATE erp.\"ProductionOrder\" SET \"Status\" = 'Cancelled' WHERE \"RecId\" = {order}"));
        Assert.Equal("FK_ProductionOrder_SalesOrderLine", await Sql($"UPDATE erp.\"ProductionOrder\" SET \"SalesOrderLineRecId\" = 999999 WHERE \"RecId\" = {order}"));
        var foreignCustomer = await db.AddCustomerAsync("DEV2", "PROD-FOREIGN");
        var foreignProject = await db.AddProjectAsync("DEV2", "PROD-FOREIGN", foreignCustomer);
        Assert.Equal("FK_ProductionOrder_Project", await Sql($"UPDATE erp.\"ProductionOrder\" SET \"ProjectRecId\" = {foreignProject} WHERE \"RecId\" = {order}"));
        Assert.Equal("CK_ProductionOrder_DataAreaIdImmutable", await Sql($"UPDATE erp.\"ProductionOrder\" SET \"DataAreaId\" = 'DEV2' WHERE \"RecId\" = {order}"));
        Assert.Equal("CK_ProductionOrderComponent_Qty", await Sql($"UPDATE erp.\"ProductionOrderComponent\" SET \"QtyRequired\" = 0 WHERE \"ProductionOrderRecId\" = {order}"));
        Assert.Equal("UQ_ProductionOrderOperation_Order_No", await Sql($"INSERT INTO erp.\"ProductionOrderOperation\" (\"ProductionOrderRecId\",\"OperationNo\",\"Name\",\"PlannedHours\") VALUES ({order},10,'x',1)"));
        Assert.Equal("CK_ProductionTemplate_BaseQty", await Sql($"UPDATE erp.\"ProductionTemplate\" SET \"BaseQty\" = 0 WHERE \"RecId\" = {tpl.Id}"));
        Assert.Equal("CK_ProductionOrderStatusChange_Reason", await Sql($"INSERT INTO erp.\"ProductionOrderStatusChange\" (\"ProductionOrderRecId\",\"Action\",\"ToStatus\",\"ChangedDateTime\",\"ChangedByEmployeeId\",\"ChangedByAccount\") VALUES ({order},'Cancel','Cancelled',now(),1,'x')"));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_plan_and_release_have_separate_rights_and_stay_in_the_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var c = p.S.C;
        var order = (await Create(p, ops: Ops)).Id!.Value;
        string email;
        await using (var read = db.NewApp())
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == c.Employee)).Email!;
        var user = email.Split('@')[0];
        void Npgsql<TContext>(IServiceCollection sv, string schema) where TContext : DbContext
        {
            sv.RemoveAll<DbContextOptions<TContext>>();
            foreach (var d in sv.Where(d => d.ServiceType.IsGenericType && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                         && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
                sv.Remove(d);
            sv.AddDbContext<TContext>(x => x.UseNpgsql(db.ConnectionString, o => o.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
        }
        using var factory = new AppFactory(configure: sv => { Npgsql<AuthDbContext>(sv, "auth"); Npgsql<AppDbContext>(sv, "erp"); });
        var account = await factory.SeedUserAsync(user, Pwd, "Produkcja");
        long dev1;
        await using (var read = db.NewApp())
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(account, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);
        var token = FormToken(await client.GetStringAsync("/Company/Select"));
        async Task Grant(string right)
        {
            using var scope = factory.Services.CreateScope();
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>().GrantAsync(dev1, account, right, "adm", null));
        }
        Task<HttpResponseMessage> Post(string path, Dictionary<string, string> f) => client.PostAsync(path + "?company=DEV1", new FormUrlEncodedContent(f));
        async Task<Dictionary<string, string>> Act(string reason = "") => new()
        {
            ["__RequestVerificationToken"] = token, ["id"] = order.ToString(), ["version"] = (await VersionOf(p, order)).ToString(), ["reason"] = reason
        };

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/ProductionOrders/Create?company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/ProductionOrders/Plan", await Act())).StatusCode);
        await Grant(OperationRights.ProductionPlan);
        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["RequestKey"] = Guid.NewGuid().ToString(),
            ["ProjectId"] = p.S.Project.ToString(), ["ItemId"] = c.Item.ToString(), ["Qty"] = "2",
            ["PlannedStart"] = Today.ToString("yyyy-MM-dd"), ["PlannedEnd"] = Today.AddDays(1).ToString("yyyy-MM-dd"),
            ["ResponsibleEmployeeId"] = c.Employee.ToString(),
            ["Operations[0].OperationNo"] = "10", ["Operations[0].Name"] = "Plan", ["Operations[0].PlannedHours"] = "1"
        };
        var foreignItem = await CloneItemAsync(db, c.Item, "DEV2-PROD", "DEV2");
        Assert.DoesNotContain("DEV2-PROD", await client.GetStringAsync("/ProductionOrders/Create?company=DEV1"));
        form["ItemId"] = foreignItem.ToString();
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/ProductionOrders/Create", form)).StatusCode);
        form["ItemId"] = c.Item.ToString();
        form["Components[0].ItemId"] = foreignItem.ToString();
        form["Components[0].Qty"] = "1";
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/ProductionOrders/Create", form)).StatusCode);
        form.Remove("Components[0].ItemId");
        form.Remove("Components[0].Qty");
        var created = await Post("/ProductionOrders/Create", form);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.Equal(created.Headers.Location, (await Post("/ProductionOrders/Create", form)).Headers.Location);
        form["Qty"] = "9";
        Assert.Equal(HttpStatusCode.Conflict, (await Post("/ProductionOrders/Create", form)).StatusCode);

        var otherEmployee = await db.AddEmployeeAsync();
        string otherUser;
        await using (var read = db.NewApp())
            otherUser = (await read.Employees.SingleAsync(e => e.RecId == otherEmployee)).Email!.Split('@')[0];
        var otherAccount = await factory.SeedUserAsync(otherUser, Pwd, "Produkcja");
        await factory.SetMembershipAsync(otherAccount, dev1, true);
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, otherAccount, OperationRights.ProductionPlan, "adm", null));
        var otherClient = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(otherClient, otherUser, Pwd)).StatusCode);
        form["Qty"] = "2";
        form["__RequestVerificationToken"] = FormToken(await otherClient.GetStringAsync("/Company/Select"));
        Assert.Equal(HttpStatusCode.Conflict, (await otherClient.PostAsync("/ProductionOrders/Create?company=DEV1", new FormUrlEncodedContent(form))).StatusCode);

        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/Plan", await Act())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/ProductionOrders/Release", await Act())).StatusCode);   // zwolnienie to osobne prawo
        await Grant(OperationRights.ProductionRelease);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/Release", await Act())).StatusCode);
        var details = WebUtility.HtmlDecode(await client.GetStringAsync($"/ProductionOrders/Details/{order}?company=DEV1"));
        Assert.Contains("PR-0001", details);
        Assert.Contains("Zwolnione", details);
        Assert.Contains("Cięcie", details);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/ProductionOrders/Details/{order}?company=DEV2")).StatusCode);
    }
}
