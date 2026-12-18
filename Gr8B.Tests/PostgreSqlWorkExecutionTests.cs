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
using static Gr8B.Tests.PostgreSqlWorkOrderTests;

namespace Gr8B.Tests;

/// <summary>US-027 / OP-11: karty wykonania pracy — cykl, akceptacja, odwrócenie, agregacja godzin raz i brak fałszywej sprzedaży.</summary>
public class PostgreSqlWorkExecutionTests
{
    private const string Pwd = "Tests-Passw0rd!";

    private static async Task<long> ReleasedOrderAsync(Ctx c)
    {
        var id = (await Create(c, Draft(c))).WorkOrderId!.Value;
        Assert.True((await Do(c, id, WorkOrderAction.Release)).Success);
        return id;
    }

    private static WorkCardDraft Card(Ctx c, decimal hours = 2m, string? result = "Zamontowano", decimal? qty = null, string? unit = null, long? executor = null)
        => new(executor ?? c.Employee, Today, hours, qty, unit, result, null);

    private static async Task<WorkCardResult> NewCard(Ctx c, long order, WorkCardDraft? data = null, Guid? key = null, string company = "DEV1", long? author = null)
    {
        await using var app = c.Db.NewApp();
        return await new WorkCardService(app).CreateAsync(new CreateWorkCardCommand(company, order, key ?? Guid.NewGuid(), data ?? Card(c), author ?? c.Employee, "wyk"));
    }

    private static async Task<WorkCardResult> Act(Ctx c, long card, WorkCardAction action, string? reason = null, uint? version = null, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        var v = version ?? (await app.WorkExecutionCards.AsNoTracking().SingleAsync(x => x.RecId == card)).Version;
        return await new WorkCardService(app).TransitionAsync(new WorkCardTransition(company, card, v, action, reason, c.Employee, "kier"));
    }

    private static async Task<long> ApprovedCardAsync(Ctx c, long order, decimal hours)
    {
        var id = (await NewCard(c, order, Card(c, hours))).CardId!.Value;
        Assert.True((await Act(c, id, WorkCardAction.Submit)).Success);
        Assert.True((await Act(c, id, WorkCardAction.Approve)).Success);
        return id;
    }

    private static async Task<WorkProgress> ProgressAsync(Ctx c, long order)
    {
        await using var app = c.Db.NewApp();
        return await new WorkCardReader(app).ProgressAsync(order);
    }

