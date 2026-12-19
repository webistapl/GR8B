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

/// <summary>US-025 / TSK-049, TSK-050: raportowanie wykonania produkcji, braki, nadwyżka i odwrócenia.</summary>
public partial class PostgreSqlProductionTests
{
    private static async Task<(long Order, long Op1, long Op2)> ReleasedAsync(Prod p, decimal qty = 10m, long? source = null)
    {
        var order = (await Create(p, qty: qty, source: source, ops: Ops)).Id!.Value;
        Assert.True((await Do(p, order, ProductionAction.Plan)).Success);
        Assert.True((await Do(p, order, ProductionAction.Release)).Success);
        await using var r = p.S.C.Db.NewApp();
        var ops = await r.ProductionOrderOperations.AsNoTracking().Where(o => o.ProductionOrderRecId == order).OrderBy(o => o.OperationNo).Select(o => o.RecId).ToListAsync();
        return (order, ops[0], ops[1]);
    }

    private static async Task<ProductionResult> Op(Prod p, long order, long op, decimal hours = 2m, bool final = false, Guid? key = null, string company = "DEV1")
    {
        await using var app = p.S.C.Db.NewApp();
        return await new ProductionExecutionService(app).ReportOperationAsync(new ReportOperationCommand(company, order, op, Today, hours, final, null, key ?? Guid.NewGuid(), p.S.C.Employee, "wykonawca"));
    }

    private static async Task<ProductionResult> Out(Prod p, long order, decimal good, decimal scrap = 0m, string? reason = null, Guid? key = null, string company = "DEV1")
    {
        await using var app = p.S.C.Db.NewApp();
        return await new ProductionExecutionService(app).ReportOutputAsync(new ReportOutputCommand(company, order, Today, good, scrap, reason, null, key ?? Guid.NewGuid(), p.S.C.Employee, "wykonawca"));
    }

    private static async Task<ProductionResult> Decide(Prod p, long report, bool approve = true, bool surplus = false, string? reason = null, long? employee = null, string account = "kierownik")
    {
        await using var app = p.S.C.Db.NewApp();
        return await new ProductionExecutionService(app).DecideOutputAsync(new DecideOutputCommand("DEV1", report, approve, surplus, reason, employee ?? p.S.C.Employee, account));
    }

    private static async Task<ProductionResult> Reverse(Prod p, long report, bool output, string? reason = "Pomyłka")
    {
        await using var app = p.S.C.Db.NewApp();
        return await new ProductionExecutionService(app).ReverseAsync(new ReverseProductionReportCommand("DEV1", report, output, reason, p.S.C.Employee, "kierownik"));
    }

    private static async Task<long> OutputIdAsync(Prod p, int index = 0)
    {
        await using var r = p.S.C.Db.NewApp();
        return await r.ProductionOutputReports.AsNoTracking().OrderBy(x => x.RecId).Skip(index).Select(x => x.RecId).FirstAsync();
    }

    private static async Task<ProductionSummary> SummaryOf(Prod p, long order)
    {
        await using var r = p.S.C.Db.NewApp();
        return (await new ProductionExecutionService(r).SummaryAsync("DEV1", order))!;
    }

