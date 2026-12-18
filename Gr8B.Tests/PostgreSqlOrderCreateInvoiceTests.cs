using AutoMapper;
using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Mapping;
using Gr8B.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gr8B.Tests;

/// <summary>Akcja SalesOrders/CreateInvoice przekierowuje do karty faktury w istniejącym kontrolerze (SalesInvoiceTables).</summary>
public class PostgreSqlOrderCreateInvoiceTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Create_invoice_redirects_to_the_invoice_card_that_exists(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var orderId = await db.AddOrderAsync("DEV1", "SO-INV", f.Cust1, null, employee);
        var quotation = await db.AddQuotationAsync("DEV1", "SQ-INV", f.Cust1, null);
        var quotationLine = await db.AddLineAsync("DEV1", quotation, 1);
        await using (var seed = db.NewApp())
        {
            var source = await seed.SalesQuotationLines.SingleAsync(l => l.RecId == quotationLine);
            var order = await seed.SalesOrders.SingleAsync(o => o.RecId == orderId);
            order.CurrencyCode = db.Currency;
            seed.SalesOrderLines.Add(new SalesOrderLine { SalesOrderId = orderId, LineNumber = 1, ItemId = source.ItemId, UnitId = source.UnitId,
                Qty = 2m, SalesPrice = 10m, TotalLineAmount = 20m, Description = "Pozycja" });
            await seed.SaveChangesAsync();
        }

        const long Invoice = 4242;
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("invoicer", "invoicer"), employee);
        await using var app = db.NewApp(user);
        var controller = new SalesOrdersController(app, Mapper, new StubInvoiceService(Invoice),
            NullLogger<SalesOrdersController>.Instance, user, new FixedCompanyContext("DEV1"), new NumberSequenceService(app))
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }, TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new NullTempData()) };

        var result = Assert.IsType<RedirectToActionResult>(await controller.CreateInvoice(orderId));
        Assert.True(controller.TempData.ContainsKey("SuccessMessage"), "Tworzenie faktury nie powiodło się: " + (controller.TempData["ErrorMessage"] ?? "?"));
        Assert.Equal("Details", result.ActionName);
        Assert.Equal("SalesInvoiceTables", result.ControllerName);

        Assert.Equal(Invoice, result.RouteValues!["id"]);

        // Cel przekierowania istnieje: kontroler faktur ma akcję Details, a trasa kontroler/akcja się rozwiązuje.
        Assert.Contains(typeof(SalesInvoiceTablesController).GetMethods(), m => m.Name == "Details");
        Assert.DoesNotContain(typeof(SalesOrdersController).Assembly.GetTypes(), t => t.Name == "SalesInvoicesController");
    }

    /// <summary>Serwis faktury jest podstawiony: tworzenie pozycji faktury ma osobne ograniczenia (typ pozycji, grupa podatkowa), nie to sprawdza ten test.</summary>
    private sealed class StubInvoiceService(long invoiceId) : ISalesInvoiceService
    {
        public Task<ServiceResult<SalesInvoiceTable>> CreateInvoiceFromSalesOrderAsync(long salesOrderId, long userId, string dataAreaId)
            => Task.FromResult(ServiceResult<SalesInvoiceTable>.SuccessResult(new SalesInvoiceTable { RecId = invoiceId }));
    }

    private sealed class NullTempData : Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
