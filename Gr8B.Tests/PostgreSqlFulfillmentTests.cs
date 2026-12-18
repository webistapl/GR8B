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

/// <summary>TSK-031 / OP-03: dziennik dostaw towaru i akceptacji usług, atomowość wpisu i brak nadrealizacji także przy równoległych sesjach.</summary>
public class PostgreSqlFulfillmentTests
{
    private const string Pwd = "Tests-Passw0rd!";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Order(long Id, long Line1, long Line2);

    /// <summary>Potwierdzone zamówienie: pozycja 1 na 10 szt., pozycja 2 na 1 szt. (usługa).</summary>
    private static async Task<Order> ConfirmedAsync(Ctx c, string number)
    {
        var id = await OrderAsync(c, number);
        await using (var app = c.Db.NewApp())
        {
            var l1 = await app.SalesOrderLines.SingleAsync(l => l.SalesOrderId == id && l.LineNumber == 1);
            l1.Qty = 10m; l1.QtyOrdered = 10m; l1.TotalLineAmount = SalesOrderConfirmationService.LineTotal(10m, 10m, 10m);
            (await app.SalesOrders.SingleAsync(o => o.RecId == id)).TotalAmount = 95m;
            await app.SaveChangesAsync();
        }
        await using (var app = c.Db.NewApp())
            Assert.Equal(ConfirmOutcome.Confirmed, (await Service(app).ConfirmAsync(Cmd(c, id, await VersionAsync(c, id)))).Outcome);
        await using var read = c.Db.NewApp();
        var ids = await read.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == id).OrderBy(l => l.LineNumber).Select(l => l.RecId).ToListAsync();
        return new Order(id, ids[0], ids[1]);
    }

    private static FulfillmentLineInput Goods(long line, decimal qty, string place = "Magazyn klienta") => new(line, qty, FulfillmentKinds.Goods, place, "WZ-1", null, null);
    private static FulfillmentLineInput Svc(long line, decimal qty) => new(line, qty, FulfillmentKinds.Service, null, "Protokół 7", "Montaż urządzenia", "Jan Kowalski");

    private static ConfirmFulfillmentCommand Fc(Ctx c, long order, Guid? key, params FulfillmentLineInput[] lines)
        => new("DEV1", order, key ?? Guid.NewGuid(), Today, "uwagi", lines, c.Employee, "editor");

    private static async Task<FulfillmentResult> Confirm(Ctx c, ConfirmFulfillmentCommand cmd)
    {
        await using var app = c.Db.NewApp();
        return await new SalesFulfillmentService(app).ConfirmAsync(cmd);
    }

    private static async Task<decimal> AcceptedAsync(Ctx c, long line)
    {
        await using var app = c.Db.NewApp();
        return (await new FulfillmentExecutionReader(app).AcceptedQtyAsync(new[] { line })).GetValueOrDefault(line);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Partial_delivery_of_goods_and_service_acceptance_update_the_balances(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F1");

        // OP03-C/D: sama produkcja ani karta nie zwiększają wykonania; bez wpisu dziennika dostępne do rozliczenia = 0.
        Assert.Equal(0m, await AcceptedAsync(c, o.Line1));
        Assert.Equal(0m, await AcceptedAsync(c, o.Line2));

        // OP03-A: zamówiono 10, potwierdzono 4 → pozostało 6, zaakceptowano 4.
        var first = await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)));
        Assert.Equal(FulfillmentOutcome.Confirmed, first.Outcome);
        Assert.Equal(4m, await AcceptedAsync(c, o.Line1));
        await using (var read = db.NewApp())
        {
            var line = await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == o.Line1);
            var progress = OrderProgress.Summarize(new[] { new LineProgress(line.RecId, line.Qty, line.QtyCancelled, 4m) });
            Assert.Equal((10m, 4m, 6m, ExecutionState.Partial), (progress.Ordered, progress.Accepted, progress.Open, progress.State));
        }

        // Usługa wymaga akceptacji z opisem i osobą; towar i usługa w jednym wpisie.
        var second = await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 2m, "Hala B"), Svc(o.Line2, 1m)));
        Assert.Equal(FulfillmentOutcome.Confirmed, second.Outcome);
        Assert.Equal((6m, 1m), (await AcceptedAsync(c, o.Line1), await AcceptedAsync(c, o.Line2)));

        await using var r = db.NewApp();
        var entries = await r.SalesFulfillments.AsNoTracking().Include(f => f.Lines).OrderBy(f => f.FulfillmentNo).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, entries.Select(e => e.FulfillmentNo));
        Assert.All(entries, e => Assert.Equal(("editor", c.Employee, Today), (e.ConfirmedByAccount, e.ConfirmedByEmployeeId, e.ActualDate)));
        var svc = entries[1].Lines.Single(l => l.Kind == FulfillmentKinds.Service);
        Assert.Equal(("Montaż urządzenia", "Jan Kowalski", "Protokół 7", null), (svc.ServiceDescription, svc.AcceptedByPerson, svc.ProofReference, svc.DeliveryPlace));
        // Wpis realizacji nie tworzy faktur ani innych dokumentów.
        Assert.Equal(0, await r.SalesInvoiceTables.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Over_delivery_and_invalid_lines_reject_the_whole_entry(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F2");
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)))).Success);

        // OP03-B: dodatkowe 7 przy pozostałych 6 → odmowa; poprawna usługa w tym samym wpisie też nie zostaje zapisana.
        var over = await Confirm(c, Fc(c, o.Id, null, Svc(o.Line2, 1m), Goods(o.Line1, 7m)));
        Assert.Equal(FulfillmentOutcome.Invalid, over.Outcome);
        Assert.Contains("przekracza pozostałą 6", over.Errors.Single());
        Assert.Equal((4m, 0m), (await AcceptedAsync(c, o.Line1), await AcceptedAsync(c, o.Line2)));

        async Task<FulfillmentResult> Try(params FulfillmentLineInput[] lines) => await Confirm(c, Fc(c, o.Id, null, lines));
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try()).Outcome);                                        // pusty wpis
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(Goods(o.Line1, 0m))).Outcome);                      // ilość 0
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(Goods(o.Line1, -1m))).Outcome);                     // ujemna
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(Goods(o.Line1, 0.00001m))).Outcome);                // precyzja
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(Goods(o.Line1, 1m, " "))).Outcome);                 // brak miejsca dostawy
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(new FulfillmentLineInput(o.Line2, 1m, FulfillmentKinds.Service, null, null, "zakres", null))).Outcome); // brak osoby
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(new FulfillmentLineInput(o.Line2, 1m, FulfillmentKinds.Service, null, null, null, "Jan"))).Outcome);    // brak opisu
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(new FulfillmentLineInput(o.Line1, 1m, "Other", "x", null, null, null))).Outcome);                      // rodzaj
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(Goods(o.Line1, 1m), Goods(o.Line1, 1m))).Outcome);  // duplikat pozycji
        Assert.Equal(FulfillmentOutcome.Invalid, (await Try(Goods(999999, 1m))).Outcome);                       // obca pozycja
        Assert.Equal(FulfillmentOutcome.Invalid, (await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 1m)) with { ActualDate = new DateOnly(2999, 1, 1) })).Outcome);
        Assert.Equal(FulfillmentOutcome.NotFound, (await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 1m)) with { DataAreaId = "DEV2" })).Outcome);
        Assert.Equal(4m, await AcceptedAsync(c, o.Line1));
        await using var r = db.NewApp();
        Assert.Equal(1, await r.SalesFulfillments.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Only_a_confirmed_order_accepts_fulfillment_and_cancelled_lines_do_not(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var draft = await OrderAsync(c, "SO-FD");
        long draftLine;
        await using (var read = db.NewApp())
            draftLine = (await read.SalesOrderLines.AsNoTracking().FirstAsync(l => l.SalesOrderId == draft)).RecId;
        Assert.Equal(FulfillmentOutcome.Invalid, (await Confirm(c, Fc(c, draft, null, Goods(draftLine, 1m)))).Outcome);

        var o = await ConfirmedAsync(c, "SO-F3");
        var actor = new OrderActor(c.Employee, "editor");
        await using (var app = db.NewApp())
            Assert.True((await new SalesOrderRevisionService(app).ReopenAsync("DEV1", o.Id, await VersionAsync(c, o.Id), "zmiana", actor)).Success);
        Assert.Equal(FulfillmentOutcome.Invalid, (await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 1m)))).Outcome); // w trakcie zmiany warunków
        await using (var app = db.NewApp())
            Assert.True((await new SalesOrderRevisionService(app).RevertRevisionAsync("DEV1", o.Id, await VersionAsync(c, o.Id), "wracamy", actor)).Success);
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 1m)))).Success);

        // Anulowana reszta zmniejsza to, co można potwierdzić; nie jest wykonaniem.
        await using (var app = db.NewApp())
        {
            var line = await app.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == o.Line1);
            Assert.True((await new SalesOrderRevisionService(app).CancelRemainderAsync("DEV1", o.Id, o.Line1, line.Version, 6m, "rezygnacja", actor)).Success);
        }
        var tooMany = await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)));
        Assert.Equal(FulfillmentOutcome.Invalid, tooMany.Outcome); // 10 − 6 anulowane − 1 wykonane = 3
        Assert.Contains("przekracza pozostałą 3", tooMany.Errors.Single());
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 3m)))).Success);
        Assert.Equal(4m, await AcceptedAsync(c, o.Line1));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_entries_and_retries_never_exceed_the_order_quantity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F4");
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)))).Success); // zostało 6

        // OP03-E: dwa równoległe wpisy po 4 przy pozostałych 6.
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)))));
        Assert.Equal(1, results.Count(r => r.Outcome == FulfillmentOutcome.Confirmed));
        Assert.Equal(1, results.Count(r => r.Outcome == FulfillmentOutcome.Invalid));
        Assert.Equal(8m, await AcceptedAsync(c, o.Line1)); // pozostały 2

        // Ponowienie tego samego klucza (także równoległe) zwraca ten sam wpis.
        var key = Guid.NewGuid();
        var same = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Confirm(c, Fc(c, o.Id, key, Goods(o.Line1, 1m)))));
        Assert.All(same, r => Assert.True(r.Success, string.Join(";", r.Errors)));
        Assert.Single(same.Select(r => r.FulfillmentId).Distinct());
        Assert.Equal(9m, await AcceptedAsync(c, o.Line1));

        // Anulowanie reszty równolegle z potwierdzeniem: łącznie nie więcej niż zamówiono (10).
        var line = await ReadLineAsync(c, o.Line1);
        var mixed = await Task.WhenAll(
            Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 1m))).ContinueWith(t => t.Result.Success),
            Task.Run(async () =>
            {
                await using var app = db.NewApp();
                return (await new SalesOrderRevisionService(app, new FulfillmentExecutionReader(app))
                    .CancelRemainderAsync("DEV1", o.Id, o.Line1, line.Version, 1m, "wyścig", new OrderActor(c.Employee, "editor"))).Success;
            }));
        Assert.Equal(1, mixed.Count(x => x)); // zostawała tylko 1 sztuka
        await using var r = db.NewApp();
        var final = await r.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == o.Line1);
        Assert.Equal(10m, await AcceptedAsync(c, o.Line1) + final.QtyCancelled);
    }

    private static async Task<SalesOrderLine> ReadLineAsync(Ctx c, long id)
    {
        await using var app = c.Db.NewApp();
        return await app.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == id);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_constraints_back_the_journal_rules(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F5");
        var ok = await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 1m)));

        async Task<string> Insert(Action<SalesFulfillmentLine> adjust)
        {
            await using var app = db.NewApp();
            var line = new SalesFulfillmentLine { FulfillmentRecId = ok.FulfillmentId!.Value, SalesOrderLineRecId = o.Line2, Qty = 1m, Kind = FulfillmentKinds.Goods, DeliveryPlace = "x" };
            adjust(line);
            app.SalesFulfillmentLines.Add(line);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ex.InnerException!.Message;
        }
        Assert.Contains("CK_SalesFulfillmentLine_Qty", await Insert(l => l.Qty = 0m));
        Assert.Contains("CK_SalesFulfillmentLine_Goods", await Insert(l => l.DeliveryPlace = " "));
        Assert.Contains("CK_SalesFulfillmentLine_Service", await Insert(l => { l.Kind = FulfillmentKinds.Service; l.ServiceDescription = "x"; }));
        Assert.Contains("CK_SalesFulfillmentLine_Kind", await Insert(l => l.Kind = "Other"));
    }

    private static async Task<ReversalResult> Reverse(Ctx c, long order, long fulfillmentLine, decimal qty, string? reason = "pomyłka", Guid? key = null, IFulfillmentAllocationReader? allocations = null, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        return await new FulfillmentReversalService(app, allocations).ReverseAsync(new ReverseFulfillmentCommand(company, order, fulfillmentLine, qty, reason, key ?? Guid.NewGuid(), c.Employee, "editor"));
    }

    private static async Task<long> FulfillmentLineAsync(Ctx c, long orderLine)
    {
        await using var app = c.Db.NewApp();
        return (await app.SalesFulfillmentLines.AsNoTracking().Where(l => l.SalesOrderLineRecId == orderLine).OrderBy(l => l.RecId).FirstAsync()).RecId;
    }

    private sealed class FixedAllocations(long line, decimal qty) : IFulfillmentAllocationReader
    {
        public Task<IReadOnlyDictionary<long, decimal>> AllocatedQtyAsync(IReadOnlyCollection<long> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<long, decimal>>(new Dictionary<long, decimal> { [line] = qty });
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Reversal_restores_the_balance_keeps_the_journal_and_validates_the_range(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F7");
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)))).Success);
        var fl = await FulfillmentLineAsync(c, o.Line1);

        Assert.Equal(FulfillmentOutcome.Invalid, (await Reverse(c, o.Id, fl, 1m, " ")).Outcome);   // powód wymagany
        Assert.Equal(FulfillmentOutcome.Invalid, (await Reverse(c, o.Id, fl, 0m)).Outcome);
        Assert.Equal(FulfillmentOutcome.Invalid, (await Reverse(c, o.Id, fl, 0.00001m)).Outcome);
        Assert.Equal(FulfillmentOutcome.NotFound, (await Reverse(c, o.Id, fl, 1m, company: "DEV2")).Outcome);
        Assert.Equal(FulfillmentOutcome.NotFound, (await Reverse(c, o.Id, 999999, 1m)).Outcome);
        Assert.Equal(4m, await AcceptedAsync(c, o.Line1));

        var key = Guid.NewGuid();
        var first = await Reverse(c, o.Id, fl, 1m, "zła ilość", key);
        Assert.Equal(FulfillmentOutcome.Confirmed, first.Outcome);
        var retry = await Reverse(c, o.Id, fl, 1m, "zła ilość", key);
        Assert.Equal((FulfillmentOutcome.Repeated, first.ReversalId), (retry.Outcome, retry.ReversalId));
        Assert.Equal(3m, await AcceptedAsync(c, o.Line1));

        // Odwrócić można co najwyżej to, co z wpisu zostało (4 − 1 = 3).
        var over = await Reverse(c, o.Id, fl, 4m);
        Assert.Equal(FulfillmentOutcome.Invalid, over.Outcome);
        Assert.Contains("przekracza możliwą do odwrócenia 3", over.Errors.Single());
        Assert.True((await Reverse(c, o.Id, fl, 3m, "całość")).Success);
        Assert.Equal(0m, await AcceptedAsync(c, o.Line1));
        Assert.Equal(FulfillmentOutcome.Invalid, (await Reverse(c, o.Id, fl, 0.5m)).Outcome);

        // Wpis źródłowy pozostaje nietknięty, a zwolniona ilość jest znów dostępna do potwierdzenia.
        await using (var r = db.NewApp())
        {
            Assert.Equal(4m, (await r.SalesFulfillmentLines.AsNoTracking().SingleAsync(l => l.RecId == fl)).Qty);
            Assert.Equal(2, await r.SalesFulfillmentReversals.CountAsync());
            Assert.All(await r.SalesFulfillmentReversals.AsNoTracking().ToListAsync(), x => Assert.Equal(("editor", c.Employee), (x.ReversedByAccount, x.ReversedByEmployeeId)));
        }
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 10m)))).Success);
        Assert.Equal(10m, await AcceptedAsync(c, o.Line1));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Reversal_cannot_take_back_quantity_already_allocated(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F8");
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)))).Success);
        var fl = await FulfillmentLineAsync(c, o.Line1);
        var allocated = new FixedAllocations(fl, 3m); // 3 z 4 zajęte przez rozliczenie

        var blocked = await Reverse(c, o.Id, fl, 2m, allocations: allocated);
        Assert.Equal(FulfillmentOutcome.Invalid, blocked.Outcome);
        Assert.Contains("zajęte przez rozliczenie 3", blocked.Errors.Single());
        Assert.True((await Reverse(c, o.Id, fl, 1m, allocations: allocated)).Success);
        Assert.Equal(3m, await AcceptedAsync(c, o.Line1));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_reversals_never_exceed_the_entry_quantity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F9");
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)))).Success);
        var fl = await FulfillmentLineAsync(c, o.Line1);

        var results = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Reverse(c, o.Id, fl, 3m)));
        Assert.Equal(1, results.Count(r => r.Outcome == FulfillmentOutcome.Confirmed));
        Assert.Equal(2, results.Count(r => r.Outcome == FulfillmentOutcome.Invalid));
        Assert.Equal(1m, await AcceptedAsync(c, o.Line1));

        // Równoległe ponowienie tego samego klucza daje jeden zapis.
        var key = Guid.NewGuid();
        var same = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Reverse(c, o.Id, fl, 1m, "ponowienie", key)));
        Assert.All(same, r => Assert.True(r.Success));
        Assert.Single(same.Select(r => r.ReversalId).Distinct());
        Assert.Equal(0m, await AcceptedAsync(c, o.Line1));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_reversals_without_reason_or_with_non_positive_quantity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-FA");
        Assert.True((await Confirm(c, Fc(c, o.Id, null, Goods(o.Line1, 4m)))).Success);
        var fl = await FulfillmentLineAsync(c, o.Line1);

        async Task<string> Insert(decimal qty, string reason)
        {
            await using var app = db.NewApp();
            app.SalesFulfillmentReversals.Add(new SalesFulfillmentReversal
            {
                DataAreaId = "DEV1", SalesOrderRecId = o.Id, FulfillmentLineRecId = fl, RequestKey = Guid.NewGuid(), Qty = qty, Reason = reason,
                ReversedDateTime = DateTime.UtcNow, ReversedByEmployeeId = c.Employee, ReversedByAccount = "x"
            });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ex.InnerException!.Message;
        }
        Assert.Contains("CK_SalesFulfillmentReversal_Qty", await Insert(0m, "x"));
        Assert.Contains("CK_SalesFulfillmentReversal_Reason", await Insert(1m, "  "));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_fulfillment_requires_the_right_and_rejects_over_delivery(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var o = await ConfirmedAsync(c, "SO-F6");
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

        Dictionary<string, string> Form(decimal qty, Guid? key = null) => new()
        {
            ["__RequestVerificationToken"] = token, ["OrderId"] = o.Id.ToString(), ["RequestKey"] = (key ?? Guid.NewGuid()).ToString(), ["ActualDate"] = Today.ToString("yyyy-MM-dd"),
            ["Lines[0].OrderLineId"] = o.Line1.ToString(), ["Lines[0].Selected"] = "true", ["Lines[0].Qty"] = qty.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[0].Kind"] = "Goods", ["Lines[0].DeliveryPlace"] = "Magazyn klienta", ["Lines[0].ProofReference"] = "WZ-9"
        };
        Task<HttpResponseMessage> Post(Dictionary<string, string> f) => client.PostAsync("/SalesFulfillments/Create?company=DEV1", new FormUrlEncodedContent(f));

        // Bez prawa SalesFulfillment.Confirm: odmowa formularza i zapisu, nic nie powstaje.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/SalesFulfillments/Create?orderId={o.Id}&company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(Form(4m))).StatusCode);
        Assert.Equal(0m, await AcceptedAsync(c, o.Line1));

        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesFulfillmentConfirm, "adm", null));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/SalesFulfillments/Create?orderId={o.Id}&company=DEV1")).StatusCode);
        var key = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Redirect, (await Post(Form(4m, key))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(Form(4m, key))).StatusCode); // ponowienie bez duplikatu
        Assert.Equal(4m, await AcceptedAsync(c, o.Line1));
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Form(7m))).StatusCode);    // OP03-B
        Assert.Equal(4m, await AcceptedAsync(c, o.Line1));
        var index = await client.GetStringAsync($"/SalesFulfillments/Index?orderId={o.Id}&company=DEV1");
        Assert.Contains("WZ-9", index);
        Assert.Contains("wykonane częściowo", WebUtility.HtmlDecode(await client.GetStringAsync($"/SalesOrders/Details/{o.Id}?company=DEV1")));
        // TSK-032: odwrócenie wymaga osobnego prawa SalesFulfillment.Reverse.
        long fLine;
        await using (var read = db.NewApp())
            fLine = (await read.SalesFulfillmentLines.AsNoTracking().SingleAsync()).RecId;
        Dictionary<string, string> RevForm(string qty, string reason) => new()
        {
            ["__RequestVerificationToken"] = token, ["OrderId"] = o.Id.ToString(), ["FulfillmentLineId"] = fLine.ToString(),
            ["RequestKey"] = Guid.NewGuid().ToString(), ["Qty"] = qty, ["Reason"] = reason
        };
        Task<HttpResponseMessage> PostRev(Dictionary<string, string> f) => client.PostAsync("/SalesFulfillments/Reverse?company=DEV1", new FormUrlEncodedContent(f));
        Assert.Equal(HttpStatusCode.Forbidden, (await PostRev(RevForm("1", "pomyłka"))).StatusCode);
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesFulfillmentReverse, "adm", null));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/SalesFulfillments/Reverse?orderId={o.Id}&lineId={fLine}&company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostRev(RevForm("1", " "))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostRev(RevForm("5", "za dużo"))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await PostRev(RevForm("1", "pomyłka w ilości"))).StatusCode);
        Assert.Equal(3m, await AcceptedAsync(c, o.Line1));
        Assert.Contains("pomyłka w ilości", WebUtility.HtmlDecode(await client.GetStringAsync($"/SalesFulfillments/Index?orderId={o.Id}&company=DEV1")));
        // Obca spółka: brak członkostwa w DEV2.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/SalesFulfillments/Index?orderId={o.Id}&company=DEV2")).StatusCode);
    }
}
