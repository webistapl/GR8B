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
using static Gr8B.Tests.PostgreSqlOrderConfirmationTests;

namespace Gr8B.Tests;

/// <summary>TSK-027 / OP-04: nowa wersja potwierdzonych warunków, anulowanie niewykonanej reszty, brak swobodnej zmiany stanu i usunięcia.</summary>
public class PostgreSqlOrderRevisionTests
{
    private const string Pwd = "Tests-Passw0rd!";

    private sealed class FixedExecution(Func<long, decimal> accepted) : IOrderExecutionReader
    {
        public Task<IReadOnlyDictionary<long, decimal>> AcceptedQtyAsync(IReadOnlyCollection<long> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<long, decimal>>(ids.ToDictionary(i => i, accepted));
    }

    private static readonly OrderActor Actor = new(0, "editor");

    private static async Task<(long Order, long Project)> ConfirmedOrderAsync(Ctx c, string number)
    {
        var order = await OrderAsync(c, number);
        await using var app = c.Db.NewApp();
        var r = await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)));
        Assert.Equal(ConfirmOutcome.Confirmed, r.Outcome);
        return (order, r.ProjectId!.Value);
    }

    private static async Task<OrderActionResult> Revise(Ctx c, Func<SalesOrderRevisionService, Task<OrderActionResult>> act, IOrderExecutionReader? exec = null)
    {
        await using var app = c.Db.NewApp();
        return await act(new SalesOrderRevisionService(app, exec));
    }

    private static async Task EditAsync(Ctx c, Func<AppDbContext, Task> edit)
    {
        await using var app = c.Db.NewApp();
        await edit(app);
        await app.SaveChangesAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Changed_terms_create_a_new_version_in_the_same_project_and_keep_the_old_one_unchanged(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (order, project) = await ConfirmedOrderAsync(c, "SO-R1");
        var actor = new OrderActor(c.Employee, "editor");

        // Powód jest obowiązkowy, a stara wersja strony to konflikt; nic się nie zmienia.
        Assert.Equal(OrderActionOutcome.Invalid, (await Revise(c, s => s.ReopenAsync("DEV1", order, 0, "  ", actor))).Outcome);
        Assert.Equal(OrderActionOutcome.Conflict, (await Revise(c, async s => await s.ReopenAsync("DEV1", order, (await VersionAsync(c, order)) + 1000, "zmiana ceny", actor))).Outcome);
        Assert.Equal(OrderActionOutcome.NotFound, (await Revise(c, s => s.ReopenAsync("DEV2", order, 0, "x", actor))).Outcome);
        await using (var read = db.NewApp())
            Assert.Equal(c.ConfirmedStatus, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).SalesOrderStatus);

        Assert.True((await Revise(c, async s => await s.ReopenAsync("DEV1", order, await VersionAsync(c, order), "klient zmienił cenę", actor))).Success);
        // Zamówienie otwarte do zmian nie przyjmuje drugiego Reopen ani anulowania reszty.
        Assert.Equal(OrderActionOutcome.Invalid, (await Revise(c, async s => await s.ReopenAsync("DEV1", order, await VersionAsync(c, order), "znowu", actor))).Outcome);

        // Edycja pozycji w stanie zmian i ponowne potwierdzenie (ten sam projekt, bez wyboru projektu).
        await EditAsync(c, async app =>
        {
            var line = await app.SalesOrderLines.FirstAsync(l => l.SalesOrderId == order && l.LineNumber == 1);
            line.Qty = 3m; line.QtyOrdered = 3m; line.SalesPrice = 20m;
            line.TotalLineAmount = SalesOrderConfirmationService.LineTotal(3m, 20m, 10m); // 54
        });
        await using (var app = db.NewApp())
        {
            var again = await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)) with { NewProject = null });
            Assert.Equal(ConfirmOutcome.Confirmed, again.Outcome);
            Assert.Equal(project, again.ProjectId);
        }

        await using var r = db.NewApp();
        var confs = await r.SalesOrderConfirmations.AsNoTracking().Include(x => x.Lines).OrderBy(x => x.VersionNo).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, confs.Select(x => x.VersionNo));
        Assert.Equal(new[] { true, false }, confs.Select(x => x.ProjectCreated));
        Assert.Equal(project, confs[1].ProjectRecId);
        Assert.Equal(23m, confs[0].TotalAmount); // stara wersja niezmienna
        Assert.Equal(18m, confs[0].Lines.Single(l => l.LineNumber == 1).TotalLineAmount);
        Assert.Equal(59m, confs[1].TotalAmount); // 54 + 5
        Assert.Equal(54m, confs[1].Lines.Single(l => l.LineNumber == 1).TotalLineAmount);
        Assert.Equal(1, await r.ProjTables.CountAsync() - c.BaseProjects);
        Assert.Equal(c.ConfirmedStatus, (await r.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).SalesOrderStatus);

        // Dziennik stanów: akcje z powodem, w kolejności.
        var log = await r.SalesOrderStatusChanges.AsNoTracking().Where(l => l.SalesOrderRecId == order).OrderBy(l => l.RecId).ToListAsync();
        Assert.Equal(new[] { "Confirm", "Reopen", "Reconfirm" }, log.Select(l => l.Action));
        Assert.Equal("klient zmienił cenę", log[1].Reason);

        // Reopen bez powodu nie przejdzie także na poziomie bazy.
        r.SalesOrderStatusChanges.Add(new SalesOrderStatusChange
        {
            DataAreaId = "DEV1", SalesOrderRecId = order, Action = "Reopen", FromStatus = c.ConfirmedStatus, ToStatus = c.ConfirmedStatus,
            Reason = " ", ActorAccount = "x", ChangedDateTime = DateTime.UtcNow
        });
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => r.SaveChangesAsync());
        Assert.Contains("CK_SalesOrderStatusChange_Reason", ex.InnerException!.Message);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task New_version_cannot_go_below_execution_or_change_customer_project_or_cancel_executed_lines(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (order, _) = await ConfirmedOrderAsync(c, "SO-R2");
        var actor = new OrderActor(c.Employee, "editor");
        long line1;
        await using (var read = db.NewApp())
            line1 = (await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.SalesOrderId == order && l.LineNumber == 1)).RecId;
        var executed = new FixedExecution(id => id == line1 ? 2m : 0m); // 2 z 2 sztuk pozycji 1 wykonano
        Assert.True((await Revise(c, async s => await s.ReopenAsync("DEV1", order, await VersionAsync(c, order), "zmiana", actor), executed)).Success);

        async Task<ConfirmOrderResult> TryConfirm()
        {
            await using var app = db.NewApp();
            return await Service(app, execution: executed).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)) with { NewProject = null });
        }
        var cust3 = await db.AddCustomerAsync("DEV1", "C3");
        var other = await db.AddProjectAsync("DEV1", "OTH-1", cust3);
        var baseline = await CountsAsync(c);

        // Zmniejszenie ilości poniżej wykonania.
        await EditAsync(c, async app => (await app.SalesOrderLines.SingleAsync(l => l.RecId == line1)).Qty = 1m);
        var below = await TryConfirm();
        Assert.Equal(ConfirmOutcome.Invalid, below.Outcome);
        Assert.Contains(below.Errors, e => e.Contains("mniejsza niż wykonanie"));
        await EditAsync(c, async app => (await app.SalesOrderLines.SingleAsync(l => l.RecId == line1)).Qty = 2m);

        // Anulowanie pozycji z wykonaniem.
        await EditAsync(c, async app => (await app.SalesOrderLines.SingleAsync(l => l.RecId == line1)).SalesLineStatus = SalesOrderConfirmationService.CancelledLineStatus);
        Assert.Contains((await TryConfirm()).Errors, e => e.Contains("nie można anulować pozycji z zaakceptowanym wykonaniem"));
        await EditAsync(c, async app => (await app.SalesOrderLines.SingleAsync(l => l.RecId == line1)).SalesLineStatus = null);

        // Zmiana klienta i projektu potwierdzonego zamówienia.
        await EditAsync(c, async app => (await app.SalesOrders.SingleAsync(o => o.RecId == order)).CustId = cust3);
        Assert.Contains((await TryConfirm()).Errors, e => e.Contains("klienta"));
        await EditAsync(c, async app => { var o = await app.SalesOrders.SingleAsync(x => x.RecId == order); o.CustId = c.F.Cust1; o.ProjId = other; });
        Assert.Contains((await TryConfirm()).Errors, e => e.Contains("projektu"));
        Assert.Equal(baseline, await CountsAsync(c)); // wszystkie odrzucone bez zapisu
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Reverting_a_revision_restores_the_last_confirmed_terms(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (order, project) = await ConfirmedOrderAsync(c, "SO-R3");
        var actor = new OrderActor(c.Employee, "editor");

        // Nie w stanie zmian: odrzucenie jest niemożliwe.
        Assert.Equal(OrderActionOutcome.Invalid, (await Revise(c, async s => await s.RevertRevisionAsync("DEV1", order, await VersionAsync(c, order), "x", actor))).Outcome);
        Assert.True((await Revise(c, async s => await s.ReopenAsync("DEV1", order, await VersionAsync(c, order), "zmiana", actor))).Success);

        await EditAsync(c, async app =>
        {
            var l1 = await app.SalesOrderLines.FirstAsync(l => l.SalesOrderId == order && l.LineNumber == 1);
            l1.Qty = 9m; l1.QtyOrdered = 9m; l1.SalesPrice = 1m; l1.TotalLineAmount = 8.1m;
            (await app.SalesOrderLines.FirstAsync(l => l.SalesOrderId == order && l.LineNumber == 2)).SalesLineStatus = SalesOrderConfirmationService.CancelledLineStatus;
            app.SalesOrderLines.Add(Line(order, 3, 1m, 100m, 0m, c));
            var o = await app.SalesOrders.SingleAsync(x => x.RecId == order);
            o.TotalAmount = 1m;
        });
        Assert.Equal(OrderActionOutcome.Invalid, (await Revise(c, async s => await s.RevertRevisionAsync("DEV1", order, await VersionAsync(c, order), " ", actor))).Outcome);
        Assert.True((await Revise(c, async s => await s.RevertRevisionAsync("DEV1", order, await VersionAsync(c, order), "klient się wycofał", actor))).Success);

        await using var r = db.NewApp();
        var lines = await r.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == order).OrderBy(l => l.LineNumber).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, lines.Select(l => l.LineNumber)); // dodana pozycja usunięta
        Assert.Equal(new[] { 2m, 1m }, lines.Select(l => l.Qty));
        Assert.Equal(new[] { 18m, 5m }, lines.Select(l => l.TotalLineAmount!.Value));
        Assert.All(lines, l => Assert.NotEqual(SalesOrderConfirmationService.CancelledLineStatus, l.SalesLineStatus));
        var o2 = await r.SalesOrders.AsNoTracking().SingleAsync(x => x.RecId == order);
        Assert.Equal((c.ConfirmedStatus, 23m, project), (o2.SalesOrderStatus, o2.TotalAmount!.Value, o2.ProjId!.Value));
        Assert.Equal(1, await r.SalesOrderConfirmations.CountAsync(x => x.SalesOrderRecId == order)); // bez nowej wersji
        Assert.Equal(new[] { "Confirm", "Reopen", "RevertRevision" },
            await r.SalesOrderStatusChanges.Where(l => l.SalesOrderRecId == order).OrderBy(l => l.RecId).Select(l => l.Action).ToArrayAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Reverting_keeps_lines_cancelled_in_an_earlier_confirmed_version(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (order, _) = await ConfirmedOrderAsync(c, "SO-R3B");
        var actor = new OrderActor(c.Employee, "editor");
        long line2;
        await using (var read = db.NewApp())
            line2 = (await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.SalesOrderId == order && l.LineNumber == 2)).RecId;

        // v1 zawiera pozycję 2; w v2 jest ona anulowana, więc migawka v2 jej nie ma, a v1 nadal na nią wskazuje.
        Assert.True((await Revise(c, async s => await s.ReopenAsync("DEV1", order, await VersionAsync(c, order), "zmiana", actor))).Success);
        await EditAsync(c, async app => (await app.SalesOrderLines.SingleAsync(l => l.RecId == line2)).SalesLineStatus = SalesOrderConfirmationService.CancelledLineStatus);
        await using (var app = db.NewApp())
            Assert.Equal(ConfirmOutcome.Confirmed, (await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)) with { NewProject = null })).Outcome);

        // Ponowne otwarcie i odrzucenie zmian: pozycja 2 zostaje anulowana, a nie usunięta (wcześniej FK dawał błąd 500).
        Assert.True((await Revise(c, async s => await s.ReopenAsync("DEV1", order, await VersionAsync(c, order), "zmiana 2", actor))).Success);
        var reverted = await Revise(c, async s => await s.RevertRevisionAsync("DEV1", order, await VersionAsync(c, order), "bez zmian", actor));
        Assert.True(reverted.Success, string.Join("; ", reverted.Errors));

        await using var r = db.NewApp();
        var kept = await r.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == line2);
        Assert.Equal(SalesOrderConfirmationService.CancelledLineStatus, kept.SalesLineStatus);
        Assert.Equal(c.ConfirmedStatus, (await r.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).SalesOrderStatus);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Remainder_cancellation_keeps_the_executed_quantity_and_is_limited_to_the_open_rest(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var draft = await OrderAsync(c, "SO-DRAFT");
        var (order, _) = await ConfirmedOrderAsync(c, "SO-R4");
        var actor = new OrderActor(c.Employee, "editor");
        // Pozycja 1 ma 2 szt.; wykonano 1 (zamawiano "10, wykonano 4" przeliczone na 2/1).
        long line1; uint v1;
        await using (var read = db.NewApp())
        {
            var l = await read.SalesOrderLines.AsNoTracking().SingleAsync(x => x.SalesOrderId == order && x.LineNumber == 1);
            (line1, v1) = (l.RecId, l.Version);
        }
        var executed = new FixedExecution(id => id == line1 ? 1m : 0m);
        Task<OrderActionResult> Cancel(long lineId, uint v, decimal qty, string? reason, long orderId = 0)
            => Revise(c, s => s.CancelRemainderAsync("DEV1", orderId == 0 ? order : orderId, lineId, v, qty, reason, actor), executed);

        Assert.Equal(OrderActionOutcome.Invalid, (await Cancel(line1, v1, 1m, " ")).Outcome);       // powód
        Assert.Equal(OrderActionOutcome.Invalid, (await Cancel(line1, v1, 0m, "x")).Outcome);       // ilość
        Assert.Equal(OrderActionOutcome.Invalid, (await Cancel(line1, v1, 1.5m, "x")).Outcome);     // ponad niewykonaną resztę (1)
        Assert.Equal(OrderActionOutcome.Conflict, (await Cancel(line1, v1 + 1000, 1m, "x")).Outcome);
        long draftLine;
        await using (var read = db.NewApp())
            draftLine = (await read.SalesOrderLines.AsNoTracking().FirstAsync(x => x.SalesOrderId == draft)).RecId;
        Assert.Equal(OrderActionOutcome.Invalid, (await Cancel(draftLine, 0, 1m, "x", draft)).Outcome); // zamówienie robocze
        Assert.Equal(OrderActionOutcome.NotFound, (await Cancel(draftLine, 0, 1m, "x")).Outcome);       // pozycja innego zamówienia

        Assert.True((await Cancel(line1, v1, 1m, "klient rezygnuje z reszty")).Success);
        await using (var r = db.NewApp())
        {
            var l = await r.SalesOrderLines.AsNoTracking().SingleAsync(x => x.RecId == line1);
            Assert.Equal((2m, 1m), (l.Qty, l.QtyCancelled)); // zamówiona ilość nie zmieniona
            var rows = await r.SalesOrderRemainderCancellations.AsNoTracking().ToListAsync();
            var row = Assert.Single(rows);
            Assert.Equal((1m, 1m, "klient rezygnuje z reszty"), (row.Qty, row.AcceptedQtyAtTime, row.Reason));
            Assert.Equal(23m, (await r.SalesOrderConfirmations.AsNoTracking().SingleAsync(x => x.SalesOrderRecId == order)).TotalAmount); // potwierdzenie bez zmian
        }
        // Brak otwartej reszty: kolejne anulowanie jest odrzucone.
        uint v2;
        await using (var read = db.NewApp()) v2 = (await read.SalesOrderLines.AsNoTracking().SingleAsync(x => x.RecId == line1)).Version;
        var none = await Cancel(line1, v2, 0.5m, "jeszcze");
        Assert.Equal(OrderActionOutcome.Invalid, none.Outcome);
        Assert.Contains("najwyżej niewykonaną resztę", none.Errors.Single());

        // Baza pilnuje granicy: anulowana ilość nie może przekroczyć zamówionej.
        await using var bad = db.NewApp();
        (await bad.SalesOrderLines.SingleAsync(x => x.RecId == line1)).QtyCancelled = 99m;
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => bad.SaveChangesAsync());
        Assert.Contains("CK_SalesOrderLine_QtyCancelled", ex.InnerException!.Message);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_remainder_cancellations_never_exceed_the_open_rest(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (order, _) = await ConfirmedOrderAsync(c, "SO-R5");
        var actor = new OrderActor(c.Employee, "editor");
        long line1; uint v;
        await using (var read = db.NewApp())
        {
            var l = await read.SalesOrderLines.AsNoTracking().SingleAsync(x => x.SalesOrderId == order && x.LineNumber == 1);
            (line1, v) = (l.RecId, l.Version);
        }
        // Dwie sesje z tej samej wersji pozycji, każda chce anulować pełne 2 z 2.
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
        {
            await using var app = db.NewApp();
            return await new SalesOrderRevisionService(app).CancelRemainderAsync("DEV1", order, line1, v, 2m, "wyścig", actor);
        }));
        Assert.Equal(1, results.Count(r => r.Success));
        Assert.Equal(1, results.Count(r => r.Outcome == OrderActionOutcome.Conflict));
        await using var r = db.NewApp();
        Assert.Equal(2m, (await r.SalesOrderLines.AsNoTracking().SingleAsync(x => x.RecId == line1)).QtyCancelled);
        Assert.Equal(1, await r.SalesOrderRemainderCancellations.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task A_confirmed_order_cannot_be_physically_deleted_and_status_has_no_free_edit_path(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (order, _) = await ConfirmedOrderAsync(c, "SO-R6");

        await using var raw = new NpgsqlConnection(db.ConnectionString);
        await raw.OpenAsync();
        var del = new NpgsqlCommand($"DELETE FROM erp.\"SalesOrder\" WHERE \"RecId\" = {order}", raw);
        var ex = await Assert.ThrowsAsync<PostgresException>(() => del.ExecuteNonQueryAsync());
        Assert.Equal("23503", ex.SqlState);
        var delLine = new NpgsqlCommand($"DELETE FROM erp.\"SalesOrderLine\" WHERE \"SalesOrderId\" = {order}", raw);
        Assert.Equal("23503", (await Assert.ThrowsAsync<PostgresException>(() => delLine.ExecuteNonQueryAsync())).SqlState);

        // Brak ścieżki edycji stanu przez wejście formularza: SalesOrderInput nie zawiera pól stanu.
        Assert.DoesNotContain(typeof(Gr8B.ViewModels.SalesOrderInput).GetProperties(), p => p.Name.Contains("Status", StringComparison.OrdinalIgnoreCase));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_revision_and_remainder_actions_require_the_right_and_a_reason(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (order, _) = await ConfirmedOrderAsync(c, "SO-R7");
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
        using var factory = new AppFactory(configure: s =>
        {
            Npgsql<AuthDbContext>(s, "auth");
            Npgsql<AppDbContext>(s, "erp");
        });
        var account = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        long dev1;
        await using (var read = db.NewApp())
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(account, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);
        var token = FormToken(await client.GetStringAsync("/Company/Select"));

        Task<HttpResponseMessage> Post(string url, Dictionary<string, string> f)
        {
            f["__RequestVerificationToken"] = token;
            return client.PostAsync(url + "?company=DEV1", new FormUrlEncodedContent(f));
        }
        async Task<uint> V() => await VersionAsync(c, order);

        // Bez prawa SalesOrder.Confirm: odmowa i brak zmiany.
        Assert.Equal(HttpStatusCode.Forbidden, (await Post($"/SalesOrders/Reopen/{order}", new() { ["version"] = (await V()).ToString(), ["reason"] = "x" })).StatusCode);
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesOrderConfirm, "adm", null));

        // Bez powodu: 400; z powodem: przejście do zmian i widok pokazuje akcję nowej wersji.
        Assert.Equal(HttpStatusCode.BadRequest, (await Post($"/SalesOrders/Reopen/{order}", new() { ["version"] = (await V()).ToString(), ["reason"] = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/SalesOrders/Reopen/{order}", new() { ["version"] = (await V()).ToString(), ["reason"] = "zmiana ceny" })).StatusCode);
        Assert.Contains("Potwierdź nową wersję", await client.GetStringAsync($"/SalesOrders/Details/{order}?company=DEV1"));
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/SalesOrders/RevertRevision/{order}", new() { ["version"] = (await V()).ToString(), ["reason"] = "wycofane" })).StatusCode);

        // Anulowanie reszty przez formularz; usunięcie potwierdzonego zamówienia jest odrzucone.
        long line1; uint lv;
        await using (var read = db.NewApp())
        {
            var l = await read.SalesOrderLines.AsNoTracking().SingleAsync(x => x.SalesOrderId == order && x.LineNumber == 1);
            (line1, lv) = (l.RecId, l.Version);
        }
        Assert.Equal(HttpStatusCode.Redirect, (await Post($"/SalesOrders/CancelRemainder/{order}", new() { ["lineId"] = line1.ToString(), ["lineVersion"] = lv.ToString(), ["qty"] = "1", ["reason"] = "rezygnacja" })).StatusCode);
        await using (var read = db.NewApp())
            Assert.Equal(1m, (await read.SalesOrderLines.AsNoTracking().SingleAsync(x => x.RecId == line1)).QtyCancelled);
        Assert.Equal(HttpStatusCode.Conflict, (await Post($"/SalesOrders/Delete/{order}", new() { ["version"] = (await V()).ToString() })).StatusCode);
        Assert.Contains("rezygnacja", await client.GetStringAsync($"/SalesOrders/Details/{order}?company=DEV1"));
    }
}