    private static async Task<string> StatusOf(Prod p, long order)
    {
        await using var r = p.S.C.Db.NewApp();
        return (await r.ProductionOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).Status;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Finishing_an_operation_does_not_make_the_product_ready_or_sellable(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, op1, op2) = await ReleasedAsync(p, 2m, p.S.SourceLine);
        Assert.Equal(WorkOrderOutcome.Ok, (await Op(p, order, op1, 2m, final: true)).Outcome);
        Assert.Equal(WorkOrderOutcome.Ok, (await Op(p, order, op2, 3.5m, final: true)).Outcome);
        Assert.Equal(ProductionStatuses.Started, await StatusOf(p, order));            // pierwsze zgłoszenie rozpoczyna zlecenie

        var s = await SummaryOf(p, order);
        Assert.Equal((0m, 0m, 2m), (s.ApprovedGood, s.PendingGood, s.RemainingQty));  // wszystkie operacje gotowe, wyrób nie
        Assert.All(s.Operations, o => Assert.True(o.Done));
        Assert.Equal(new[] { 2m, 3.5m }, s.Operations.Select(o => o.ReportedHours));
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(p, order, ProductionAction.Complete)).Outcome);   // brak wyniku: nie zakończysz

        // wynik zatwierdzony i zakończona produkcja nadal nie tworzą ilości do rozliczenia sprzedaży
        var good = await Out(p, order, 2m);
        Assert.True(good.Success);
        Assert.True((await Decide(p, await OutputIdAsync(p))).Success);
        Assert.True((await Do(p, order, ProductionAction.Complete)).Success);
        await using var r = db.NewApp();
        Assert.Equal((0, 0), (await r.SalesFulfillments.CountAsync(), await r.SettlementDrafts.CountAsync()));
        var salesOrder = await r.SalesOrderLines.AsNoTracking().Where(l => l.RecId == p.S.SourceLine).Select(l => l.SalesOrderId).SingleAsync();
        Assert.Empty(await new SettlementDraftService(r, new NumberSequenceService(r)).SettleableAsync("DEV1", salesOrder));   // OP03-C: brak dostawy → 0 do rozliczenia
        Assert.Equal(ProductionStatuses.Completed, await StatusOf(p, order));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Output_is_approved_by_a_manager_with_author_date_and_history_and_scrap_needs_a_reason(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, _, _) = await ReleasedAsync(p);
        Assert.Contains("przyczyny", (await Out(p, order, 5m, 1m)).Errors.Single());          // braki bez przyczyny
        Assert.Equal(WorkOrderOutcome.Invalid, (await Out(p, order, 0m, 0m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Out(p, order, -1m)).Outcome);
        var key = Guid.NewGuid();
        Assert.True((await Out(p, order, 6m, 1m, "pęknięcie", key)).Success);
        Assert.Equal(WorkOrderOutcome.Repeated, (await Out(p, order, 6m, 1m, "pęknięcie", key)).Outcome);   // ponowienie nie dubluje
        Assert.Equal((0m, 6m), ((await SummaryOf(p, order)).ApprovedGood, (await SummaryOf(p, order)).PendingGood));   // przed zatwierdzeniem nie liczy się

        var id = await OutputIdAsync(p);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Decide(p, id, approve: false, reason: " ")).Outcome);
        Assert.True((await Decide(p, id)).Success);
        Assert.Equal(WorkOrderOutcome.Repeated, (await Decide(p, id)).Outcome);             // decyzja jest jednorazowa
        await using var r = db.NewApp();
        var rep = await r.ProductionOutputReports.AsNoTracking().SingleAsync();
        Assert.Equal((ProductionReportStatuses.Approved, "wykonawca", "kierownik", 6m, 1m), (rep.Status, rep.ReportedByAccount, rep.DecidedByAccount, rep.GoodQty, rep.ScrapQty));
        Assert.NotNull(rep.DecidedDateTime);
        Assert.Equal(Today, rep.ReportDate);
        var s = await SummaryOf(p, order);
        Assert.Equal((6m, 1m, 4m), (s.ApprovedGood, s.ApprovedScrap, s.RemainingQty));

        // odrzucone zgłoszenie nie liczy się, ale zostaje w dzienniku
        var bad = await Out(p, order, 1m);
        Assert.True((await Decide(p, await OutputIdAsync(p, 1), approve: false, reason: "zły pomiar")).Success);
        Assert.Equal(6m, (await SummaryOf(p, order)).ApprovedGood);
        Assert.Equal(2, await r.ProductionOutputReports.CountAsync());
        Assert.True(bad.Success);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Surplus_needs_an_explicit_decision_and_reversal_keeps_the_history_consistent(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, op1, _) = await ReleasedAsync(p, 10m);
        await Out(p, order, 8m);
        await Out(p, order, 5m);
        Assert.True((await Decide(p, await OutputIdAsync(p, 0))).Success);
        var over = await Decide(p, await OutputIdAsync(p, 1));                                 // 8 + 5 > 10
        Assert.Equal(WorkOrderOutcome.Invalid, over.Outcome);
        Assert.Contains("Nadwyżka", over.Errors.Single());
        Assert.Equal(8m, (await SummaryOf(p, order)).ApprovedGood);
        Assert.True((await Decide(p, await OutputIdAsync(p, 1), surplus: true)).Success);
        var s = await SummaryOf(p, order);
        Assert.Equal((13m, 3m, 0m), (s.ApprovedGood, s.SurplusQty, s.RemainingQty));

        // odwrócenie zatwierdzonego wyniku: zwalnia ilość, wpis zostaje; drugi raz nie zmienia nic
        var second = await OutputIdAsync(p, 1);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Reverse(p, second, true, " ")).Outcome);
        Assert.True((await Reverse(p, second, true)).Success);
        Assert.Equal(WorkOrderOutcome.Repeated, (await Reverse(p, second, true)).Outcome);
        s = await SummaryOf(p, order);
        Assert.Equal((8m, 0m, 2m), (s.ApprovedGood, s.SurplusQty, s.RemainingQty));
        await using var r = db.NewApp();
        Assert.Equal(2, await r.ProductionOutputReports.CountAsync());
        Assert.Equal("Pomyłka", (await r.ProductionReportReversals.AsNoTracking().SingleAsync()).Reason);

        // oczekujące zgłoszenie nie podlega odwróceniu; raport operacji odwracany osobno
        await Out(p, order, 1m);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Reverse(p, await OutputIdAsync(p, 2), true)).Outcome);
        Assert.True((await Op(p, order, op1, 2m, final: true)).Success);
        var opReport = await r.ProductionOperationReports.AsNoTracking().Select(x => x.RecId).SingleAsync();
        Assert.True((await Reverse(p, opReport, false)).Success);
        Assert.Equal(0m, (await SummaryOf(p, order)).Operations.Sum(o => o.ReportedHours));
        Assert.DoesNotContain(await SummaryOf(p, order).ContinueWith(t => t.Result.Operations), o => o.Done);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Unreleased_foreign_company_and_foreign_operation_are_rejected(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var draft = (await Create(p, ops: Ops)).Id!.Value;
        long draftOp;
        await using (var r0 = db.NewApp())
            draftOp = await r0.ProductionOrderOperations.AsNoTracking().Where(o => o.ProductionOrderRecId == draft).Select(o => o.RecId).FirstAsync();
        Assert.Equal(WorkOrderOutcome.Invalid, (await Op(p, draft, draftOp)).Outcome);        // utworzone
        Assert.Equal(WorkOrderOutcome.Invalid, (await Out(p, draft, 1m)).Outcome);
        Assert.True((await Do(p, draft, ProductionAction.Plan)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Op(p, draft, draftOp)).Outcome);        // zaplanowane

        var (order, op1, _) = await ReleasedAsync(p);
        Assert.Equal(WorkOrderOutcome.NotFound, (await Op(p, order, op1, company: "DEV2")).Outcome);
        Assert.Equal(WorkOrderOutcome.NotFound, (await Out(p, order, 1m, company: "DEV2")).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Op(p, order, draftOp)).Outcome);        // operacja innego zlecenia
        Assert.Equal(WorkOrderOutcome.Invalid, (await Op(p, order, op1, hours: -1m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Op(p, order, op1, hours: 1.234m)).Outcome);

        // po zakończeniu i zamknięciu wykonanie jest zamknięte; anulowanie zlecenia z wykonaniem odmawia
        await Out(p, order, 10m);
        Assert.Contains("oczekujące", (await Do(p, order, ProductionAction.Complete)).Errors.Single());
        Assert.Contains("zgłoszone wykonanie", (await Do(p, order, ProductionAction.Cancel, "x")).Errors.Single());
        Assert.True((await Decide(p, await OutputIdAsync(p))).Success);
        Assert.True((await Do(p, order, ProductionAction.Complete)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Out(p, order, 1m)).Outcome);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Reverse(p, await OutputIdAsync(p), true)).Outcome);
        Assert.True((await Do(p, order, ProductionAction.Close)).Success);
        Assert.Equal(WorkOrderOutcome.Invalid, (await Do(p, order, ProductionAction.Cancel, "x")).Outcome);
        await using var r = db.NewApp();
        Assert.Equal(new[] { "Create", "Plan", "Release", "Start", "Complete", "Close" }, await r.ProductionOrderStatusChanges.Where(c => c.ProductionOrderRecId == order).OrderBy(c => c.RecId).Select(c => c.Action).ToListAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Shortfall_needs_a_reason_and_parallel_decisions_count_once(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, _, _) = await ReleasedAsync(p, 10m);
        await Out(p, order, 7m);
        Assert.True((await Decide(p, await OutputIdAsync(p))).Success);
        Assert.Contains("niedoborem", (await Do(p, order, ProductionAction.Complete)).Errors.Single());
        Assert.True((await Do(p, order, ProductionAction.Complete, "materiał niedostępny")).Success);
        Assert.Equal("materiał niedostępny", await Reason(p, order));

        var (order2, _, _) = await ReleasedAsync(p, 10m);
        await Out(p, order2, 4m);
        var id = await OutputIdAsync(p, 1);
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Decide(p, id)));
        Assert.Equal(1, results.Count(x => x.Outcome == WorkOrderOutcome.Ok));
        Assert.Equal(4, results.Count(x => x.Outcome == WorkOrderOutcome.Repeated));
        Assert.Equal(4m, (await SummaryOf(p, order2)).ApprovedGood);

        // równoległe zgłoszenia tym samym kluczem dają jeden wpis
        var key = Guid.NewGuid();
        var same = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Out(p, order2, 1m, key: key)));
        Assert.All(same, x => Assert.True(x.Success));
        await using var r = db.NewApp();
        Assert.Equal(1, await r.ProductionOutputReports.CountAsync(x => x.RequestKey == key));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Opposite_or_different_decision_on_a_decided_output_is_a_conflict_not_a_repeat(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var other = await db.AddEmployeeAsync();
        var (order, _, _) = await ReleasedAsync(p, 10m);
        async Task<ProductionOutputReport> Report(long id)
        {
            await using var r = db.NewApp();
            return await r.ProductionOutputReports.AsNoTracking().SingleAsync(x => x.RecId == id);
        }

        // approve -> reject (stary ekran innej osoby): konflikt, zatwierdzenie zostaje
        await Out(p, order, 4m);
        var a = await OutputIdAsync(p, 0);
        Assert.True((await Decide(p, a)).Success);
        var rejectLate = await Decide(p, a, approve: false, reason: "zły pomiar", employee: other, account: "kierownik2");
        Assert.Equal(WorkOrderOutcome.Conflict, rejectLate.Outcome);
        Assert.Contains("zatwierdzone", rejectLate.Errors.Single());
        Assert.Equal(WorkOrderOutcome.Conflict, (await Decide(p, a, employee: other, account: "kierownik2")).Outcome);   // ta sama decyzja innej osoby nie jest jej ponowieniem
        Assert.Equal(WorkOrderOutcome.Conflict, (await Decide(p, a, approve: false, reason: "zły pomiar")).Outcome);     // ten sam decydent, przeciwny kierunek
        Assert.Equal(WorkOrderOutcome.Repeated, (await Decide(p, a)).Outcome);                                           // identyczne ponowienie
        var ra = await Report(a);
        Assert.Equal((ProductionReportStatuses.Approved, "kierownik", (string?)null), (ra.Status, ra.DecidedByAccount, ra.DecisionReason));

        // reject -> approve: konflikt, odrzucenie zostaje i nic nie liczy się do wyniku
        await Out(p, order, 3m);
        var b = await OutputIdAsync(p, 1);
        Assert.True((await Decide(p, b, approve: false, reason: "zły pomiar")).Success);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Decide(p, b, employee: other, account: "kierownik2")).Outcome);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Decide(p, b, approve: false, reason: "inny powód")).Outcome);     // inny powód to inna decyzja
        Assert.Equal(WorkOrderOutcome.Repeated, (await Decide(p, b, approve: false, reason: "zły pomiar")).Outcome);
        Assert.Equal((ProductionReportStatuses.Rejected, "zły pomiar"), ((await Report(b)).Status, (await Report(b)).DecisionReason));
        Assert.Equal(4m, (await SummaryOf(p, order)).ApprovedGood);

        // nadwyżka: ponowienie bez zgody na nadwyżkę nie potwierdza zatwierdzenia z nadwyżką
        await Out(p, order, 8m);
        var c = await OutputIdAsync(p, 2);
        Assert.True((await Decide(p, c, surplus: true)).Success);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Decide(p, c)).Outcome);
        Assert.Equal(WorkOrderOutcome.Repeated, (await Decide(p, c, surplus: true)).Outcome);
        Assert.Equal(2m, (await Report(c)).SurplusQty);

        // odwrócony raport: nawet identyczne ponowienie jest konfliktem (decyzja już nie obowiązuje)
        Assert.True((await Reverse(p, c, true)).Success);
        Assert.Equal(WorkOrderOutcome.Conflict, (await Decide(p, c, surplus: true)).Outcome);

        // dwa równoczesne przeciwne żądania: dokładnie jedno wygrywa, drugie dostaje konflikt, stan zgodny ze zwycięzcą
        await Out(p, order, 1m);
        var d = await OutputIdAsync(p, 3);
        var both = await Task.WhenAll(
            Decide(p, d),
            Decide(p, d, approve: false, reason: "zły pomiar", employee: other, account: "kierownik2"));
        Assert.Equal(1, both.Count(x => x.Outcome == WorkOrderOutcome.Ok));
        Assert.Equal(1, both.Count(x => x.Outcome == WorkOrderOutcome.Conflict));
        var rd = await Report(d);
        var approveWon = both[0].Outcome == WorkOrderOutcome.Ok;
        Assert.Equal(approveWon ? ProductionReportStatuses.Approved : ProductionReportStatuses.Rejected, rd.Status);
        Assert.Equal(approveWon ? "kierownik" : "kierownik2", rd.DecidedByAccount);
        Assert.Equal(approveWon ? 5m : 4m, (await SummaryOf(p, order)).ApprovedGood);
    }

    private static async Task<string?> Reason(Prod p, long order)
    {
        await using var r = p.S.C.Db.NewApp();
        return (await r.ProductionOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).StatusReason;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_constraints_back_the_execution_rules(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, op1, _) = await ReleasedAsync(p);
        await Out(p, order, 3m, 1m, "wada");
        await Op(p, order, op1);
        var output = await OutputIdAsync(p);
        async Task<string> Sql(string sql)
        {
            await using var c = new NpgsqlConnection(db.ConnectionString);
            await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, c);
            try { await cmd.ExecuteNonQueryAsync(); return "ok"; }
            catch (PostgresException ex) { return ex.ConstraintName ?? ex.MessageText; }
        }
        Assert.Equal("CK_ProductionOutputReport_Qty", await Sql($"UPDATE erp.\"ProductionOutputReport\" SET \"GoodQty\" = 0, \"ScrapQty\" = 0 WHERE \"RecId\" = {output}"));
        Assert.Equal("CK_ProductionOutputReport_ScrapReason", await Sql($"UPDATE erp.\"ProductionOutputReport\" SET \"ScrapReason\" = NULL WHERE \"RecId\" = {output}"));
        Assert.Equal("CK_ProductionOutputReport_Decision", await Sql($"UPDATE erp.\"ProductionOutputReport\" SET \"Status\" = 'Approved' WHERE \"RecId\" = {output}"));
        Assert.Equal("CK_ProductionOutputReport_Surplus", await Sql($"UPDATE erp.\"ProductionOutputReport\" SET \"SurplusQty\" = 1 WHERE \"RecId\" = {output}"));
        Assert.Equal("CK_ProductionOperationReport_Hours", await Sql($"UPDATE erp.\"ProductionOperationReport\" SET \"Hours\" = -1 WHERE \"ProductionOrderRecId\" = {order}"));
        Assert.Equal("FK_ProductionOperationReport_Operation", await Sql($"UPDATE erp.\"ProductionOperationReport\" SET \"OperationRecId\" = 999999 WHERE \"ProductionOrderRecId\" = {order}"));
        Assert.Equal("CK_ProductionReportReversal_Target", await Sql("INSERT INTO erp.\"ProductionReportReversal\" (\"DataAreaId\",\"Reason\",\"ReversedDateTime\",\"ReversedByEmployeeId\",\"ReversedByAccount\") VALUES ('DEV1','x',now(),1,'x')"));
        Assert.True((await Decide(p, output)).Success);
        Assert.True((await Reverse(p, output, true)).Success);
        Assert.Equal("UQ_ProductionReportReversal_Output", await Sql($"INSERT INTO erp.\"ProductionReportReversal\" (\"DataAreaId\",\"OutputReportRecId\",\"Reason\",\"ReversedDateTime\",\"ReversedByEmployeeId\",\"ReversedByAccount\") VALUES ('DEV1',{output},'x',now(),1,'x')"));
        Assert.Equal("FK_ProductionReportReversal_Output", await Sql($"INSERT INTO erp.\"ProductionReportReversal\" (\"DataAreaId\",\"OutputReportRecId\",\"Reason\",\"ReversedDateTime\",\"ReversedByEmployeeId\",\"ReversedByAccount\") VALUES ('DEV1',999999,'x',now(),1,'x')"));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Retry_with_the_same_key_succeeds_only_for_the_same_report_of_the_same_person(string variable)
    {
        // Review P1 (425a071): ten sam klucz z inną treścią albo od innej osoby zwracał sukces, choć nowych danych nie zapisano.
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, op1, op2) = await ReleasedAsync(p, 10m);
        async Task<ProductionResult> OutAs(decimal good, Guid key, string account = "wykonawca", decimal scrap = 0m, string? reason = null, string? notes = null)
        {
            await using var app = db.NewApp();
            return await new ProductionExecutionService(app).ReportOutputAsync(new ReportOutputCommand("DEV1", order, Today, good, scrap, reason, notes, key, p.S.C.Employee, account));
        }
        async Task<ProductionResult> OpAs(long op, decimal hours, Guid key, bool final = false, string account = "wykonawca")
        {
            await using var app = db.NewApp();
            return await new ProductionExecutionService(app).ReportOperationAsync(new ReportOperationCommand("DEV1", order, op, Today, hours, final, null, key, p.S.C.Employee, account));
        }
        void Conflict(ProductionResult r) => Assert.Equal((WorkOrderOutcome.Conflict, ProductionExecutionService.DifferentRepeatMessage), (r.Outcome, Assert.Single(r.Errors)));

        var outKey = Guid.NewGuid();
        Assert.Equal(WorkOrderOutcome.Ok, (await OutAs(4m, outKey)).Outcome);
        Conflict(await OutAs(9m, outKey));                                          // inna ilość dobra
        Conflict(await OutAs(4m, outKey, scrap: 1m, reason: "pęknięcie"));        // dodane braki
        Conflict(await OutAs(4m, outKey, notes: "inna uwaga"));
        Conflict(await OutAs(4m, outKey, account: "ktoś inny"));                  // inna osoba
        Assert.Equal(WorkOrderOutcome.Repeated, (await OutAs(4m, outKey)).Outcome);  // identyczne ponowienie

        var opKey = Guid.NewGuid();
        Assert.Equal(WorkOrderOutcome.Ok, (await OpAs(op1, 2m, opKey)).Outcome);
        Conflict(await OpAs(op1, 3m, opKey));                                       // inne godziny
        Conflict(await OpAs(op2, 2m, opKey));                                       // inna operacja
        Conflict(await OpAs(op1, 2m, opKey, final: true));                          // zakończenie operacji
        Conflict(await OpAs(op1, 2m, opKey, account: "ktoś inny"));
        Assert.Equal(WorkOrderOutcome.Repeated, (await OpAs(op1, 2m, opKey)).Outcome);

        // Równolegle: identyczne ponowienia dają jeden wpis i same sukcesy; różne treści z jednym kluczem — jeden zapis, reszta konflikt.
        var same = Guid.NewGuid();
        var identical = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => OutAs(1m, same)));
        Assert.Equal((1, 4), (identical.Count(x => x.Outcome == WorkOrderOutcome.Ok), identical.Count(x => x.Outcome == WorkOrderOutcome.Repeated)));
        var mixed = Guid.NewGuid();
        var quantities = new[] { 1m, 2m, 3m, 5m };
        var results = await Task.WhenAll(quantities.Select(q => OutAs(q, mixed)));
        Assert.Equal(1, results.Count(x => x.Outcome == WorkOrderOutcome.Ok));
        Assert.Equal(3, results.Count(x => x.Outcome == WorkOrderOutcome.Conflict));
        var winner = quantities[Array.FindIndex(results, x => x.Outcome == WorkOrderOutcome.Ok)];

        await using var read = db.NewApp();
        Assert.Equal(new[] { 4m }, await read.ProductionOutputReports.Where(x => x.RequestKey == outKey).Select(x => x.GoodQty).ToListAsync());
        Assert.Equal(new[] { 2m }, await read.ProductionOperationReports.Where(x => x.RequestKey == opKey).Select(x => x.Hours).ToListAsync());
        Assert.Equal(new[] { winner }, await read.ProductionOutputReports.Where(x => x.RequestKey == mixed).Select(x => x.GoodQty).ToListAsync());
        Assert.Equal(4m + 1m + winner, (await SummaryOf(p, order)).PendingGood);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_report_approve_reverse_and_surplus_use_separate_rights(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var c = p.S.C;
        var (order, op1, _) = await ReleasedAsync(p, 5m);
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
        Dictionary<string, string> Form(params (string, string)[] extra)
        {
            var d = new Dictionary<string, string> { ["__RequestVerificationToken"] = token, ["id"] = order.ToString(), ["requestKey"] = Guid.NewGuid().ToString() };
            foreach (var (k, v) in extra) d[k] = v;
            return d;
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/ProductionOrders/ReportOutput", Form(("goodQty", "7")))).StatusCode);
        await Grant(OperationRights.ProductionReport);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/ReportOperation", Form(("operationId", op1.ToString()), ("hours", "1,5"), ("isFinal", "true")))).StatusCode);
        var outKey = Guid.NewGuid().ToString();
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/ReportOutput", Form(("goodQty", "7"), ("requestKey", outKey)))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/ReportOutput", Form(("goodQty", "7"), ("requestKey", outKey)))).StatusCode);   // identyczne ponowienie
        var changed = await Post("/ProductionOrders/ReportOutput", Form(("goodQty", "9"), ("requestKey", outKey)));                                   // ten sam klucz, inna ilość
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        Assert.Contains("nowych danych nie zapisano", WebUtility.HtmlDecode(await changed.Content.ReadAsStringAsync()));
        var report = await OutputIdAsync(p);
        await using (var read = db.NewApp())
            Assert.Equal(7m, (await read.ProductionOutputReports.AsNoTracking().SingleAsync()).GoodQty);
        var decide = Form(("reportId", report.ToString()), ("approve", "true"), ("acceptSurplus", "true"));
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/ProductionOrders/DecideOutput", decide)).StatusCode);   // zatwierdzanie to osobne prawo
        await Grant(OperationRights.ProductionApprove);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/ProductionOrders/DecideOutput", decide)).StatusCode);   // nadwyżka wymaga jeszcze Production.Surplus
        var withoutSurplus = Form(("reportId", report.ToString()), ("approve", "true"));
        Assert.Equal(HttpStatusCode.BadRequest, (await Post("/ProductionOrders/DecideOutput", withoutSurplus)).StatusCode);   // brak jawnej decyzji o nadwyżce
        await Grant(OperationRights.ProductionSurplus);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/DecideOutput", decide)).StatusCode);
        Assert.Equal(2m, (await SummaryOf(p, order)).SurplusQty);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/DecideOutput", decide)).StatusCode);    // identyczne ponowienie
        var staleReject = await Post("/ProductionOrders/DecideOutput", Form(("reportId", report.ToString()), ("approve", "false"), ("reason", "zły pomiar")));
        Assert.Equal(HttpStatusCode.Conflict, staleReject.StatusCode);                                                   // przeciwna decyzja ze starego ekranu
        Assert.Contains("nie została zapisana", WebUtility.HtmlDecode(await staleReject.Content.ReadAsStringAsync()));
        await using (var read = db.NewApp())
            Assert.Equal(ProductionReportStatuses.Approved, (await read.ProductionOutputReports.AsNoTracking().SingleAsync(x => x.RecId == report)).Status);

        var reverse = Form(("reportId", report.ToString()), ("isOutput", "true"), ("reason", "Błąd"));
        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/ProductionOrders/ReverseReport", reverse)).StatusCode);
        await Grant(OperationRights.ProductionReverse);
        Assert.Equal(HttpStatusCode.Redirect, (await Post("/ProductionOrders/ReverseReport", reverse)).StatusCode);
        Assert.Equal(0m, (await SummaryOf(p, order)).ApprovedGood);
        var details = WebUtility.HtmlDecode(await client.GetStringAsync($"/ProductionOrders/Details/{order}?company=DEV1"));
        Assert.Contains("Rozpoczęte", details);
        Assert.Contains("odwrócone: Błąd", details);
    }
}
