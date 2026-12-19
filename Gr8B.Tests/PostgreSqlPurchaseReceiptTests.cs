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
using static Gr8B.Tests.PostgreSqlWorkOrderTests;

namespace Gr8B.Tests;

/// <summary>US-023 / TSK-045, TSK-046: częściowe przyjęcia zakupu, odwrócenia i miary projektu.</summary>
public partial class PostgreSqlPurchaseOrderTests
{
    private static async Task<(long Order, long Line)> ConfirmedPurchaseAsync(Setup s, decimal qty = 10m)
    {
        var saved = await Save(s, Header(s), new[] { Line(s, qty) });
        Assert.True(saved.Success, string.Join(";", saved.Errors));
        Assert.True((await Confirm(s, saved.OrderId!.Value)).Success);
        return (saved.OrderId.Value, await FirstLineAsync(s, saved.OrderId.Value));
    }

    private static async Task<PurchaseResult> Receive(Setup s, long order, long line, decimal qty, Guid? key = null, string company = "DEV1", DateOnly? date = null)
    {
        await using var app = s.C.Db.NewApp();
        return await new PurchaseReceiptService(app).ReceiveAsync(new ReceivePurchaseCommand(company, order, line, qty, date ?? Today, key ?? Guid.NewGuid(), "WZ/1", null, s.C.Employee, "magazynier"));
    }

    private static async Task<PurchaseResult> ReverseReceipt(Setup s, long receipt, string? reason = "Pomyłka")
    {
        await using var app = s.C.Db.NewApp();
        return await new PurchaseReceiptService(app).ReverseAsync(new ReversePurchaseReceiptCommand("DEV1", receipt, reason, s.C.Employee, "magazynier"));
    }

    private static async Task<decimal> ReceivedAsync(Setup s, long line)
    {
        await using var app = s.C.Db.NewApp();
        return (await app.PurchOrderLines.AsNoTracking().SingleAsync(l => l.RecId == line)).QtyRecieved ?? 0m;
    }

