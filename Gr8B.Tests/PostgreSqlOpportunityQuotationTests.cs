using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static Gr8B.Tests.PostgreSqlOrderConfirmationTests;

namespace Gr8B.Tests;

/// <summary>
/// TSK-017 na PostgreSQL: oferty szansy (także alternatywne), wygrana przy pierwszym potwierdzonym zamówieniu z oferty
/// szansy, brak automatycznego zamykania szansy przy utracie oferty i izolacja spółek.
/// </summary>
public class PostgreSqlOpportunityQuotationTests
{
    private sealed record World(Ctx C, long Stage, long Opportunity);

    private static async Task<World> CreateAsync(string variable)
    {
        var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        await using var app = db.NewApp();
        var stage = new CrmOpportunityStageTable { DataAreaId = "DEV1", Name = "Ofertowanie", Sequence = 1, IsDefault = true, IsActive = true };
        app.CrmOpportunityStageTables.Add(stage);
        await app.SaveChangesAsync();
        var opportunity = Opportunity(c, stage.RecId, "Linia pakująca");
        app.CrmOpportunityTables.Add(opportunity);
        await app.SaveChangesAsync();
        return new World(c, stage.RecId, opportunity.RecId);
    }

    private static CrmOpportunityTable Opportunity(Ctx c, long stage, string title, string company = "DEV1", long? cust = null) => new()
    {
        DataAreaId = company, Title = title, CustId = cust ?? c.F.Cust1, ResponsibleId = c.Employee, StageId = stage,
        Outcome = OpportunityOutcome.Open, CreatedDateTime = DateTime.UtcNow
    };

    /// <summary>Oferta szansy, z której powstało zamówienie (powiązanie oferta → zamówienie ustawia proces oferty).</summary>
    private static async Task<long> QuotationAsync(World w, string number, long? opportunity, long? order = null)
    {
        var id = await w.C.Db.AddQuotationAsync("DEV1", number, w.C.F.Cust1, null);
        await using var app = w.C.Db.NewApp();
        var q = await app.SalesQuotationTables.SingleAsync(x => x.RecId == id);
        q.OpportunityId = opportunity;
        q.SalesOrderId = order;
        await app.SaveChangesAsync();
        return id;
    }

    private static async Task ConfirmAsync(World w, long order)
    {
        await using var app = w.C.Db.NewApp();
        var result = await Service(app).ConfirmAsync(Cmd(w.C, order, await VersionAsync(w.C, order)));
        Assert.Equal(ConfirmOutcome.Confirmed, result.Outcome);
    }

    private static async Task<CrmOpportunityTable> ReadAsync(World w, long id)
    {
        await using var app = w.C.Db.NewApp();
        return await app.CrmOpportunityTables.AsNoTracking().SingleAsync(o => o.RecId == id);
    }

