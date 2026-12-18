using AutoMapper;
using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Mapping;
using Gr8B.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using Gr8B.Data;
using static Gr8B.Tests.HttpHelpers;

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
        var orderId = await db.AddOrderAsync("DEV1", "SO-INV", f.Cust1, f.Proj1, employee);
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
        { LegacyInvoiceCreationEnabled = true, ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }, TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new NullTempData()) };

        var result = Assert.IsType<RedirectToActionResult>(await controller.CreateInvoice(orderId));
        Assert.True(controller.TempData.ContainsKey("SuccessMessage"), "Tworzenie faktury nie powiodło się: " + (controller.TempData["ErrorMessage"] ?? "?"));
        Assert.Equal("Details", result.ActionName);
        Assert.Equal("SalesInvoiceTables", result.ControllerName);

        Assert.Equal(Invoice, result.RouteValues!["id"]);

        // Cel przekierowania istnieje: kontroler faktur ma akcję Details, a trasa kontroler/akcja się rozwiązuje.
        Assert.Contains(typeof(SalesInvoiceTablesController).GetMethods(), m => m.Name == "Details");
        Assert.DoesNotContain(typeof(SalesOrdersController).Assembly.GetTypes(), t => t.Name == "SalesInvoicesController");
    }

    private static async Task<(PostgreSqlCompanyKeysTests.TemporaryDb Db, long Order, long Employee)> OrderWithLineAsync(string variable)
    {
        var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var orderId = await db.AddOrderAsync("DEV1", "SO-INV", f.Cust1, f.Proj1, employee);
        var quotation = await db.AddQuotationAsync("DEV1", "SQ-INV", f.Cust1, null);
        var quotationLine = await db.AddLineAsync("DEV1", quotation, 1);
        await using var seed = db.NewApp();
        var source = await seed.SalesQuotationLines.SingleAsync(l => l.RecId == quotationLine);
        var order = await seed.SalesOrders.SingleAsync(o => o.RecId == orderId);
        order.CurrencyCode = db.Currency;
        seed.SalesOrderLines.Add(new SalesOrderLine { SalesOrderId = orderId, LineNumber = 1, ItemId = source.ItemId, UnitId = source.UnitId,
            Qty = 2m, SalesPrice = 10m, TotalLineAmount = 20m, Description = "Pozycja" });
        await seed.SaveChangesAsync();
        return (db, orderId, employee);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Invoice_creation_is_withheld_by_default_on_the_server(string variable)
    {
        var (db, orderId, employee) = await OrderWithLineAsync(variable);
        await using var _ = db;
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("invoicer", "invoicer"), employee);
        await using var app = db.NewApp(user);
        var service = new CountingInvoiceService();
        var controller = new SalesOrdersController(app, Mapper, service, NullLogger<SalesOrdersController>.Instance, user,
            new FixedCompanyContext("DEV1"), new NumberSequenceService(app))
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }, TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new NullTempData()) };

        var result = Assert.IsType<RedirectToActionResult>(await controller.CreateInvoice(orderId));
        Assert.Equal("Details", result.ActionName);
        Assert.Null(result.ControllerName); // powrót na kartę zamówienia
        Assert.Equal(orderId, result.RouteValues!["id"]);
        Assert.Contains("wstrzymane", (string)controller.TempData["ErrorMessage"]!);
        Assert.Equal(0, service.Calls);
        await using var read = db.NewApp();
        Assert.Equal(0, await read.SalesInvoiceTables.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_card_has_no_create_invoice_button_and_the_post_is_refused_over_http(string variable)
    {
        var (db, orderId, employee) = await OrderWithLineAsync(variable);
        await using var _ = db;
        string email;
        long companyId;
        await using (var read = db.NewApp())
        {
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == employee)).Email!;
            companyId = (await read.Companies.AsNoTracking().SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
        }
        var userName = email.Split('@')[0];
        using var factory = new AppFactory(configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        var accountId = await factory.SeedUserAsync(userName, "Tests-Passw0rd!", "Sprzedaż");
        await factory.SetMembershipAsync(accountId, companyId, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, userName, "Tests-Passw0rd!")).StatusCode);
        var select = await client.GetStringAsync("/Company/Select");
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["company"] = "DEV1", ["returnUrl"] = "/", ["__RequestVerificationToken"] = FormToken(select) }))).StatusCode);

        var card = WebUtility.HtmlDecode(await client.GetStringAsync($"/SalesOrders/Details/{orderId}?company=DEV1"));
        Assert.Contains("Data zamówienia", card); // karta zamówienia została wyrenderowana
        Assert.DoesNotContain("Utwórz fakturę", card);
        Assert.DoesNotContain("CreateInvoice", card);
        Assert.DoesNotContain("Nie można utworzyć faktury", card);

        // Ręczny POST (token z innego formularza) jest odrzucony po stronie serwera: bez faktury.
        var posted = await client.PostAsync("/SalesOrders/CreateInvoice?company=DEV1", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["salesOrderId"] = orderId.ToString(), ["__RequestVerificationToken"] = FormToken(select) }));
        Assert.Equal(HttpStatusCode.Redirect, posted.StatusCode);
        Assert.Contains($"/SalesOrders/Details/{orderId}", posted.Headers.Location!.OriginalString);
        await using var verify = db.NewApp();
        Assert.Equal(0, await verify.SalesInvoiceTables.CountAsync());
    }

    private static void UseNpgsql<TContext>(IServiceCollection services, string connection, string schema) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                     && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                     && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
            services.Remove(d);
        services.AddDbContext<TContext>(o => o.UseNpgsql(connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    }

    private sealed class CountingInvoiceService : ISalesInvoiceService
    {
        public int Calls { get; private set; }

        public Task<ServiceResult<SalesInvoiceTable>> CreateInvoiceFromSalesOrderAsync(long salesOrderId, long userId, string dataAreaId)
        {
            Calls++;
            return Task.FromResult(ServiceResult<SalesInvoiceTable>.SuccessResult(new SalesInvoiceTable { RecId = 1 }));
        }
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
