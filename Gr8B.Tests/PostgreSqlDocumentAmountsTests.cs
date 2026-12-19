using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gr8B.Tests;

/// <summary>
/// US-011 na PostgreSQL: oferta, zamówienie i faktura robocza liczą kwotę pozycji tym samym wzorem D15 (rabat procentowy,
/// następnie kwotowy całej pozycji). Kwotę wyznacza serwer; nieprawidłowy rabat jest odrzucany bez zapisu.
/// </summary>
public class PostgreSqlDocumentAmountsTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Quotation_line_applies_percent_then_amount_discount_and_refuses_an_excessive_one(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor-account", "editor"), employee);
        var item = await db.ItemAsync();
        var quotation = await db.AddQuotationAsync("DEV1", "SQ-AMT", f.Cust1, null);
        await db.MakeEditableAsync(quotation);
        SalesQuotationLinesController In(AppDbContext app) => new(app, new FixedCompanyContext("DEV1"), user);
        SalesQuotationLineInput Line(decimal amount, uint? version = null) => new()
            { ItemId = item, Qty = 10m, SalesPrice = 100m, DiscountPercentage = 10m, DiscountAmount = amount, Version = version };

        // Rabat kwotowy większy od wartości po rabacie procentowym, ujemny albo zbyt dokładny: odmowa bez zapisu.
        await using (var app = db.NewApp(user))
            foreach (var bad in new[] { 900.01m, -1m, 0.001m })
                Assert.IsType<BadRequestObjectResult>(await In(app).Add(quotation, Line(bad)));
        await using (var read = db.NewApp())
            Assert.Equal(0, await read.SalesQuotationLines.CountAsync(l => l.QuotationId == quotation));

        // 10 × 100, −10%, −50 = 850; potem rabat ponad dawny limit kolumny numeric(5,2) (999,99) jest zapisywany.
        await using (var app = db.NewApp(user))
            Assert.IsType<JsonResult>(await In(app).Add(quotation, Line(50m)));
        SalesQuotationLine saved;
        await using (var read = db.NewApp())
            saved = await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.QuotationId == quotation);
        Assert.Equal((850m, 50m), (saved.LineAmount, saved.LineDiscountAmount));
        await using (var app = db.NewApp(user))
            Assert.IsType<JsonResult>(await In(app).Update(quotation, saved.RecId, new SalesQuotationLineInput
                { ItemId = item, Qty = 100m, SalesPrice = 100m, DiscountPercentage = 10m, DiscountAmount = 1234.56m, Version = saved.Version }));
        await using (var read = db.NewApp())
        {
            var updated = await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.RecId == saved.RecId);
            Assert.Equal((7765.44m, 1234.56m), (updated.LineAmount, updated.LineDiscountAmount)); // 10000 − 10% − 1234,56
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_line_and_its_draft_invoice_use_the_same_amounts(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("sales-account", "sales"), employee);
        var order = await db.AddOrderAsync("DEV1", "SO-AMT", f.Cust1, f.Proj1, employee);
        var item = await db.ItemAsync();
        await using (var seed = db.NewApp())
        {
            (await seed.SalesOrders.SingleAsync(o => o.RecId == order)).CurrencyCode = db.Currency;
            await seed.SaveChangesAsync();
        }
        SalesOrdersController In(AppDbContext app) =>
            new(app, null!, null!, NullLogger<SalesOrdersController>.Instance, user, new FixedCompanyContext("DEV1"), new NumberSequenceService(app))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Gr8B.DTO.SalesOrderLineInput Add(decimal amount) => new()
            { SalesOrderId = order, ItemId = item, Qty = 10m, SalesPrice = 100m, DiscountPercentage = 10m, DiscountAmount = amount };

        await using (var app = db.NewApp(user))
            Assert.IsType<BadRequestObjectResult>(await In(app).AddLine(Add(900.01m)));
        await using (var app = db.NewApp(user))
            Assert.IsType<OkObjectResult>(await In(app).AddLine(Add(50m)));
        SalesOrderLine line;
        await using (var read = db.NewApp())
        {
            line = await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.SalesOrderId == order);
            Assert.Equal((850m, 50m), (line.TotalLineAmount, line.DiscountAmount));
            Assert.Equal(850m, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).TotalAmount);
        }

        // Edycja bez rabatu kwotowego w żądaniu nie zachowuje starej kwoty: serwer liczy z przesłanych danych.
        await using (var app = db.NewApp(user))
            Assert.IsType<BadRequestObjectResult>(await In(app).EditLine(new Gr8B.DTO.SalesOrderLineEditDto
                { RecId = line.RecId, Version = line.Version, Qty = 1m, SalesPrice = 10m, DiscountAmount = 10.01m }));
        await using (var app = db.NewApp(user))
            Assert.IsType<OkObjectResult>(await In(app).EditLine(new Gr8B.DTO.SalesOrderLineEditDto
                { RecId = line.RecId, Version = line.Version, Qty = 10m, SalesPrice = 100m, DiscountPercentage = 10m, DiscountAmount = 50m }));

        // Faktura robocza z zamówienia liczy pozycję tym samym wzorem i profilem; VAT od zaokrąglonego netto.
        await using (var read = db.NewApp())
        {
            var stored = await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.SalesOrderId == order);
            stored.TaxRate = 0.23m;
            var invoice = SalesInvoiceService.LineAmounts(stored);
            Assert.Equal((stored.TotalLineAmount!.Value, 195.5m, 1045.5m), (invoice.Net, invoice.Tax, invoice.Gross));
            Assert.Equal(Gr8B.Engine.Pricing.DocumentLineAmounts.OrderProfileVersion, invoice.ProfileVersion);
        }
    }
}