    private static async Task<long> ReceiptIdAsync(Setup s, int index = 0)
    {
        await using var app = s.C.Db.NewApp();
        return await app.PurchOrderReceipts.AsNoTracking().OrderBy(r => r.RecId).Skip(index).Select(r => r.RecId).FirstAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Partial_receipt_leaves_the_rest_open_and_does_not_touch_sales(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var (order, line) = await ConfirmedPurchaseAsync(s);
        Assert.Equal(WorkOrderOutcome.Ok, (await Receive(s, order, line, 4m)).Outcome);

        await using var r = db.NewApp();
        var l = await r.PurchOrderLines.AsNoTracking().SingleAsync(x => x.RecId == line);
        Assert.Equal((10m, 4m, 6m), (l.QtyOrdered!.Value, l.QtyRecieved!.Value, l.QtyOrdered.Value - l.QtyCancelled - l.QtyRecieved.Value));
        var receipt = await r.PurchOrderReceipts.AsNoTracking().SingleAsync();
        Assert.Equal((4m, "WZ/1", "magazynier", "DEV1"), (receipt.Qty, receipt.DocumentRef, receipt.ReceivedByAccount, receipt.DataAreaId));
        // sprzedaż bez zmian: brak wykonania klientowi i dokumentu rozliczenia, zamówienie sprzedaży nietknięte
        Assert.Equal((0, 0), (await r.SalesFulfillments.CountAsync(), await r.SettlementDrafts.CountAsync()));
        Assert.Equal(0, await r.SalesInvoiceTables.CountAsync());
        Assert.Equal(2m, (await r.SalesOrderLines.AsNoTracking().SingleAsync(x => x.RecId == s.SourceLine)).Qty);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Over_receipt_wrong_state_company_and_repeated_key_are_handled(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var (order, line) = await ConfirmedPurchaseAsync(s);
        var key = Guid.NewGuid();
        Assert.Equal(WorkOrderOutcome.Ok, (await Receive(s, order, line, 7m, key)).Outcome);
        Assert.Equal(WorkOrderOutcome.Repeated, (await Receive(s, order, line, 7m, key)).Outcome);   // ponowienie nie dubluje
        Assert.Equal(7m, await ReceivedAsync(s, line));

        var over = await Receive(s, order, line, 3.5m);
        Assert.Equal(WorkOrderOutcome.Invalid, over.Outcome);
        Assert.Contains("Nadprzyjęcie", over.Errors.Single());
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, order, line, 0m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, order, line, 0.00001m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, order, line, 1m, date: Today.AddDays(5))).Outcome);
        Assert.Equal(WorkOrderOutcome.NotFound, (await Receive(s, order, line, 1m, company: "DEV2")).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, order, line + 999, 1m)).Outcome);
        Assert.Equal(7m, await ReceivedAsync(s, line));

        // inne zamówienie: pozycja obca; robocze i w zmianie warunków nie przyjmuje
        var draft = (await Save(s, Header(s), new[] { Line(s, 5m) })).OrderId!.Value;
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, draft, await FirstLineAsync(s, draft), 1m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, draft, line, 1m)).Outcome);
        Assert.True((await Act(s, order, "Reopen", "zmiana ceny")).Success);
        Assert.Contains("potwierdzonego", (await Receive(s, order, line, 1m)).Errors.Single());
        Assert.Equal(7m, await ReceivedAsync(s, line));
        await using var r = db.NewApp();
        Assert.Equal(1, await r.PurchOrderReceipts.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_receipts_cannot_exceed_the_ordered_quantity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var (order, line) = await ConfirmedPurchaseAsync(s);
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Receive(s, order, line, 2m)));
        Assert.Equal(5, results.Count(x => x.Outcome == WorkOrderOutcome.Ok));
        Assert.Equal(3, results.Count(x => x.Outcome == WorkOrderOutcome.Invalid));
        Assert.Equal(10m, await ReceivedAsync(s, line));
        await using var r = db.NewApp();
        Assert.Equal(10m, await r.PurchOrderReceipts.SumAsync(x => x.Qty));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Reversal_frees_the_quantity_once_and_keeps_the_history(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var (order, line) = await ConfirmedPurchaseAsync(s);
        await Receive(s, order, line, 4m);
        await Receive(s, order, line, 3m);
        var first = await ReceiptIdAsync(s);

        Assert.Equal(WorkOrderOutcome.Invalid, (await ReverseReceipt(s, first, "  ")).Outcome);
        Assert.Equal(WorkOrderOutcome.NotFound, (await ReverseReceipt(s, first + 999)).Outcome);
        Assert.Equal(WorkOrderOutcome.Ok, (await ReverseReceipt(s, first)).Outcome);
        Assert.Equal(WorkOrderOutcome.Repeated, (await ReverseReceipt(s, first)).Outcome);   // jednorazowe
        Assert.Equal(3m, await ReceivedAsync(s, line));

        // zwolnioną ilość można przyjąć ponownie, ale dziennik zachowuje oba wpisy
        Assert.Equal(WorkOrderOutcome.Ok, (await Receive(s, order, line, 7m)).Outcome);
        Assert.Equal(10m, await ReceivedAsync(s, line));
        await using var r = db.NewApp();
        Assert.Equal(3, await r.PurchOrderReceipts.CountAsync());
        var reversal = await r.PurchOrderReceiptReversals.AsNoTracking().SingleAsync();
        Assert.Equal((first, "Pomyłka", "magazynier"), (reversal.ReceiptRecId, reversal.Reason, reversal.ReversedByAccount));

        // równoległe odwrócenia tego samego przyjęcia: tylko jedno zmienia ilość
        var second = await ReceiptIdAsync(s, 1);
        var parallel = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ReverseReceipt(s, second)));
        Assert.Equal(1, parallel.Count(x => x.Outcome == WorkOrderOutcome.Ok));
        Assert.Equal(7m, await ReceivedAsync(s, line));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Receipts_cancellation_and_database_constraints_stay_consistent(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var (order, line) = await ConfirmedPurchaseAsync(s);
        await Receive(s, order, line, 4m);
        Assert.True((await Act(s, order, "CancelRemainder", "rezygnacja", line, 6m)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, order, line, 1m)).Outcome);        // nic nie zostało
        var receipt = await ReceiptIdAsync(s);
        Assert.True((await ReverseReceipt(s, receipt)).Success);                                     // odwrócenie nie łamie ograniczenia
        Assert.Equal(0m, await ReceivedAsync(s, line));
        Assert.Equal(WorkOrderOutcome.Ok, (await Receive(s, order, line, 4m)).Outcome);               // zwolnione 4 z (10 − 6)
        Assert.Equal(WorkOrderOutcome.Invalid, (await Receive(s, order, line, 1m)).Outcome);

        async Task<string> Sql(string sql)
        {
            await using var c = new NpgsqlConnection(db.ConnectionString);
            await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, c);
            try { await cmd.ExecuteNonQueryAsync(); return "ok"; }
            catch (PostgresException ex) { return ex.ConstraintName ?? ex.MessageText; }
        }
        var insert = $"INSERT INTO erp.\"PurchOrderReceipt\" (\"DataAreaId\",\"PurchOrderRecId\",\"PurchOrderLineRecId\",\"Qty\",\"ReceiptDate\",\"RequestKey\",\"ReceivedDateTime\",\"ReceivedByEmployeeId\",\"ReceivedByAccount\") VALUES ('{{0}}',{order},{line},{{1}},'2026-01-01','{Guid.NewGuid()}',now(),1,'x')";
        Assert.Equal("CK_PurchOrderReceipt_Qty", await Sql(string.Format(insert, "DEV1", "0")));
        Assert.Equal("FK_PurchOrderReceipt_Order", await Sql(string.Format(insert, "DEV2", "1")));      // przyjęcie nie może wskazać zamówienia innej spółki
        var done = await ReceiptIdAsync(s, 1);
        Assert.Equal("UQ_PurchOrderReceiptReversal_Receipt", await Sql($"INSERT INTO erp.\"PurchOrderReceiptReversal\" (\"DataAreaId\",\"ReceiptRecId\",\"Reason\",\"ReversedDateTime\",\"ReversedByEmployeeId\",\"ReversedByAccount\") VALUES ('DEV1',{receipt},'x',now(),1,'x')"));
        Assert.Equal("CK_PurchOrderReceiptReversal_Reason", await Sql($"INSERT INTO erp.\"PurchOrderReceiptReversal\" (\"DataAreaId\",\"ReceiptRecId\",\"Reason\",\"ReversedDateTime\",\"ReversedByEmployeeId\",\"ReversedByAccount\") VALUES ('DEV1',{done},' ',now(),1,'x')"));
        Assert.Contains("PurchOrderLine", await Sql($"UPDATE erp.\"PurchOrderLine\" SET \"QtyRecieved\" = 11 WHERE \"RecId\" = {line}"));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_measures_separate_commitment_from_receipt_without_cost_or_margin(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var (order, line) = await ConfirmedPurchaseAsync(s);          // 10 × 5 = 50
        await Receive(s, order, line, 4m);
        Assert.True((await Act(s, order, "CancelRemainder", "mniej", line, 2m)).Success);

        await using var app = db.NewApp();
        var rows = await new PurchaseReceiptService(app).MeasuresAsync("DEV1", s.Project);
        var row = Assert.Single(rows);
        Assert.Equal((10m, 2m, 4m, 4m), (row.OrderedQty, row.CancelledQty, row.ReceivedQty, row.OpenQty));
        Assert.Equal(20m, row.OpenCommitment);                         // 4 × 5: otwarte zobowiązanie, nie koszt
        Assert.Equal(40m, row.OrderedCommitment);                      // (10 − 2) × 5
        Assert.Empty(await new PurchaseReceiptService(app).MeasuresAsync("DEV2", s.Project));   // inna spółka
        Assert.Empty(typeof(PurchaseMeasureRow).GetProperties().Where(p => p.Name.Contains("Margin") || p.Name.Contains("Cost")));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_measures_take_commitment_from_the_latest_confirmation_not_from_drafts_or_pending_changes(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        async Task<PurchaseMeasureRow> Measure()
        {
            await using var app = db.NewApp();
            return Assert.Single(await new PurchaseReceiptService(app).MeasuresAsync("DEV1", s.Project));
        }

        // 1. Szkic bez potwierdzenia: tylko plan, zero zobowiązania.
        var saved = await Save(s, Header(s), new[] { Line(s, 8m) });                     // 8 × 5 = 40
        Assert.True(saved.Success, string.Join(";", saved.Errors));
        var order = saved.OrderId!.Value;
        var line = await FirstLineAsync(s, order);
        var draft = await Measure();
        Assert.Equal((0m, 0m, 0m, 40m, 0m), (draft.OrderedQty, draft.OrderedCommitment, draft.OpenCommitment, draft.PlannedValue, draft.PendingChangeValue));

        // 2. Potwierdzenie: zobowiązanie z migawki, plan znika.
        Assert.True((await Confirm(s, order)).Success);
        var confirmed = await Measure();
        Assert.Equal((8m, 40m, 40m, 0m, 0m), (confirmed.OrderedQty, confirmed.OrderedCommitment, confirmed.OpenCommitment, confirmed.PlannedValue, confirmed.PendingChangeValue));

        // 3. Zmiana ceny i ilości bez potwierdzenia: zobowiązanie bez zmian, różnica jako zmiana w przygotowaniu.
        Assert.True((await Act(s, order, "Reopen", "nowa cena")).Success);
        var revised = await Save(s, Header(s), new[] { Line(s, 10m, lineId: line, price: 6m) }, order, await VersionOf(s, order));   // 10 × 6 = 60
        Assert.True(revised.Success, string.Join(";", revised.Errors));
        var pending = await Measure();
        Assert.Equal((8m, 40m, 40m, 0m, 20m), (pending.OrderedQty, pending.OrderedCommitment, pending.OpenCommitment, pending.PlannedValue, pending.PendingChangeValue));

        // Anulowanie części w trakcie zmiany działa od razu na obowiązujące zobowiązanie (8 potwierdzonych − 1).
        Assert.True((await Act(s, order, "CancelRemainder", "mniej", line, 1m)).Success);
        var cancelledDuringRevision = await Measure();
        Assert.Equal((1m, 35m, 35m), (cancelledDuringRevision.CancelledQty, cancelledDuringRevision.OrderedCommitment, cancelledDuringRevision.OpenCommitment));

        // 4. Nowe potwierdzenie: obowiązują nowe warunki (10 × 6), zmiana w przygotowaniu znika, anulowanie zostaje.
        Assert.True((await Confirm(s, order)).Success);
        var reconfirmed = await Measure();
        Assert.Equal((10m, 1m, 54m, 54m, 0m), (reconfirmed.OrderedQty, reconfirmed.CancelledQty, reconfirmed.OrderedCommitment, reconfirmed.OpenCommitment, reconfirmed.PendingChangeValue));

        // 5. Przyjęcie i anulowanie części: otwarte zobowiązanie maleje, łączne pomija tylko anulowaną część.
        Assert.Equal(WorkOrderOutcome.Ok, (await Receive(s, order, line, 2m)).Outcome);
        Assert.True((await Act(s, order, "CancelRemainder", "jeszcze mniej", line, 3m)).Success);
        var final = await Measure();
        Assert.Equal((10m, 4m, 2m, 4m), (final.OrderedQty, final.CancelledQty, final.ReceivedQty, final.OpenQty));
        Assert.Equal(24m, final.OpenCommitment);      // 4 × 6
        Assert.Equal(36m, final.OrderedCommitment);   // (10 − 4) × 6
        Assert.Equal((0m, 0m), (final.PlannedValue, final.PendingChangeValue));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_receipt_and_reversal_need_their_own_rights(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var c = s.C;
        var (order, line) = await ConfirmedPurchaseAsync(s);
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
            sv.AddDbContext<TContext>(x => x.UseNpgsql(db.ConnectionString, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
        }
        using var factory = new AppFactory(configure: sv => { Npgsql<AuthDbContext>(sv, "auth"); Npgsql<AppDbContext>(sv, "erp"); });
        var account = await factory.SeedUserAsync(user, Pwd, "Magazyn");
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
        Dictionary<string, string> ReceiveForm(string qty) => new()
        {
            ["__RequestVerificationToken"] = token, ["id"] = order.ToString(), ["lineId"] = line.ToString(), ["qty"] = qty, ["requestKey"] = Guid.NewGuid().ToString(), ["documentRef"] = "WZ/9"
        };

        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/PurchOrders/Receive", ReceiveForm("3"))).StatusCode);
        await Grant(OperationRights.PurchaseReceiptRegister);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/PurchOrders/Receive", ReceiveForm("3"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/PurchOrders/Receive", ReceiveForm("30"))).StatusCode);   // nadprzyjęcie
        Assert.Equal(3m, await ReceivedAsync(s, line));
        var details = WebUtility.HtmlDecode(await client.GetStringAsync($"/PurchOrders/Details/{order}?company=DEV1"));
        Assert.Contains("przyjęcie poz. 1: 3", details);

        var receipt = await ReceiptIdAsync(s);
        var reverse = new Dictionary<string, string> { ["__RequestVerificationToken"] = token, ["id"] = order.ToString(), ["receiptId"] = receipt.ToString(), ["reason"] = "Błąd" };
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/PurchOrders/ReverseReceipt", reverse)).StatusCode);       // odwrócenie to osobne prawo
        await Grant(OperationRights.PurchaseReceiptReverse);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/PurchOrders/ReverseReceipt", reverse)).StatusCode);
        Assert.Equal(0m, await ReceivedAsync(s, line));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/PurchOrders/ProjectMeasures?projectId={s.Project}&company=DEV2")).StatusCode);
        var measures = WebUtility.HtmlDecode(await client.GetStringAsync($"/PurchOrders/ProjectMeasures?projectId={s.Project}&company=DEV1"));
        Assert.Contains("Zobowiązanie otwarte", measures);
        Assert.Contains("Plan bez potwierdzenia", measures);
        Assert.Contains("Zmiana w przygotowaniu", measures);
        Assert.Contains("Kartoteka", measures);
    }

    private static async Task<IReadOnlyList<PurchaseMeasureRow>> MeasuresOf(Setup s, long project)
    {
        await using var app = s.C.Db.NewApp();
        return await new PurchaseReceiptService(app).MeasuresAsync("DEV1", project);
    }

    /// <summary>Druga kartoteka w jednostce kg (jak w teście grupowania z #181).</summary>
    private static async Task<(long Item, string Code, string Unit)> SecondItemAsync(Setup s)
    {
        await using var seed = s.C.Db.NewApp();
        var original = await seed.InventTables.AsNoTracking().SingleAsync(i => i.RecId == s.C.Item);
        var kg = new UnitTable { UnitId = "kg", UnitName = "Kilogram", IsActive = true };
        seed.Add(kg);
        await seed.SaveChangesAsync();
        var other = new InventTable
        {
            DataAreaId = "DEV1", ItemKind = original.ItemKind, FulfillmentMethod = original.FulfillmentMethod, ItemId = "PUR-MASS", ItemName = "Materiał masowy", IsActive = true, UnitId = kg.RecId,
            CurrencyId = original.CurrencyId, VendorId = original.VendorId, InventGroupId = original.InventGroupId,
            InventTypeId = original.InventTypeId, PackQty = 1m
        };
        seed.Add(other);
        await seed.SaveChangesAsync();
        return (other.RecId, "PUR-MASS", "kg");
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Revision_cancels_only_the_open_part_of_the_last_confirmed_terms(string variable)
    {
        // Przeniesione z #182 (review Codexa 98e84d9): w rewizji anulowanie reszty ogranicza obowiązujący, ostatnio potwierdzony
        // zakres, a nie roboczą, jeszcze niepotwierdzoną ilość; nowa pozycja rewizji nie ma czego anulować.
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var saved = await Save(s, Header(s), new[] { Line(s, 10m) });
        Assert.True(saved.Success, string.Join(";", saved.Errors));
        var order = saved.OrderId!.Value;
        var line = await FirstLineAsync(s, order);
        Assert.True((await Confirm(s, order)).Success);
        Assert.True((await Receive(s, order, line, 4m)).Success);
        Assert.True((await Act(s, order, "Reopen", "nowe warunki")).Success);
        // Rewizja zwiększa ilość do 20 i dodaje pozycję, ale obowiązuje nadal potwierdzone 10 (przyjęto 4, otwarte 6).
        var changed = await Save(s, Header(s), new[] { Line(s, 20m, lineId: line, price: 8m), Line(s, 3m) }, orderId: order, version: await VersionOf(s, order));
        Assert.True(changed.Success, string.Join(";", changed.Errors));

        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, order, "CancelRemainder", "za dużo", line, 7m)).Outcome);
        long newLine;
        await using (var read = db.NewApp())
            newLine = await read.PurchOrderLines.Where(l => l.PurchOrderId == order && l.RecId != line).Select(l => l.RecId).SingleAsync();
        var unconfirmed = await Act(s, order, "CancelRemainder", "nowa pozycja", newLine, 1m);
        Assert.Equal(WorkOrderOutcome.Invalid, unconfirmed.Outcome);
        Assert.Contains("nie została jeszcze potwierdzona", Assert.Single(unconfirmed.Errors));
        Assert.True((await Act(s, order, "CancelRemainder", "zmniejszenie", line, 6m)).Success);   // dokładnie otwarta reszta potwierdzenia

        await using var verify = db.NewApp();
        var lines = await verify.PurchOrderLines.AsNoTracking().Where(l => l.PurchOrderId == order).ToDictionaryAsync(l => l.RecId, l => l.QtyCancelled);
        Assert.Equal((6m, 0m), (lines[line], lines[newLine]));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_measures_do_not_add_quantities_of_distinct_items_and_units(string variable)
    {
        // Przeniesione z #181 (Codex): różne kartoteki i jednostki nie są sumowane.
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        string firstCode, firstUnit;
        await using (var read = db.NewApp())
        {
            var original = await read.InventTables.AsNoTracking().SingleAsync(i => i.RecId == s.C.Item);
            firstCode = original.ItemId;
            firstUnit = (await read.UnitTables.SingleAsync(u => u.RecId == original.UnitId)).UnitId;
        }
        var (otherId, _, _) = await SecondItemAsync(s);

        var saved = await Save(s, Header(s), new[] { Line(s, 10m), Line(s, 20m) with { ItemId = otherId } });
        Assert.True(saved.Success, string.Join(";", saved.Errors));
        Assert.True((await Confirm(s, saved.OrderId!.Value)).Success);

        var rows = await MeasuresOf(s, s.Project);
        Assert.Equal(2, rows.Count);
        var first = Assert.Single(rows, r => r.Item == firstCode && r.Unit == firstUnit);
        var second = Assert.Single(rows, r => r.Item == "PUR-MASS" && r.Unit == "kg");
        Assert.Equal((10m, 20m), (first.OrderedQty, second.OrderedQty));
        Assert.Equal((50m, 100m), (first.OrderedCommitment, second.OrderedCommitment));
        Assert.Equal(first.Currency, second.Currency);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_measures_keep_the_unit_recorded_by_each_confirmation(string variable)
    {
        // Review #181 (Codex): ten sam towar potwierdzony w dwóch utrwalonych jednostkach to dwa wiersze miar,
        // a nie suma; późniejsza zmiana jednostki na kartotece nie przepisuje jednostki historycznego potwierdzenia.
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        await SecondItemAsync(s); // słownik z jednostką "kg"
        string code, firstUnit; long kg;
        await using (var read = db.NewApp())
        {
            var item = await read.InventTables.AsNoTracking().SingleAsync(i => i.RecId == s.C.Item);
            code = item.ItemId;
            firstUnit = (await read.UnitTables.SingleAsync(u => u.RecId == item.UnitId)).UnitId;
            kg = await read.UnitTables.Where(u => u.UnitId == "kg").Select(u => u.RecId).SingleAsync();
        }
        Assert.NotEqual("kg", firstUnit);

        var before = await Save(s, Header(s), new[] { Line(s, 10m) });
        Assert.True(before.Success && (await Confirm(s, before.OrderId!.Value)).Success);
        await using (var sql = new NpgsqlConnection(db.ConnectionString))
        {
            await sql.OpenAsync();
            await new NpgsqlCommand($"""UPDATE erp."InventTable" SET "UnitId" = {kg} WHERE "RecId" = {s.C.Item}""", sql).ExecuteNonQueryAsync();
        }
        var after = await Save(s, Header(s), new[] { Line(s, 4m) });
        Assert.True(after.Success && (await Confirm(s, after.OrderId!.Value)).Success);

        var rows = (await MeasuresOf(s, s.Project)).Where(r => r.Item == code).ToList();
        Assert.Equal(2, rows.Count);
        Assert.Equal(10m, Assert.Single(rows, r => r.Unit == firstUnit).OrderedQty);
        Assert.Equal(4m, Assert.Single(rows, r => r.Unit == "kg").OrderedQty);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Revision_moving_project_currency_and_item_keeps_the_commitment_under_the_confirmed_keys(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var projectB = await db.AddProjectAsync("DEV1", "P-B", s.C.F.Cust1);
        long eur;
        string baseCurrency, firstCode, firstUnit;
        await using (var seed = db.NewApp())
        {
            (await seed.ProjTables.SingleAsync(p => p.RecId == projectB)).IsActive = true;
            var currency = new CurrencyTable { CurrencyCode = "EUR", CurrencyName = "Euro", IsActive = true };
            seed.Add(currency);
            await seed.SaveChangesAsync();
            eur = currency.RecId;
            baseCurrency = (await seed.CurrencyTables.SingleAsync(c => c.RecId == db.Currency)).CurrencyCode;
            var original = await seed.InventTables.AsNoTracking().SingleAsync(i => i.RecId == s.C.Item);
            firstCode = original.ItemId;
            firstUnit = (await seed.UnitTables.SingleAsync(u => u.RecId == original.UnitId)).UnitId;
        }
        var (itemY, codeY, unitY) = await SecondItemAsync(s);

        // Potwierdzenie: projekt A, waluta bazowa, kartoteka X, 8 × 5 = 40.
        var order = (await Save(s, Header(s), new[] { Line(s, 8m) })).OrderId!.Value;
        Assert.True((await Confirm(s, order)).Success);
        var line = await FirstLineAsync(s, order);

        // Zmiana warunków bez potwierdzenia: projekt B, EUR, kartoteka Y, 10 × 6 = 60.
        Assert.True((await Act(s, order, "Reopen", "zmiana dostawy")).Success);
        var moved = await Save(s, new PurchaseHeaderInput(s.Vendor, projectB, eur, Today.AddDays(14), "Zakup materiału", null),
            new[] { Line(s, 10m, lineId: line, price: 6m) with { ItemId = itemY } }, order, await VersionOf(s, order));
        Assert.True(moved.Success, string.Join(";", moved.Errors));

        // Projekt A nadal ma zobowiązanie z potwierdzenia, a zmiana w przygotowaniu odejmuje je pod starym kluczem.
        var a = Assert.Single(await MeasuresOf(s, s.Project));
        Assert.Equal((baseCurrency, firstCode, firstUnit), (a.Currency, a.Item, a.Unit));
        Assert.Equal((8m, 8m, 40m, 40m), (a.OrderedQty, a.OpenQty, a.OrderedCommitment, a.OpenCommitment));
        Assert.Equal((0m, -40m), (a.PlannedValue, a.PendingChangeValue));
        // Projekt B nie ma zobowiązania; propozycja pojawia się pod nowym kluczem (EUR, Y, kg).
        var b = Assert.Single(await MeasuresOf(s, projectB));
        Assert.Equal(("EUR", codeY, unitY), (b.Currency, b.Item, b.Unit));
        Assert.Equal((0m, 0m, 0m), (b.OrderedQty, b.OrderedCommitment, b.OpenCommitment));
        Assert.Equal(60m, b.PendingChangeValue);

        // Po potwierdzeniu zobowiązanie przechodzi do projektu B w EUR i kartotece Y.
        Assert.True((await Confirm(s, order)).Success);
        Assert.Empty(await MeasuresOf(s, s.Project));
        b = Assert.Single(await MeasuresOf(s, projectB));
        Assert.Equal(("EUR", codeY, unitY), (b.Currency, b.Item, b.Unit));
        Assert.Equal((10m, 60m, 60m, 0m), (b.OrderedQty, b.OrderedCommitment, b.OpenCommitment, b.PendingChangeValue));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Cancelling_in_revision_is_limited_to_the_open_part_of_the_last_confirmation(string variable)
    {
        // Regresja przeniesiona z #182 (Codex).
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        var order = (await Save(s, Header(s), new[] { Line(s, 10m) })).OrderId!.Value;
        var line = await FirstLineAsync(s, order);
        Assert.True((await Confirm(s, order)).Success);
        Assert.True((await Receive(s, order, line, 4m)).Success);
        Assert.True((await Act(s, order, "Reopen", "nowe warunki")).Success);
        var changed = await Save(s, Header(s), new[] { Line(s, 20m, lineId: line, price: 8m), Line(s, 3m) }, order, await VersionOf(s, order));
        Assert.True(changed.Success, string.Join(";", changed.Errors));

        // Potwierdzono 10, przyjęto 4: anulować można najwyżej 6, choć propozycja ma 20; nowej pozycji nie można anulować.
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, order, "CancelRemainder", "za dużo", line, 7m)).Outcome);
        long newLine;
        await using (var read = db.NewApp())
            newLine = await read.PurchOrderLines.Where(l => l.PurchOrderId == order && l.RecId != line).Select(l => l.RecId).SingleAsync();
        Assert.Equal(WorkOrderOutcome.Invalid, (await Act(s, order, "CancelRemainder", "nowa pozycja", newLine, 1m)).Outcome);
        Assert.True((await Act(s, order, "CancelRemainder", "zmniejszenie", line, 2m)).Success);

        var row = Assert.Single(await MeasuresOf(s, s.Project));
        Assert.Equal((10m, 2m, 4m, 4m), (row.OrderedQty, row.CancelledQty, row.ReceivedQty, row.OpenQty));
        Assert.Equal((40m, 20m), (row.OrderedCommitment, row.OpenCommitment));
    }

    private static async Task<PurchaseDemand> DemandOf(Setup s)
    {
        await using var app = s.C.Db.NewApp();
        return (await new PurchaseOrderService(app, new NumberSequenceService(app)).DemandAsync("DEV1", s.Project)).Single(d => d.SalesOrderLineId == s.SourceLine);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Revision_keeps_the_confirmed_demand_reservation_until_it_is_confirmed_again(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        // Zapotrzebowanie 2; zakup 1 potwierdzony na 2.
        var first = (await Save(s, Header(s), new[] { Line(s, 2m, s.SourceLine) })).OrderId!.Value;
        Assert.True((await Confirm(s, first)).Success);
        var line = await FirstLineAsync(s, first);

        // Zmiana warunków zmniejsza propozycję do 1, ale potwierdzone 2 nadal obowiązuje: drugi zakup na 1 jest odrzucony.
        Assert.True((await Act(s, first, "Reopen", "mniej")).Success);
        Assert.True((await Save(s, Header(s), new[] { Line(s, 1m, s.SourceLine, lineId: line) }, first, await VersionOf(s, first))).Success);
        Assert.Equal(2m, (await DemandOf(s)).Assigned);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m, s.SourceLine) })).Outcome);
        // Usunięcie źródła z propozycji także nie zwalnia potwierdzonej ilości.
        Assert.True((await Save(s, Header(s), new[] { Line(s, 1m, lineId: line) }, first, await VersionOf(s, first))).Success);
        Assert.Equal(2m, (await DemandOf(s)).Assigned);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 1m, s.SourceLine) })).Outcome);
        Assert.True((await Save(s, Header(s), new[] { Line(s, 1m, s.SourceLine, lineId: line) }, first, await VersionOf(s, first))).Success);

        // Po potwierdzeniu 1 zwalnia się 1: drugi zakup przechodzi, a kolejne zwiększenie pierwszego już nie.
        Assert.True((await Confirm(s, first)).Success);
        Assert.Equal(1m, (await DemandOf(s)).Assigned);
        Assert.True((await Save(s, Header(s), new[] { Line(s, 1m, s.SourceLine) })).Success);
        Assert.True((await Act(s, first, "Reopen", "więcej")).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Save(s, Header(s), new[] { Line(s, 2m, s.SourceLine, lineId: line) }, first, await VersionOf(s, first))).Outcome);
        Assert.Equal(2m, (await DemandOf(s)).Assigned);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Purchase_save_refuses_a_source_whose_sales_order_was_reopened_while_it_waited_for_the_lock(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var s = await SetupAsync2(db);
        long salesOrder, revision;
        await using (var read = db.NewApp())
        {
            salesOrder = await read.SalesOrderLines.Where(l => l.RecId == s.SourceLine).Select(l => l.SalesOrderId).SingleAsync();
            revision = await read.SalesOrderStatuses.Where(st => st.StatusCode == OrderStatusCodes.Revision).Select(st => st.RecId).SingleAsync();
        }

        // Inna sesja trzyma blokadę zamówienia sprzedaży i otwiera je do zmiany warunków; zapis zakupu przeszedł walidację
        // wstępną (zamówienie było potwierdzone) i czeka na blokadę.
        await using var other = new NpgsqlConnection(db.ConnectionString);
        await other.OpenAsync();
        await using var tx = await other.BeginTransactionAsync();
        await using (var cmd = new NpgsqlCommand("""SELECT 1 FROM erp."SalesOrder" WHERE "RecId" = @id FOR UPDATE""", other, tx))
        {
            cmd.Parameters.AddWithValue("id", salesOrder);
            await cmd.ExecuteNonQueryAsync();
        }
        await using (var cmd = new NpgsqlCommand("""UPDATE erp."SalesOrder" SET "SalesOrderStatus" = @st WHERE "RecId" = @id""", other, tx))
        {
            cmd.Parameters.AddWithValue("st", revision);
            cmd.Parameters.AddWithValue("id", salesOrder);
            await cmd.ExecuteNonQueryAsync();
        }
        var save = Save(s, Header(s), new[] { Line(s, 1m, s.SourceLine) });
        await Task.Delay(700);
        Assert.False(save.IsCompleted, "Zapis zakupu nie czekał na blokadę zamówienia sprzedaży.");
        await tx.CommitAsync();

        // Po zwolnieniu blokady zapis widzi zmieniony stan: komunikat zamiast błędu 500.
        var result = await save;
        Assert.Equal(WorkOrderOutcome.Invalid, result.Outcome);
        Assert.Contains(result.Errors, e => e.Contains("nie jest już dostępne"));
        await using var verify = db.NewApp();
        Assert.False(await verify.PurchOrders.AnyAsync());
    }
}
