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

/// <summary>TSK-033 / OP-06: dokument roboczy rozliczenia z realizacji jednego zamówienia; szkic nie zajmuje ilości i nie jest fakturą.</summary>
public class PostgreSqlSettlementDraftTests
{
    private const string Pwd = "Tests-Passw0rd!";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Order(long Id, long Line1, long Line2);

    private static async Task<Ctx> SetupWithNumbersAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var c = await SetupAsync(db);
        await using var app = db.NewApp();
        app.NumberSequences.Add(new NumberSequence { Code = "SDR", DataAreaId = "DEV1", Format = "ROZ-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow });
        await app.SaveChangesAsync();
        return c;
    }

    /// <summary>Potwierdzone zamówienie: poz. 1 = 10 szt. po 10 z rabatem 10% (90 netto), poz. 2 = 1 szt. usługi (5).</summary>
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

    /// <summary>Potwierdza dostawę towaru i zwraca RecId pozycji dziennika.</summary>
    private static async Task<long> DeliverAsync(Ctx c, Order o, decimal qty)
    {
        await using var app = c.Db.NewApp();
        var result = await new SalesFulfillmentService(app).ConfirmAsync(new ConfirmFulfillmentCommand(
            "DEV1", o.Id, Guid.NewGuid(), Today, null, new[] { new FulfillmentLineInput(o.Line1, qty, FulfillmentKinds.Goods, "Magazyn", "WZ", null, null) }, c.Employee, "editor"));
        Assert.True(result.Success, string.Join(";", result.Errors));
        await using var read = c.Db.NewApp();
        return (await read.SalesFulfillmentLines.AsNoTracking().SingleAsync(l => l.FulfillmentRecId == result.FulfillmentId)).RecId;
    }

    private static CreateDraftCommand Dc(Ctx c, long order, Guid? key, params DraftLineInput[] lines)
        => new("DEV1", order, key ?? Guid.NewGuid(), Today, "uwagi", lines, c.Employee, "editor");

    private static async Task<DraftResult> Create(Ctx c, CreateDraftCommand cmd, IFulfillmentAllocationReader? allocations = null)
    {
        await using var app = c.Db.NewApp();
        return await new SettlementDraftService(app, new NumberSequenceService(app), allocations).CreateAsync(cmd);
    }

    private static async Task<IReadOnlyList<SettleableLine>> SettleableAsync(Ctx c, long order, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        return await new SettlementDraftService(app, new NumberSequenceService(app)).SettleableAsync(company, order);
    }

    private static DraftLineInput L(long line, decimal qty) => new(line, qty);

    private static async Task<int> DraftCountAsync(Ctx c)
    {
        await using var app = c.Db.NewApp();
        return await app.SettlementDrafts.CountAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Several_deliveries_of_one_order_make_one_draft_without_occupying_quantity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var o = await ConfirmedAsync(c, "SO-D1");
        var d1 = await DeliverAsync(c, o, 4m);
        var d2 = await DeliverAsync(c, o, 2m);

        var created = await Create(c, Dc(c, o.Id, null, L(d1, 4m), L(d2, 1m)));
        Assert.Equal(FulfillmentOutcome.Confirmed, created.Outcome);
        Assert.Equal("ROZ-0001", created.DraftNumber);

        await using var r = db.NewApp();
        var draft = await r.SettlementDrafts.AsNoTracking().Include(d => d.Lines).SingleAsync();
        // Warunki z potwierdzenia: 90 netto za 10 szt. → 4 szt. = 36, 1 szt. = 9.
        Assert.Equal((o.Id, c.F.Cust1, c.Db.Currency, 1, "Draft", 45m), (draft.SalesOrderRecId, draft.CustId, draft.CurrencyCode, draft.ConfirmationVersionNo, draft.Status, draft.NetAmount));
        Assert.Equal(new[] { 36m, 9m }, draft.Lines.OrderBy(l => l.Qty).Reverse().Select(l => l.NetAmount));
        Assert.All(draft.Lines, l => Assert.Equal((10m, 10m), (l.SalesPrice, l.DiscountPercentage)));
        Assert.Equal("editor", draft.CreatedByAccount);
        var project = (await r.SalesOrderConfirmations.AsNoTracking().SingleAsync()).ProjectRecId;
        Assert.Equal(project, draft.ProjectRecId);

        // Szkic nie zajmuje ilości: dostępne bez zmian, ta sama ilość może trafić do drugiego szkicu; nie powstaje faktura.
        var rows = await SettleableAsync(c, o.Id);
        Assert.Equal(new[] { 4m, 2m }, rows.Select(x => x.Available));
        Assert.All(rows, x => Assert.Equal(0m, x.Allocated));
        Assert.Equal(FulfillmentOutcome.Confirmed, (await Create(c, Dc(c, o.Id, null, L(d1, 4m)))).Outcome);
        Assert.Equal(0, await r.SalesInvoiceTables.CountAsync());
        Assert.DoesNotContain(typeof(SettlementDraft).GetProperties(), p => p.Name.Contains("Invoice", StringComparison.OrdinalIgnoreCase));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Draft_rejects_quantities_sources_and_states_atomically(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var o = await ConfirmedAsync(c, "SO-D2");
        var d1 = await DeliverAsync(c, o, 4m);
        var d2 = await DeliverAsync(c, o, 2m);

        var over = await Create(c, Dc(c, o.Id, null, L(d2, 1m), L(d1, 5m))); // poprawna pozycja nie ratuje błędnej
        Assert.Equal(FulfillmentOutcome.Invalid, over.Outcome);
        Assert.Contains("przekracza dostępną do rozliczenia 4", over.Errors.Single());
        Assert.Equal(FulfillmentOutcome.Invalid, (await Create(c, Dc(c, o.Id, null))).Outcome);
        Assert.Equal(FulfillmentOutcome.Invalid, (await Create(c, Dc(c, o.Id, null, L(d1, 0m)))).Outcome);
        Assert.Equal(FulfillmentOutcome.Invalid, (await Create(c, Dc(c, o.Id, null, L(d1, 0.00001m)))).Outcome);
        Assert.Equal(FulfillmentOutcome.Invalid, (await Create(c, Dc(c, o.Id, null, L(d1, 1m), L(d1, 1m)))).Outcome);
        Assert.Equal(FulfillmentOutcome.Invalid, (await Create(c, Dc(c, o.Id, null, L(999999, 1m)))).Outcome);
        Assert.Equal(FulfillmentOutcome.NotFound, (await Create(c, Dc(c, o.Id, null, L(d1, 1m)) with { DataAreaId = "DEV2" })).Outcome);
        Assert.Equal(0, await DraftCountAsync(c));

        // Realizacja obcego zamówienia nie może trafić do tego szkicu (jedno zamówienie na dokument).
        var other = await ConfirmedAsync(c, "SO-D2B");
        var foreign = await DeliverAsync(c, other, 3m);
        var mixed = await Create(c, Dc(c, o.Id, null, L(d1, 1m), L(foreign, 1m)));
        Assert.Equal(FulfillmentOutcome.Invalid, mixed.Outcome);
        Assert.Equal(0, await DraftCountAsync(c));

        // Zamówienie robocze nie ma potwierdzonych warunków.
        var draftOrder = await OrderAsync(c, "SO-D2C");
        Assert.Equal(FulfillmentOutcome.Invalid, (await Create(c, Dc(c, draftOrder, null, L(d1, 1m)))).Outcome);
        Assert.Equal(0, await DraftCountAsync(c));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Availability_follows_reversals_and_allocations_and_terms_stay_confirmed(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var o = await ConfirmedAsync(c, "SO-D3");
        var d1 = await DeliverAsync(c, o, 4m);

        await using (var app = db.NewApp())
            Assert.True((await new FulfillmentReversalService(app).ReverseAsync(new ReverseFulfillmentCommand("DEV1", o.Id, d1, 1m, "błąd", Guid.NewGuid(), c.Employee, "editor"))).Success);
        Assert.Equal(3m, (await SettleableAsync(c, o.Id)).Single().Available);
        var tooMuch = await Create(c, Dc(c, o.Id, null, L(d1, 4m)));
        Assert.Equal(FulfillmentOutcome.Invalid, tooMuch.Outcome);

        // Zajęcie przez zatwierdzone rozliczenie (podstawiony czytnik) zmniejsza dostępność.
        var allocated = new Alloc(d1, 2m);
        Assert.Equal(FulfillmentOutcome.Invalid, (await Create(c, Dc(c, o.Id, null, L(d1, 2m)), allocated)).Outcome); // 3 − 2 = 1
        Assert.Equal(FulfillmentOutcome.Confirmed, (await Create(c, Dc(c, o.Id, null, L(d1, 1m)), allocated)).Outcome);

        // Zmiana ceny pozycji po potwierdzeniu nie zmienia warunków szkicu (źródłem jest potwierdzenie).
        await using (var app = db.NewApp())
            (await app.SalesOrderLines.SingleAsync(l => l.RecId == o.Line1)).SalesPrice = 999m;
        var after = await Create(c, Dc(c, o.Id, null, L(d1, 3m)));
        Assert.True(after.Success);
        await using var r = db.NewApp();
        var last = await r.SettlementDrafts.AsNoTracking().Include(d => d.Lines).SingleAsync(d => d.RecId == after.DraftId);
        Assert.Equal((10m, 27m), (last.Lines.Single().SalesPrice, last.NetAmount));
    }

    private sealed class Alloc(long line, decimal qty) : IFulfillmentAllocationReader
    {
        public Task<IReadOnlyDictionary<long, decimal>> AllocatedQtyAsync(IReadOnlyCollection<long> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<long, decimal>>(new Dictionary<long, decimal> { [line] = qty });
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Retries_and_parallel_requests_create_one_numbered_draft(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var o = await ConfirmedAsync(c, "SO-D4");
        var d1 = await DeliverAsync(c, o, 4m);

        var key = Guid.NewGuid();
        var same = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Create(c, Dc(c, o.Id, key, L(d1, 2m)))));
        Assert.All(same, r => Assert.True(r.Success, string.Join(";", r.Errors)));
        Assert.Single(same.Select(r => r.DraftId).Distinct());
        Assert.Equal(1, await DraftCountAsync(c));

        // Różne klucze równolegle dostają różne numery (numeracja spółki bez dubli).
        var many = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Create(c, Dc(c, o.Id, null, L(d1, 1m)))));
        Assert.All(many, r => Assert.True(r.Success, string.Join(";", r.Errors)));
        Assert.Equal(4, many.Select(r => r.DraftNumber).Distinct().Count());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Missing_number_sequence_is_reported_without_a_partial_draft(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db); // bez numeracji SDR
        var o = await ConfirmedAsync(c, "SO-D5");
        var d1 = await DeliverAsync(c, o, 4m);
        var result = await Create(c, Dc(c, o.Id, null, L(d1, 1m)));
        Assert.Equal(FulfillmentOutcome.Invalid, result.Outcome);
        Assert.Equal(0, await DraftCountAsync(c));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_constraints_back_the_draft_rules(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var o = await ConfirmedAsync(c, "SO-D6");
        var d1 = await DeliverAsync(c, o, 4m);
        var made = await Create(c, Dc(c, o.Id, null, L(d1, 1m)));

        async Task<string> Insert(Action<SettlementDraft, SettlementDraftLine> adjust)
        {
            await using var app = db.NewApp();
            var src = await app.SettlementDrafts.AsNoTracking().SingleAsync(d => d.RecId == made.DraftId);
            var d = new SettlementDraft
            {
                DataAreaId = "DEV1", DraftNumber = "X-" + Guid.NewGuid().ToString("N")[..6], SalesOrderRecId = o.Id, ProjectRecId = src.ProjectRecId, CustId = src.CustId, CurrencyCode = src.CurrencyCode,
                ConfirmationVersionNo = 1, RequestKey = Guid.NewGuid(), Status = "Draft", ProposedDate = Today, CreatedDateTime = DateTime.UtcNow, CreatedByEmployeeId = c.Employee, CreatedByAccount = "x"
            };
            var l = new SettlementDraftLine { SalesOrderLineRecId = o.Line1, FulfillmentLineRecId = d1, Qty = 1m, SalesPrice = 1m, DiscountPercentage = 0m, NetAmount = 1m };
            d.Lines.Add(l);
            adjust(d, l);
            app.SettlementDrafts.Add(d);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ex.InnerException!.Message;
        }
        Assert.Contains("CK_SettlementDraft_Status", await Insert((d, _) => d.Status = "Invoiced"));
        Assert.Contains("CK_SettlementDraftLine_Qty", await Insert((_, l) => l.Qty = 0m));
        Assert.Contains("CK_SettlementDraftLine_Discount", await Insert((_, l) => l.DiscountPercentage = 101m));
        Assert.Contains("FK_SettlementDraft_Order", await Insert((d, _) => d.DataAreaId = "DEV2")); // obca spółka
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_draft_requires_the_prepare_right_and_rejects_over_quantity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupWithNumbersAsync(db);
        var o = await ConfirmedAsync(c, "SO-D7");
        var d1 = await DeliverAsync(c, o, 4m);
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

        Dictionary<string, string> Form(string qty, Guid? key = null) => new()
        {
            ["__RequestVerificationToken"] = token, ["OrderId"] = o.Id.ToString(), ["RequestKey"] = (key ?? Guid.NewGuid()).ToString(), ["ProposedDate"] = Today.ToString("yyyy-MM-dd"),
            ["Lines[0].FulfillmentLineId"] = d1.ToString(), ["Lines[0].Selected"] = "true", ["Lines[0].Qty"] = qty
        };
        Task<HttpResponseMessage> Post(Dictionary<string, string> f) => client.PostAsync("/SettlementDrafts/Create?company=DEV1", new FormUrlEncodedContent(f));

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/SettlementDrafts/Create?orderId={o.Id}&company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(Form("2"))).StatusCode);
        Assert.Equal(0, await DraftCountAsync(c));

        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesProposalPrepare, "adm", null));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/SettlementDrafts/Create?orderId={o.Id}&company=DEV1")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Form("5"))).StatusCode);
        var key = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Redirect, (await Post(Form("2", key))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(Form("2", key))).StatusCode); // ponowienie bez duplikatu
        Assert.Equal(1, await DraftCountAsync(c));
        var index = WebUtility.HtmlDecode(await client.GetStringAsync($"/SettlementDrafts/Index?orderId={o.Id}&company=DEV1"));
        Assert.Contains("ROZ-0001", index);
        Assert.Contains("18,00 netto", index.Replace('.', ',')); // 2 szt. z 90/10
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/SettlementDrafts/Index?orderId={o.Id}&company=DEV2")).StatusCode);
    }
}