    private static async Task<string?> ConstraintAsync(World w, Action<AppDbContext> change)
    {
        await using var app = w.C.Db.NewApp();
        change(app);
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        return ((PostgresException)ex.InnerException!).ConstraintName;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task First_confirmed_order_from_a_quotation_wins_the_opportunity_once(string variable)
    {
        var w = await CreateAsync(variable);
        await using var _ = w.C.Db;

        // Dwie alternatywne oferty jednej szansy; utrata wariantu A nie zamyka szansy ani wariantu B.
        var orderB = await OrderAsync(w.C, "SO-OPP-B");
        var orderB2 = await OrderAsync(w.C, "SO-OPP-B2");
        await QuotationAsync(w, "OF-OPP-A", w.Opportunity);
        await QuotationAsync(w, "OF-OPP-B", w.Opportunity, orderB);
        await QuotationAsync(w, "OF-OPP-B2", w.Opportunity, orderB2);
        Assert.Equal(OpportunityOutcome.Open, (await ReadAsync(w, w.Opportunity)).Outcome);

        // Zamówienie ręczne (bez oferty szansy) nie wpływa na szansę.
        var manual = await OrderAsync(w.C, "SO-MANUAL");
        await ConfirmAsync(w, manual);
        Assert.Equal(OpportunityOutcome.Open, (await ReadAsync(w, w.Opportunity)).Outcome);

        // Pierwsze potwierdzone zamówienie z oferty szansy: wygrana w tej samej transakcji, z datą potwierdzenia i autorem.
        await ConfirmAsync(w, orderB);
        var won = await ReadAsync(w, w.Opportunity);
        Assert.Equal(OpportunityOutcome.Won, won.Outcome);
        Assert.Equal(orderB, won.WonSalesOrderRecId);
        Assert.Equal(new DateOnly(2026, 12, 20), won.ClosedDate);
        Assert.Equal(w.C.Employee, won.ClosedBy);
        Assert.Null(won.CloseReason);

        // Kolejne zamówienie tej samej szansy rozszerza sprzedaż, ale nie liczy wyniku drugi raz.
        await ConfirmAsync(w, orderB2);
        var after = await ReadAsync(w, w.Opportunity);
        Assert.Equal(orderB, after.WonSalesOrderRecId);
        Assert.Equal(won.ClosedDate, after.ClosedDate);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Lost_opportunity_stays_lost_and_its_order_is_still_confirmed(string variable)
    {
        var w = await CreateAsync(variable);
        await using var _ = w.C.Db;
        await using (var app = w.C.Db.NewApp())
        {
            var o = await app.CrmOpportunityTables.SingleAsync(x => x.RecId == w.Opportunity);
            o.Outcome = OpportunityOutcome.Lost;
            o.ClosedDate = new DateOnly(2026, 12, 1);
            o.ClosedBy = w.C.Employee;
            o.CloseReason = "Klient wybrał konkurencję";
            await app.SaveChangesAsync();
        }
        var order = await OrderAsync(w.C, "SO-OPP-LOST");
        await QuotationAsync(w, "OF-OPP-LOST", w.Opportunity, order);

        await ConfirmAsync(w, order); // zamknięcie szansy nie blokuje ani nie anuluje zamówienia
        var lost = await ReadAsync(w, w.Opportunity);
        Assert.Equal(OpportunityOutcome.Lost, lost.Outcome);
        Assert.Null(lost.WonSalesOrderRecId);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_and_validation_keep_quotations_on_the_opportunity_of_their_company_and_customer(string variable)
    {
        var w = await CreateAsync(variable);
        await using var _ = w.C.Db;
        var quotation = await QuotationAsync(w, "OF-OPP-1", null);
        long dev2Opportunity, otherCustomerOpportunity, closedOpportunity;
        var otherCustomer = await w.C.Db.AddCustomerAsync("DEV1", "INNY");
        await using (var app = w.C.Db.NewApp())
        {
            var dev2Stage = new CrmOpportunityStageTable { DataAreaId = "DEV2", Name = "Ofertowanie", Sequence = 1, IsDefault = true, IsActive = true };
            app.CrmOpportunityStageTables.Add(dev2Stage);
            await app.SaveChangesAsync();
            var dev2 = Opportunity(w.C, dev2Stage.RecId, "Obca", "DEV2", w.C.F.Cust2);
            var other = Opportunity(w.C, w.Stage, "Inny klient", cust: otherCustomer);
            var closed = Opportunity(w.C, w.Stage, "Zamknięta");
            closed.Outcome = OpportunityOutcome.Cancelled;
            closed.ClosedDate = new DateOnly(2026, 12, 1);
            closed.ClosedBy = w.C.Employee;
            closed.CloseReason = "Wstrzymana inwestycja";
            app.CrmOpportunityTables.AddRange(dev2, other, closed);
            await app.SaveChangesAsync();
            (dev2Opportunity, otherCustomerOpportunity, closedOpportunity) = (dev2.RecId, other.RecId, closed.RecId);
        }

        // Baza: oferta nie wskaże szansy innej spółki; wygrana wymaga zamówienia, a zamówienie wygranej — wyniku Won.
        Assert.Equal("FK_SalesQuotationTable_Opportunity", await ConstraintAsync(w, app =>
        {
            var q = app.SalesQuotationTables.Single(x => x.RecId == quotation);
            q.OpportunityId = dev2Opportunity;
        }));
        Assert.Equal("CK_CrmOpportunity_Closure", await ConstraintAsync(w, app =>
        {
            var o = app.CrmOpportunityTables.Single(x => x.RecId == w.Opportunity);
            o.Outcome = OpportunityOutcome.Won; o.ClosedDate = new DateOnly(2026, 12, 2); o.ClosedBy = w.C.Employee;
        }));
        var order = await OrderAsync(w.C, "SO-OPP-CK");
        Assert.Equal("CK_CrmOpportunity_WonOrder", await ConstraintAsync(w, app =>
        {
            var o = app.CrmOpportunityTables.Single(x => x.RecId == w.Opportunity);
            o.WonSalesOrderRecId = order;
        }));
        Assert.Equal("FK_CrmOpportunity_WonSalesOrder", await ConstraintAsync(w, app =>
        {
            var o = app.CrmOpportunityTables.Single(x => x.RecId == dev2Opportunity);
            o.Outcome = OpportunityOutcome.Won; o.ClosedDate = new DateOnly(2026, 12, 2); o.ClosedBy = w.C.Employee;
            o.WonSalesOrderRecId = order; // zamówienie spółki DEV1
        }));

        // Serwer: szansa spółki, klienta oferty i otwarta; zachowana zamknięta szansa nie blokuje edycji oferty.
        await using (var app = w.C.Db.NewApp())
        {
            var cust = w.C.F.Cust1;
            Assert.Null(await SalesQuotationTablesController.OpportunityErrorAsync(app, "DEV1", null, cust, null));
            Assert.Null(await SalesQuotationTablesController.OpportunityErrorAsync(app, "DEV1", w.Opportunity, cust, null));
            Assert.Contains("nie istnieje", await SalesQuotationTablesController.OpportunityErrorAsync(app, "DEV1", dev2Opportunity, cust, null));
            Assert.Contains("innego klienta", await SalesQuotationTablesController.OpportunityErrorAsync(app, "DEV1", otherCustomerOpportunity, cust, null));
            Assert.Contains("otwartą", await SalesQuotationTablesController.OpportunityErrorAsync(app, "DEV1", closedOpportunity, cust, null));
            Assert.Null(await SalesQuotationTablesController.OpportunityErrorAsync(app, "DEV1", closedOpportunity, cust, closedOpportunity));
        }

        // Klient szansy z ofertami jest stały.
        await QuotationAsync(w, "OF-OPP-2", w.Opportunity);
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("sales-account", "sales"), w.C.Employee);
        await using (var app = w.C.Db.NewApp(user))
        {
            var current = await app.CrmOpportunityTables.AsNoTracking().SingleAsync(o => o.RecId == w.Opportunity);
            var result = await new CrmOpportunityService(app, new FixedCompanyContext("DEV1"), user).UpdateAsync(w.Opportunity, current.Version,
                new OpportunityInput { Title = current.Title, CustId = otherCustomer, ResponsibleId = w.C.Employee, StageId = w.Stage });
            Assert.False(result.Succeeded);
            Assert.Contains("ma oferty", result.Errors[nameof(OpportunityInput.CustId)]);
        }
    }
}
