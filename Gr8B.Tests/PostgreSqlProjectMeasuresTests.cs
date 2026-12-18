using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using static Gr8B.Tests.PostgreSqlOrderConfirmationTests;

namespace Gr8B.Tests;

/// <summary>
/// TSK-030 na PostgreSQL: mierniki projektu są rozłączne (prognoza, kontrakt, wykonanie, szkic), nie mieszają walut i nie nazywają
/// szkicu przychodem; przegląd zamknięcia wskazuje otwarte części dokumentów sprzedaży.
/// </summary>
public class PostgreSqlProjectMeasuresTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private static async Task<long> ConfirmAsync(Ctx c, long order, long? existingProject = null)
    {
        await using (var app = c.Db.NewApp())
        {
            var result = await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order), existing: existingProject));
            Assert.Equal(ConfirmOutcome.Confirmed, result.Outcome);
        }
        await using var read = c.Db.NewApp();
        return (await read.SalesOrderConfirmations.AsNoTracking().Where(x => x.SalesOrderRecId == order).OrderByDescending(x => x.VersionNo).FirstAsync()).ProjectRecId;
    }

    private static async Task<long> LineAsync(Ctx c, long order, int number)
    {
        await using var app = c.Db.NewApp();
        return await app.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == order && l.LineNumber == number).Select(l => l.RecId).SingleAsync();
    }

    private static async Task<ProjectMeasuresResult?> MeasuresAsync(Ctx c, long project, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        return await new ProjectMeasuresService(app, new FulfillmentExecutionReader(app), new NoAllocationReader()).ForProjectAsync(company, project);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Measures_are_separate_per_currency_and_close_check_lists_open_parts(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        string pln, eur;
        long eurId;
        await using (var app = db.NewApp())
        {
            pln = await app.CurrencyTables.Where(x => x.RecId == db.Currency).Select(x => x.CurrencyCode).SingleAsync();
            var euro = new CurrencyTable { CurrencyCode = "EUT", CurrencyName = "Euro testowe", IsActive = true };
            app.CurrencyTables.Add(euro);
            app.NumberSequences.Add(new NumberSequence { Code = "SDR", DataAreaId = "DEV1", Format = "ROZ-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow });
            await app.SaveChangesAsync();
            (eur, eurId) = (euro.CurrencyCode, euro.RecId);
        }

        // Zamówienie A (waluta testowa): poz. 1 = 2 x 10 - 10% = 18, poz. 2 = 1 x 5. Potwierdzenie tworzy projekt.
        var orderA = await OrderAsync(c, "SO-M1");
        var project = await ConfirmAsync(c, orderA);
        var a1 = await LineAsync(c, orderA, 1);
        var a2 = await LineAsync(c, orderA, 2);

        // Zamówienie B w drugiej walucie w tym samym projekcie: 18 + 5 = 23, nic niewykonane.
        var orderB = await OrderAsync(c, "SO-M2");
        await using (var app = db.NewApp())
        {
            (await app.SalesOrders.SingleAsync(o => o.RecId == orderB)).CurrencyCode = eurId;
            await app.SaveChangesAsync();
        }
        Assert.Equal(project, await ConfirmAsync(c, orderB, project));

        // Zamówienie robocze w projekcie (bez potwierdzenia) oraz oferta projektu niezamieniona na zamówienie.
        var draftOrder = await db.AddOrderAsync("DEV1", "SO-M3", c.F.Cust1, project, c.Employee);
        var quotation = await db.AddQuotationAsync("DEV1", "Q-M1", c.F.Cust1, project);
        await db.AddLineAsync("DEV1", quotation, 1);
        await db.AddLineAsync("DEV1", quotation, 2);

        // Wykonanie A: 1 z 2 szt. poz. 1; reszta poz. 2 anulowana (stan po anulowaniu reszty, TSK-027).
        await using (var app = db.NewApp())
        {
            var delivered = await new SalesFulfillmentService(app).ConfirmAsync(new ConfirmFulfillmentCommand(
                "DEV1", orderA, Guid.NewGuid(), Today, null, new[] { new FulfillmentLineInput(a1, 1m, FulfillmentKinds.Goods, "Magazyn", "WZ", null, null) }, c.Employee, "editor"));
            Assert.True(delivered.Success, string.Join(";", delivered.Errors));
        }
        await using (var app = db.NewApp())
        {
            (await app.SalesOrderLines.SingleAsync(l => l.RecId == a2)).QtyCancelled = 1m;
            await app.SaveChangesAsync();
        }
        // Szkic rozliczenia wykonanej sztuki: 9 netto (nie jest przychodem ani rozliczeniem).
        await using (var app = db.NewApp())
        {
            var settleable = await new SettlementDraftService(app, new NumberSequenceService(app)).SettleableAsync("DEV1", orderA);
            var draft = await new SettlementDraftService(app, new NumberSequenceService(app)).CreateAsync(new CreateDraftCommand(
                "DEV1", orderA, Guid.NewGuid(), Today, null, new[] { new DraftLineInput(settleable.Single().FulfillmentLineId, 1m) }, c.Employee, "editor"));
            Assert.True(draft.Success, string.Join(";", draft.Errors));
        }

        var m = (await MeasuresAsync(c, project))!;
        (string, decimal, int)[] Amounts(string code) => m.Get(code).Amounts.Select(a => (a.Currency, a.Amount, a.Documents)).ToArray();

        // Każda miara osobno i w swojej walucie; zakontraktowane po odjęciu anulowanej reszty, wykonanie wg potwierdzonych warunków.
        Assert.Equal(new[] { (pln, 20m, 1) }, Amounts(ProjectMeasureCodes.Forecast));
        Assert.Equal(new[] { (eur, 23m, 1), (pln, 18m, 1) }.OrderBy(x => x.Item1, StringComparer.Ordinal), Amounts(ProjectMeasureCodes.Contracted));
        Assert.Equal(new[] { (pln, 9m, 1) }, Amounts(ProjectMeasureCodes.Executed));
        Assert.Equal(new[] { (pln, 9m, 1) }, Amounts(ProjectMeasureCodes.SettlementDrafts));
        Assert.Contains("nie jest przychodem", m.Get(ProjectMeasureCodes.SettlementDrafts).Note);
        foreach (var code in new[] { ProjectMeasureCodes.Settled, ProjectMeasureCodes.Exported, ProjectMeasureCodes.Costs, ProjectMeasureCodes.Budget })
        {
            Assert.False(m.Get(code).Available, code);
            Assert.Empty(m.Get(code).Amounts);
            Assert.False(string.IsNullOrWhiteSpace(m.Get(code).Note));
        }
        Assert.DoesNotContain(m.Measures, x => x.Name.Contains("przych", StringComparison.OrdinalIgnoreCase));

        // Przegląd zamknięcia: otwarte ilości obu zamówień, zamówienie robocze i wykonanie bez zatwierdzonego rozliczenia.
        var issues = m.CloseIssues.Select(i => (i.Code, i.Document)).OrderBy(i => i.Code).ThenBy(i => i.Document).ToArray();
        Assert.Equal(new[]
        {
            (ProjectCloseIssueCodes.DraftOrder, "SO-M3"),
            (ProjectCloseIssueCodes.OpenOrderQuantity, "SO-M1"),
            (ProjectCloseIssueCodes.OpenOrderQuantity, "SO-M2"),
            (ProjectCloseIssueCodes.UnsettledExecution, "SO-M1"),
        }, issues);
        Assert.Contains("1", m.CloseIssues.Single(i => i.Code == ProjectCloseIssueCodes.OpenOrderQuantity && i.Document == "SO-M1").Message);
        Assert.Contains("3", m.CloseIssues.Single(i => i.Code == ProjectCloseIssueCodes.OpenOrderQuantity && i.Document == "SO-M2").Message);
        Assert.NotEmpty(m.NotChecked);

        // Budżet w walucie projektu jest osobną miarą; projekt bez waluty nie pokazuje budżetu jako kwoty.
        await using (var app = db.NewApp())
        {
            var p = await app.ProjTables.SingleAsync(x => x.RecId == project);
            p.BudgetAmount = 1000m;
            p.CurrencyCode = null;
            await app.SaveChangesAsync();
        }
        Assert.False((await MeasuresAsync(c, project))!.Get(ProjectMeasureCodes.Budget).Available);
        await using (var app = db.NewApp())
        {
            (await app.ProjTables.SingleAsync(x => x.RecId == project)).CurrencyCode = eurId;
            await app.SaveChangesAsync();
        }
        Assert.Equal(new[] { new MeasureAmount(eur, 1000m, 1) }, (await MeasuresAsync(c, project))!.Get(ProjectMeasureCodes.Budget).Amounts);

        // Projekt innej spółki nie jest widoczny.
        Assert.Null(await MeasuresAsync(c, project, "DEV2"));
        Assert.True(draftOrder > 0);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Fully_executed_order_with_cancelled_rest_has_no_open_quantity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var order = await OrderAsync(c, "SO-M4");
        var project = await ConfirmAsync(c, order);
        var l1 = await LineAsync(c, order, 1);
        var l2 = await LineAsync(c, order, 2);
        await using (var app = db.NewApp())
        {
            var delivered = await new SalesFulfillmentService(app).ConfirmAsync(new ConfirmFulfillmentCommand(
                "DEV1", order, Guid.NewGuid(), Today, null, new[] { new FulfillmentLineInput(l1, 2m, FulfillmentKinds.Goods, "Magazyn", "WZ", null, null) }, c.Employee, "editor"));
            Assert.True(delivered.Success, string.Join(";", delivered.Errors));
            (await app.SalesOrderLines.SingleAsync(l => l.RecId == l2)).QtyCancelled = 1m;
            await app.SaveChangesAsync();
        }

        var m = (await MeasuresAsync(c, project))!;
        // Całość poz. 1 wykonana (18), poz. 2 anulowana: kontrakt = wykonanie = 18; pozostaje tylko brak zatwierdzonego rozliczenia.
        Assert.Equal(18m, m.Get(ProjectMeasureCodes.Contracted).Amounts.Single().Amount);
        Assert.Equal(18m, m.Get(ProjectMeasureCodes.Executed).Amounts.Single().Amount);
        Assert.Equal(new[] { ProjectCloseIssueCodes.UnsettledExecution }, m.CloseIssues.Select(i => i.Code));
        Assert.Empty(m.Get(ProjectMeasureCodes.SettlementDrafts).Amounts);
    }
}
