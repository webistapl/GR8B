using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static Gr8B.Tests.PostgreSqlWorkOrderTests;

namespace Gr8B.Tests;

/// <summary>
/// OP11-B (US-026 / TSK-052, US-027 / TSK-054): zlecenie pracy powiązane z operacją zlecenia produkcyjnego. Źródło należy do tej
/// samej spółki i projektu (baza i serwis), praca zaakceptowanych kart jest liczona raz — w operacji — i podlega bramce wykonania
/// zlecenia produkcyjnego; anulowanie produkcji nie pominie pracy z kart.
/// </summary>
public partial class PostgreSqlProductionTests
{
    private static WorkOrderDraft LinkedDraft(Prod p, long operation, long? project = null, long? salesLine = null)
        => Draft(p.S.C, project ?? p.S.Project, salesLine) with { ProductionOperationId = operation };

    private static async Task<WorkCardResult> NewWorkCard(Prod p, long workOrder, decimal hours = 2m)
    {
        await using var app = p.S.C.Db.NewApp();
        return await new WorkCardService(app).CreateAsync(new CreateWorkCardCommand("DEV1", workOrder, Guid.NewGuid(),
            new WorkCardDraft(p.S.C.Employee, Today, hours, null, null, "Wykonano", null), p.S.C.Employee, "wyk", false));
    }

    private static async Task<WorkCardResult> CardAct(Prod p, long card, WorkCardAction action, string? reason = null)
    {
        await using var app = p.S.C.Db.NewApp();
        var v = (await app.WorkExecutionCards.AsNoTracking().SingleAsync(x => x.RecId == card)).Version;
        return await new WorkCardService(app).TransitionAsync(new WorkCardTransition("DEV1", card, v, action, reason, p.S.C.Employee, "kier"));
    }

    private static async Task<long> ApprovedWorkCard(Prod p, long workOrder, decimal hours)
    {
        var created = await NewWorkCard(p, workOrder, hours);
        Assert.True(created.Success, string.Join(";", created.Errors));
        Assert.True((await CardAct(p, created.CardId!.Value, WorkCardAction.Submit)).Success);
        Assert.True((await CardAct(p, created.CardId!.Value, WorkCardAction.Approve)).Success);
        return created.CardId!.Value;
    }

    private static async Task<long> ReleasedLinkedWorkOrder(Prod p, long operation)
    {
        var created = await PostgreSqlWorkOrderTests.Create(p.S.C, LinkedDraft(p, operation));
        Assert.True(created.Success, string.Join(";", created.Errors));
        Assert.True((await PostgreSqlWorkOrderTests.Do(p.S.C, created.WorkOrderId!.Value, WorkOrderAction.Release)).Success);
        return created.WorkOrderId!.Value;
    }