    private static async Task<WorkExecutionCard> ReadCardAsync(Ctx c, long id)
    {
        await using var app = c.Db.NewApp();
        return await app.WorkExecutionCards.AsNoTracking().SingleAsync(x => x.RecId == id);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Closing_checks_unresolved_cards_while_holding_the_work_order_lock(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var orderId = await ReleasedOrderAsync(c);
        await using var app = db.NewApp();
        var order = await app.WorkOrders.AsNoTracking().SingleAsync(w => w.RecId == orderId);
        var cards = new LockProbeReader(db, app);
        var service = new WorkOrderService(app, new NumberSequenceService(app), cards);
        var command = new WorkOrderTransition("DEV1", orderId, order.Version, (WorkOrderAction)99, null, c.Employee, "kier");
        Assert.Equal(WorkOrderOutcome.Invalid, (await service.TransitionAsync(command)).Outcome);

        var close = await service.TransitionAsync(command with { Action = WorkOrderAction.Close });
        Assert.True(close.Success);
        Assert.True(cards.LockVerified);
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, orderId)).Outcome);
        await using var verify = db.NewApp();
        Assert.Equal(WorkOrderStatuses.Closed, (await verify.WorkOrders.SingleAsync(w => w.RecId == orderId)).Status);
        Assert.False(await verify.WorkExecutionCards.AnyAsync(card => card.WorkOrderRecId == orderId));
    }

    private sealed class LockProbeReader(PostgreSqlCompanyKeysTests.TemporaryDb db, AppDbContext closingContext) : IWorkCardReader
    {
        public bool LockVerified { get; private set; }

        public async Task<int> UnresolvedCardCountAsync(long workOrderId, CancellationToken ct)
        {
            await using var concurrent = db.NewApp();
            var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
                concurrent.Database.ExecuteSqlInterpolatedAsync(
                    $"""SELECT 1 FROM erp."WorkOrder" WHERE "RecId" = {workOrderId} FOR UPDATE NOWAIT""", ct));
            Assert.Equal(Npgsql.PostgresErrorCodes.LockNotAvailable, error.SqlState);
            LockVerified = true;
            return await new WorkCardReader(closingContext).UnresolvedCardCountAsync(workOrderId, ct);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Two_approved_cards_of_a_standalone_task_count_once_and_create_no_sale(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ReleasedOrderAsync(c);

        await ApprovedCardAsync(c, order, 2m);
        await ApprovedCardAsync(c, order, 3m);
        var p = await ProgressAsync(c, order);
        Assert.Equal((5m, 2, 0), (p.ApprovedHours, p.ApprovedCards, p.UnresolvedCards)); // OP11-A

        // OP11-E: akceptacja karty nie tworzy wykonania sprzedaży ani dokumentu roboczego.
        await using var r = db.NewApp();
        Assert.Equal((0, 0, 0, 0), (await r.SalesFulfillments.CountAsync(), await r.SettlementDrafts.CountAsync(), await r.SalesInvoiceTables.CountAsync(), await r.SalesFulfillmentLines.CountAsync()));
        var cards = await r.WorkExecutionCards.AsNoTracking().OrderBy(x => x.CardNo).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, cards.Select(x => x.CardNo));
        Assert.Equal(new[] { "Submit", "Approve" }, await r.WorkExecutionReviews.AsNoTracking().Where(x => x.CardRecId == cards[0].RecId).OrderBy(x => x.RecId).Select(x => x.Action).ToListAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Executor_and_author_are_separate_and_submitted_cards_are_locked(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ReleasedOrderAsync(c);
        var worker = await db.AddEmployeeAsync();

        var id = (await NewCard(c, order, Card(c, 4m, qty: 2m, unit: "szt", executor: worker))).CardId!.Value;
        var card = await ReadCardAsync(c, id);
        Assert.Equal((worker, c.Employee, "wyk", 2m, "szt"), (card.ExecutorEmployeeId, card.CreatedByEmployeeId, card.CreatedByAccount, card.Qty, card.UnitCode));

        async Task<WorkCardResult> Edit(uint v, decimal hours)
        {
            await using var app = c.Db.NewApp();
            return await new WorkCardService(app).UpdateAsync(new UpdateWorkCardCommand("DEV1", id, v, Card(c, hours, executor: worker), c.Employee, "wyk"));
        }
        Assert.True((await Edit(card.Version, 5m)).Success);                                   // robocza: edycja dozwolona
        Assert.Equal(WorkOrderOutcome.Conflict, (await Edit(card.Version, 6m)).Outcome);        // przestarzała wersja
        Assert.True((await Act(c, id, WorkCardAction.Submit)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Edit((await ReadCardAsync(c, id)).Version, 7m)).Outcome); // przekazana: zablokowana
        Assert.Equal(5m, (await ReadCardAsync(c, id)).Hours);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(c, id, WorkCardAction.Submit)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(c, id, WorkCardAction.Reverse, "x")).Outcome); // niezaakceptowanej nie odwracamy
        Assert.Equal(WorkOrderOutcome.NotFound, (await Act(c, id, WorkCardAction.Approve, company: "DEV2")).Outcome);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Rejected_card_needs_a_reason_is_not_counted_and_can_be_corrected(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ReleasedOrderAsync(c);
        var id = (await NewCard(c, order, Card(c, 3m))).CardId!.Value;
        Assert.True((await Act(c, id, WorkCardAction.Submit)).Success);

        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(c, id, WorkCardAction.Reject, " ")).Outcome);
        Assert.True((await Act(c, id, WorkCardAction.Reject, "zły czas")).Success);
        var rejected = await ReadCardAsync(c, id);
        Assert.Equal((WorkExecutionStatuses.Rejected, "zły czas", 3m), (rejected.Status, rejected.StatusReason, rejected.Hours)); // czas nie zmieniony po cichu
        var p = await ProgressAsync(c, order);
        Assert.Equal((0m, 1), (p.ApprovedHours, p.UnresolvedCards));                                                              // OP11-C

        await using (var app = c.Db.NewApp())
            Assert.True((await new WorkCardService(app).UpdateAsync(new UpdateWorkCardCommand("DEV1", id, rejected.Version, Card(c, 2.5m), c.Employee, "wyk"))).Success);
        Assert.True((await Act(c, id, WorkCardAction.Submit)).Success);
        Assert.True((await Act(c, id, WorkCardAction.Approve)).Success);
        Assert.Equal(2.5m, (await ProgressAsync(c, order)).ApprovedHours);
        await using var r = db.NewApp();
        Assert.Equal(new[] { "Submit", "Reject", "Submit", "Approve" }, await r.WorkExecutionReviews.AsNoTracking().OrderBy(x => x.RecId).Select(x => x.Action).ToListAsync()); // historia zachowana
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Correcting_an_approved_card_keeps_the_original_and_counts_the_net(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ReleasedOrderAsync(c);
        var wrong = await ApprovedCardAsync(c, order, 5m);
        Assert.Equal(5m, (await ProgressAsync(c, order)).ApprovedHours);

        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(c, wrong, WorkCardAction.Reverse, " ")).Outcome); // powód wymagany
        Assert.True((await Act(c, wrong, WorkCardAction.Reverse, "pomyłka w godzinach")).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(c, wrong, WorkCardAction.Reverse, "jeszcze raz")).Outcome); // tylko raz
        Assert.Equal(0m, (await ProgressAsync(c, order)).ApprovedHours);
        await ApprovedCardAsync(c, order, 4m);                                                                     // nowy wpis
        var p = await ProgressAsync(c, order);
        Assert.Equal((4m, 1), (p.ApprovedHours, p.ApprovedCards));                                                 // OP11-D: netto

        await using var r = db.NewApp();
        var original = await r.WorkExecutionCards.AsNoTracking().SingleAsync(x => x.RecId == wrong);
        Assert.Equal((WorkExecutionStatuses.Approved, 5m), (original.Status, original.Hours)); // oryginał nie znika
        Assert.Equal("pomyłka w godzinach", (await r.WorkExecutionReversals.AsNoTracking().SingleAsync()).Reason);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Held_order_blocks_new_execution_and_closing_waits_for_cards(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var draftOrder = (await Create(c, Draft(c))).WorkOrderId!.Value;
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, draftOrder)).Outcome);        // zlecenie niezwolnione

        var order = await ReleasedOrderAsync(c);
        var card = (await NewCard(c, order, Card(c, 2m))).CardId!.Value;
        Assert.True((await Act(c, card, WorkCardAction.Submit)).Success);
        Assert.True((await Do(c, order, WorkOrderAction.Hold, "przerwa")).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order)).Outcome);             // wstrzymanie blokuje nowe wykonanie
        Assert.True((await Act(c, card, WorkCardAction.Approve)).Success);                     // ale decyzja o istniejącej karcie jest możliwa

        var second = await ReleasedOrderAsync(c);
        var open = (await NewCard(c, second)).CardId!.Value;
        await using (var app = c.Db.NewApp())
        {
            var close = await new WorkOrderService(app, new NumberSequenceService(app), new WorkCardReader(app))
                .TransitionAsync(new WorkOrderTransition("DEV1", second, (await app.WorkOrders.AsNoTracking().SingleAsync(w => w.RecId == second)).Version, WorkOrderAction.Close, null, c.Employee, "kier"));
            Assert.Equal(WorkOrderOutcome.Invalid, close.Outcome);
            Assert.Contains("1 niezaakceptowanych", close.Errors.Single());
        }
        Assert.True((await Act(c, open, WorkCardAction.Withdraw, "niepotrzebna")).Success);
        await using (var app = c.Db.NewApp())
        {
            var close = await new WorkOrderService(app, new NumberSequenceService(app), new WorkCardReader(app))
                .TransitionAsync(new WorkOrderTransition("DEV1", second, (await app.WorkOrders.AsNoTracking().SingleAsync(w => w.RecId == second)).Version, WorkOrderAction.Close, null, c.Employee, "kier"));
            Assert.True(close.Success, string.Join(";", close.Errors));
        }
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(c, open, WorkCardAction.Withdraw, "drugi raz")).Outcome);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Input_is_validated_and_requests_are_idempotent_and_parallel_safe(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ReleasedOrderAsync(c);

        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c, 0m))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c, 24.5m))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c, 1.005m))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c, result: " "))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c, qty: 2m))).Outcome);              // ilość bez jednostki
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c, unit: "szt"))).Outcome);          // jednostka bez ilości
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c, executor: 999999))).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await NewCard(c, order, Card(c) with { WorkDate = Today.AddDays(5) })).Outcome);
        Assert.Equal(WorkOrderOutcome.NotFound, (await NewCard(c, order, company: "DEV2")).Outcome);
        await using (var none = db.NewApp())
            Assert.Equal(0, await none.WorkExecutionCards.CountAsync());

        var key = Guid.NewGuid();
        var same = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => NewCard(c, order, key: key)));
        Assert.All(same, r => Assert.True(r.Success, string.Join(";", r.Errors)));
        Assert.Single(same.Select(r => r.CardId).Distinct());
        var many = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => NewCard(c, order)));
        Assert.All(many, r => Assert.True(r.Success, string.Join(";", r.Errors)));
        await using var r2 = db.NewApp();
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, await r2.WorkExecutionCards.AsNoTracking().OrderBy(x => x.CardNo).Select(x => x.CardNo).ToListAsync());

        // Dwie równoległe akceptacje tej samej wersji: jedna skutkuje, godziny liczone raz.
        var card = many[0].CardId!.Value;
        Assert.True((await Act(c, card, WorkCardAction.Submit)).Success);
        var v = (await ReadCardAsync(c, card)).Version;
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Act(c, card, WorkCardAction.Approve, version: v)));
        Assert.Equal(1, results.Count(r => r.Success));
        Assert.Equal(1, await r2.WorkExecutionReviews.CountAsync(x => x.CardRecId == card && x.Action == "Approve"));
        Assert.Equal(2m, (await ProgressAsync(c, order)).ApprovedHours);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_constraints_back_the_card_rules(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ReleasedOrderAsync(c);
        var existing = await ApprovedCardAsync(c, order, 1m);

        async Task<string> Insert(Action<WorkExecutionCard> adjust)
        {
            await using var app = c.Db.NewApp();
            var card = new WorkExecutionCard
            {
                DataAreaId = "DEV1", WorkOrderRecId = order, CardNo = 50 + Random.Shared.Next(1000), RequestKey = Guid.NewGuid(), ExecutorEmployeeId = c.Employee, WorkDate = Today,
                Hours = 1m, Result = "ok", Status = "Draft", CreatedByEmployeeId = c.Employee, CreatedByAccount = "x", CreatedDateTime = DateTime.UtcNow
            };
            adjust(card);
            app.WorkExecutionCards.Add(card);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ex.InnerException!.Message;
        }
        Assert.Contains("CK_WorkExecutionCard_Hours", await Insert(x => x.Hours = 0m));
        Assert.Contains("CK_WorkExecutionCard_Qty", await Insert(x => x.Qty = 1m));
        Assert.Contains("CK_WorkExecutionCard_Status", await Insert(x => x.Status = "Done"));
        Assert.Contains("CK_WorkExecutionCard_Reason", await Insert(x => x.Status = "Rejected"));
        Assert.Contains("FK_WorkExecutionCard_WorkOrder", await Insert(x => x.DataAreaId = "DEV2"));

        await using var app2 = c.Db.NewApp();
        app2.WorkExecutionReversals.AddRange(
            new WorkExecutionReversal { CardRecId = existing, Reason = "a", ReversedDateTime = DateTime.UtcNow, ReversedByEmployeeId = c.Employee, ReversedByAccount = "x" },
            new WorkExecutionReversal { CardRecId = existing, Reason = "b", ReversedDateTime = DateTime.UtcNow, ReversedByEmployeeId = c.Employee, ReversedByAccount = "x" });
        var dup = await Assert.ThrowsAsync<DbUpdateException>(() => app2.SaveChangesAsync());
        Assert.Contains("UQ_WorkExecutionReversal_Card", dup.InnerException!.Message);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_separates_submitting_from_approving(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var order = await ReleasedOrderAsync(c);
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
        async Task Grant(string right)
        {
            using var scope = factory.Services.CreateScope();
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>().GrantAsync(dev1, account, right, "adm", null));
        }
        Task<HttpResponseMessage> Post(string path, Dictionary<string, string> f) => client.PostAsync(path + "?company=DEV1", new FormUrlEncodedContent(f));
        Dictionary<string, string> NewForm(string hours) => new()
        {
            ["__RequestVerificationToken"] = token, ["WorkOrderId"] = order.ToString(), ["RequestKey"] = Guid.NewGuid().ToString(), ["ExecutorEmployeeId"] = c.Employee.ToString(),
            ["WorkDate"] = Today.ToString("yyyy-MM-dd"), ["Hours"] = hours, ["Result"] = "Wykonano"
        };

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/WorkExecutions/Create?workOrderId={order}&company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/WorkExecutions/Create", NewForm("2"))).StatusCode);

        await Grant(OperationRights.WorkExecutionSubmit);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/WorkExecutions/Create", NewForm("0"))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/WorkExecutions/Create", NewForm("2"))).StatusCode);
        long id;
        await using (var read = db.NewApp())
            id = (await read.WorkExecutionCards.AsNoTracking().SingleAsync()).RecId;
        Dictionary<string, string> Act(string reason = "") => new() { ["__RequestVerificationToken"] = token, ["id"] = id.ToString(), ["version"] = ReadCardAsync(c, id).Result.Version.ToString(), ["reason"] = reason };
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/WorkExecutions/Submit", Act())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/WorkExecutions/Approve", Act())).StatusCode); // przekazanie to nie akceptacja
        Assert.Equal(WorkExecutionStatuses.Submitted, (await ReadCardAsync(c, id)).Status);

        await Grant(OperationRights.WorkExecutionApprove);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/WorkExecutions/Reject", Act())).StatusCode); // brak powodu
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/WorkExecutions/Approve", Act())).StatusCode);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/WorkExecutions/Index?workOrderId={order}&company=DEV1"));
        Assert.Contains("Approved", page);
        Assert.Contains("2 h", page);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/WorkExecutions/Index?workOrderId={order}&company=DEV2")).StatusCode);
    }
}
