using AutoMapper;
using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Mapping;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gr8B.Tests;

/// <summary>TSK-029 na PostgreSQL: karta projektu pokazuje dwa zamówienia klienta i oferty projektu z odnośnikami, tylko w jego spółce.</summary>
public class PostgreSqlProjectCardTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_card_lists_two_orders_of_the_customer_with_links_and_flags_foreign_customers(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        var project = await db.AddProjectAsync("DEV1", "P-CARD", f.Cust1);
        var other = await db.AddProjectAsync("DEV1", "P-OTHER", f.Cust1);
        var order1 = await db.AddOrderAsync("DEV1", "SO-CARD-1", f.Cust1, project, employee);
        var order2 = await db.AddOrderAsync("DEV1", "SO-CARD-2", f.Cust1, project, employee);
        await db.AddOrderAsync("DEV1", "SO-OTHER", f.Cust1, other, employee);
        var otherCustomer = await db.AddCustomerAsync("DEV1", "CARD-OTHER-CUSTOMER");
        var foreignCustomer = await db.AddOrderAsync("DEV1", "SO-CARD-X", otherCustomer, project, employee);
        var quotation = await db.AddQuotationAsync("DEV1", "Q-CARD", f.Cust1, project);
        await db.AddQuotationAsync("DEV1", "Q-OTHER", f.Cust1, other);

        ProjTablesController In(AppDbContext app, string company) => new(app, new NumberSequenceService(app), Mapper, userContext, new FixedCompanyContext(company));
        static IProjectMeasuresService Measures(AppDbContext app) => new ProjectMeasuresService(app, new FulfillmentExecutionReader(app), new NoAllocationReader());

        await using (var app = db.NewApp(userContext))
        {
            var view = Assert.IsType<ViewResult>(await In(app, "DEV1").Details(project, Measures(app)));
            var card = Assert.IsType<ProjectCardVM>(view.Model);
            Assert.Equal("P-CARD", card.Project.ProjId);
            Assert.Equal("DEV1", card.DataAreaId);
            Assert.Equal(new[] { "SO-CARD-1", "SO-CARD-2", "SO-CARD-X" }, card.Orders.Select(o => o.Number).ToArray());
            Assert.All(card.Orders, o => Assert.Equal("SalesOrders", o.Controller));
            Assert.Equal(new[] { order1, order2, foreignCustomer }, card.Orders.Select(o => o.Id).ToArray());
            Assert.Equal(new[] { false, false, true }, card.Orders.Select(o => o.CustomerMismatch).ToArray());
            Assert.True(card.HasCustomerMismatch);
            var q = Assert.Single(card.Quotations);
            Assert.Equal(("Q-CARD", "SalesQuotationTables", quotation), (q.Number, q.Controller, q.Id));
            // TSK-030: trzy zamówienia robocze projektu to otwarte części przed zamknięciem, a nie kontrakt.
            Assert.Equal(3, card.Measures!.CloseIssues.Count(i => i.Code == ProjectCloseIssueCodes.DraftOrder));
            Assert.Empty(card.Measures.Get(ProjectMeasureCodes.Contracted).Amounts);
        }

        // Karta projektu spółki DEV1 jest niewidoczna dla spółki DEV2.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<NotFoundResult>(await In(app, "DEV2").Details(project, Measures(app)));
    }
}