    private static async Task<ProductionResult> CancelWithReader(Prod p, long order)
    {
        await using var app = p.S.C.Db.NewApp();
        return await Do(p, order, ProductionAction.Cancel, "Rezygnacja klienta", reader: new DbProductionProgressReader(app));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Work_cards_of_a_production_operation_are_counted_once_in_that_operation(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, op1, op2) = await ReleasedAsync(p);

        var work = await ReleasedLinkedWorkOrder(p, op2);
        var stored = await ReadAsync(p.S.C, work);
        Assert.Equal((order, op2), (stored.ProductionOrderRecId, stored.ProductionOperationRecId));

        // 2h + 3h zaakceptowane; 1,5h zaakceptowane i odwrócone; karta odrzucona — liczy się tylko 5h, raz, w operacji 2.
        await ApprovedWorkCard(p, work, 2m);
        await ApprovedWorkCard(p, work, 3m);
        var reversed = await ApprovedWorkCard(p, work, 1.5m);
        Assert.True((await CardAct(p, reversed, WorkCardAction.Reverse, "Pomyłka w czasie")).Success);
        var rejected = (await NewWorkCard(p, work, 4m)).CardId!.Value;
        Assert.True((await CardAct(p, rejected, WorkCardAction.Submit)).Success);
        Assert.True((await CardAct(p, rejected, WorkCardAction.Reject, "Brak opisu")).Success);

        var summary = await SummaryOf(p, order);
        Assert.Equal(new[] { (op1, 0m, 0m), (op2, 0m, 5m) }, summary.Operations.Select(o => (o.OperationId, o.ReportedHours, o.WorkCardHours)).ToArray());
        await using (var r = db.NewApp())
        {
            Assert.Equal(5m, (await new WorkCardReader(r).ProgressAsync(work)).ApprovedHours);
            // Karta nie tworzy drugiego wykonania: brak raportu operacji produkcji ani wykonania sprzedaży.
            Assert.Equal(0, await r.ProductionOperationReports.CountAsync(x => x.ProductionOrderRecId == order));
            Assert.Equal(0, await r.SalesFulfillments.CountAsync());
        }

        // Anulowanie produkcji nie pominie pracy z kart operacji (także odrzuconej, jeszcze nierozstrzygniętej karty).
        Assert.Equal(WorkOrderOutcome.Invalid, (await CancelWithReader(p, order)).Outcome);
        Assert.Equal(ProductionStatuses.Released, await StatusOf(p, order));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Production_source_must_belong_to_the_same_company_and_project(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, _, op2) = await ReleasedAsync(p);
        var other = (await Create(p, project: p.S.C.F.Proj1, ops: Ops)).Id!.Value;
        long otherOp;
        await using (var r = db.NewApp())
            otherOp = await r.ProductionOrderOperations.AsNoTracking().Where(o => o.ProductionOrderRecId == other).OrderBy(o => o.OperationNo).Select(o => o.RecId).FirstAsync();

        Assert.Contains("Operacja produkcji należy do zlecenia produkcyjnego innego projektu.", (await PostgreSqlWorkOrderTests.Create(p.S.C, LinkedDraft(p, otherOp))).Errors);
        Assert.Contains("Operacja produkcji nie istnieje w tej spółce.", (await PostgreSqlWorkOrderTests.Create(p.S.C, LinkedDraft(p, op2), company: "DEV2")).Errors);
        Assert.Contains("Operacja produkcji nie istnieje w tej spółce.", (await PostgreSqlWorkOrderTests.Create(p.S.C, LinkedDraft(p, 999999))).Errors);
        Assert.Contains("Zlecenie pracy ma jedno źródło: pozycję sprzedaży albo operację produkcji.",
            (await PostgreSqlWorkOrderTests.Create(p.S.C, LinkedDraft(p, op2, salesLine: p.S.SourceLine))).Errors);

        // Zlecenie produkcyjne anulowane nie jest źródłem nowej pracy.
        Assert.True((await CancelWithReader(p, other)).Success);
        Assert.Contains("Zlecenie produkcyjne tej operacji jest anulowane lub zamknięte.",
            (await PostgreSqlWorkOrderTests.Create(p.S.C, LinkedDraft(p, otherOp, project: p.S.C.F.Proj1))).Errors);

        // Baza: inny projekt, sama połowa źródła, operacja innego zlecenia i dwa źródła są odrzucane bez pomocy aplikacji.
        var work = (await PostgreSqlWorkOrderTests.Create(p.S.C, Draft(p.S.C, p.S.Project))).WorkOrderId!.Value;
        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        async Task<(string, string)> Rejected(string set)
        {
            var ex = await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand($"UPDATE erp.\"WorkOrder\" SET {set} WHERE \"RecId\" = {work}", sql).ExecuteNonQueryAsync());
            return (ex.SqlState, ex.ConstraintName!);
        }
        Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_WorkOrder_ProductionOrder"),
            await Rejected($"\"ProductionOrderRecId\" = {other}, \"ProductionOperationRecId\" = {otherOp}"));
        Assert.Equal((PostgresErrorCodes.CheckViolation, "CK_WorkOrder_ProductionSource"), await Rejected($"\"ProductionOrderRecId\" = {order}"));
        Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_WorkOrder_ProductionOperation"),
            await Rejected($"\"ProductionOrderRecId\" = {order}, \"ProductionOperationRecId\" = {otherOp}"));
        Assert.Equal((PostgresErrorCodes.CheckViolation, "CK_WorkOrder_SingleSource"),
            await Rejected($"\"ProductionOrderRecId\" = {order}, \"ProductionOperationRecId\" = {op2}, \"SalesOrderLineRecId\" = {p.S.SourceLine}"));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Work_card_of_a_production_operation_needs_a_released_production_order(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var order = (await Create(p, ops: Ops)).Id!.Value; // utworzone, niezwolnione
        long op;
        await using (var r = db.NewApp())
            op = await r.ProductionOrderOperations.AsNoTracking().Where(o => o.ProductionOrderRecId == order).OrderBy(o => o.OperationNo).Select(o => o.RecId).FirstAsync();
        var work = await ReleasedLinkedWorkOrder(p, op);

        var early = await NewWorkCard(p, work);
        Assert.Equal(WorkOrderOutcome.Invalid, early.Outcome);
        Assert.Contains("zwolnionego lub rozpoczętego", early.Errors.Single());

        Assert.True((await Do(p, order, ProductionAction.Plan)).Success);
        Assert.True((await Do(p, order, ProductionAction.Release)).Success);
        Assert.True((await NewWorkCard(p, work)).Success);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Work_card_waits_for_a_concurrent_production_cancellation_and_is_then_refused(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var p = await SetupProdAsync(db);
        var (order, _, op2) = await ReleasedAsync(p);
        var work = await ReleasedLinkedWorkOrder(p, op2);

        // Druga sesja anuluje zlecenie produkcyjne pod jego blokadą; karta czeka na nią i widzi już stan po anulowaniu.
        WorkCardResult card;
        await using (var other = db.NewApp())
        {
            await using var tx = await other.Database.BeginTransactionAsync();
            await other.Database.ExecuteSqlRawAsync("SELECT 1 FROM erp.\"ProductionOrder\" WHERE \"RecId\" = {0} FOR UPDATE", order);
            var pending = NewWorkCard(p, work);
            await Task.Delay(1000);
            Assert.False(pending.IsCompleted);
            await other.Database.ExecuteSqlRawAsync("UPDATE erp.\"ProductionOrder\" SET \"Status\" = 'Cancelled', \"StatusReason\" = 'Rezygnacja' WHERE \"RecId\" = {0}", order);
            await tx.CommitAsync();
            card = await pending;
        }
        Assert.Equal(WorkOrderOutcome.Invalid, card.Outcome);
        await using var read = db.NewApp();
        Assert.Equal(0, await read.WorkExecutionCards.CountAsync(c => c.WorkOrderRecId == work));
    }
}
