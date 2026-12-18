using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Tests;

/// <summary>TSK-019 na PostgreSQL: pozycje oferty zapisują się pod właściwą ofertą i spółką, z towarem z kartoteki i jedną kalkulacją.</summary>
public class PostgreSqlQuotationLineTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Lines_are_saved_under_the_routed_quotation_company_and_item_and_survive_a_refresh(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
        var item = await db.ItemAsync();
        var first = await db.AddQuotationAsync("DEV1", "TL-1", f.Cust1, null);
        var second = await db.AddQuotationAsync("DEV1", "TL-2", f.Cust1, null);
        var foreign = await db.AddQuotationAsync("DEV2", "TL-3", f.Cust2, null);
        foreach (var q in new[] { first, second, foreign }) await db.MakeEditableAsync(q);

        SalesQuotationLinesController In(AppDbContext app, string company) => new(app, new FixedCompanyContext(company), userContext);
        static SalesQuotationLineInput Input(long itemId, decimal qty = 2m, decimal? price = 50m, decimal discount = 10m, string? desc = null, uint? version = null, bool confirmZero = false)
            => new() { ItemId = itemId, Qty = qty, SalesPrice = price, DiscountPercentage = discount, Description = desc, Version = version, ConfirmZeroPrice = confirmZero };

        // Oferta pochodzi z trasy: zapis pod drugą ofertą nie dotyka pierwszej (żadna stała oferta 1).
        long lineId;
        await using (var app = db.NewApp(userContext))
        {
            var result = await In(app, "DEV1").Add(second, Input(item));
            Assert.IsType<JsonResult>(result);
        }
        await using (var read = db.NewApp())
        {
            Assert.Empty(await read.SalesQuotationLines.Where(l => l.QuotationId == first).ToListAsync());
            var saved = await read.SalesQuotationLines.SingleAsync(l => l.QuotationId == second);
            lineId = saved.RecId;
            Assert.Equal("DEV1", saved.DataAreaId);
            Assert.Equal(item, saved.ItemId);
            Assert.NotEqual(0, saved.UnitId);
            Assert.Equal(1, saved.LineNum);
            Assert.Equal(QuotationLineCalculator.Amount(2m, 50m, 10m), saved.LineAmount);
            Assert.Equal(90m, saved.LineAmount);
            Assert.Equal("Line item", saved.Description);
            Assert.Equal(employee, saved.CreatedBy);
        }
        await using (var app = db.NewApp(userContext))
            Assert.IsType<JsonResult>(await In(app, "DEV1").Add(second, Input(item, desc: "Własny opis")));
        await using (var read = db.NewApp())
            Assert.Equal(new[] { 1, 2 }, await read.SalesQuotationLines.Where(l => l.QuotationId == second).OrderBy(l => l.LineNum).Select(l => l.LineNum).ToArrayAsync());

        // Odświeżenie strony Details czyta zapisane pozycje i towar.
        await using (var app = db.NewApp(userContext))
        {
            var quotations = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), null!, new FixedCompanyContext("DEV1"));
            var view = Assert.IsType<ViewResult>(await quotations.Details(second));
            var vm = Assert.IsType<SalesQuotationTableVM>(view.Model);
            Assert.Equal(2, vm.Lines.Count);
            Assert.True(vm.IsEditable);
            Assert.Contains(vm.Items, i => i.Value == item.ToString());
        }

        // Oferta innej spółki jest niewidoczna: brak zapisu i brak aktualizacji.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<NotFoundResult>(await In(app, "DEV1").Add(foreign, Input(item)));
        await using (var app = db.NewApp(userContext))
            Assert.IsType<NotFoundResult>(await In(app, "DEV2").Update(second, lineId, Input(item, version: 1)));
        // Pozycja nie może być edytowana przez trasę innej oferty tej samej spółki.
        uint version;
        await using (var read = db.NewApp())
            version = (await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.RecId == lineId)).Version;
        await using (var app = db.NewApp(userContext))
            Assert.IsType<NotFoundResult>(await In(app, "DEV1").Update(first, lineId, Input(item, version: version)));

        // Walidacja wejścia: towar spoza kartoteki, ilość, rabat, cena, brak wersji.
        await using (var app = db.NewApp(userContext))
        {
            var c = In(app, "DEV1");
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(0)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(long.MaxValue)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(item, qty: 0m)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(item, qty: 1.0000001m)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(item, price: 1.0000001m)));
            Assert.IsType<BadRequestObjectResult>(await c.Update(second, lineId, Input(item, qty: 1.0000001m, version: version)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(item, discount: 101m)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(item, price: -1m)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(second, Input(item, desc: new string('x', 101))));
            Assert.IsType<BadRequestObjectResult>(await c.Update(second, lineId, Input(item)));
        }
        await using (var read = db.NewApp())
            Assert.Equal(2, await read.SalesQuotationLines.CountAsync(l => l.QuotationId == second));

        // Dwie sesje na tej samej wersji: pierwsza wygrywa, druga dostaje konflikt bez nadpisania.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<JsonResult>(await In(app, "DEV1").Update(second, lineId, Input(item, qty: 3m, price: 10m, discount: 0m, version: version)));
        await using (var app = db.NewApp(userContext))
            Assert.IsType<ConflictObjectResult>(await In(app, "DEV1").Update(second, lineId, Input(item, qty: 99m, version: version)));
        await using (var read = db.NewApp())
        {
            var stored = await read.SalesQuotationLines.SingleAsync(l => l.RecId == lineId);
            Assert.Equal(3m, stored.SalesQty);
            Assert.Equal(30m, stored.LineAmount);
            Assert.NotEqual(version, stored.Version);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Lines_of_a_quotation_outside_the_working_status_cannot_be_changed(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
        var item = await db.ItemAsync();
        var locked = await db.AddQuotationAsync("DEV1", "TL-9", f.Cust1, null); // status NEW, nie ROB
        var line = await db.AddLineAsync("DEV1", locked, 1);

        await using var app = db.NewApp(userContext);
        var controller = new SalesQuotationLinesController(app, new FixedCompanyContext("DEV1"), userContext);
        var input = new SalesQuotationLineInput { ItemId = item, Qty = 1m, SalesPrice = 1m, Version = 1 };
        Assert.IsType<ConflictObjectResult>(await controller.Add(locked, input));
        Assert.IsType<ConflictObjectResult>(await controller.Update(locked, line, input));
        await using var read = db.NewApp();
        Assert.Equal(1, await read.SalesQuotationLines.CountAsync(l => l.QuotationId == locked));
    }
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A", false)]
    [InlineData("GR8B_POSTGRES_TEST_A", true)]
    [Trait("Category", "PostgreSQL")]
    public async Task Concurrent_header_change_rolls_back_the_entire_line_write(string variable, bool update)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor", "editor"), employee);
        var q = await db.AddQuotationAsync("DEV1", "STATUS-RACE", f.Cust1, null);
        long nonWorkingStatus;
        await using (var read = db.NewApp()) nonWorkingStatus = (await read.SalesQuotationTables.SingleAsync(x => x.RecId == q)).SalesQuotationStatus;
        await db.MakeEditableAsync(q);
        var item = await db.ItemAsync();
        var id = update ? await db.AddLineAsync("DEV1", q, 1) : 0;
        uint? version = null;
        if (update) { await using var read = db.NewApp(); version = (await read.SalesQuotationLines.SingleAsync(l => l.RecId == id)).Version; }
        // Interceptor zmienia status po sprawdzeniu ROB, przed pierwszym zapisem ? bez sleep.
        var hook = new BeforeWrite(async () =>
        {
            await using var other = db.NewApp();
            var header = await other.SalesQuotationTables.SingleAsync(x => x.RecId == q);
            header.SalesQuotationStatus = nonWorkingStatus;
            await other.SaveChangesAsync();
        });
        await using (var app = db.NewApp(user, hook))
        {
            var c = new SalesQuotationLinesController(app, new FixedCompanyContext("DEV1"), user);
            var input = new SalesQuotationLineInput { ItemId = item, Qty = 2m, SalesPrice = 10m, Version = version };
            Assert.IsType<ConflictObjectResult>(update ? await c.Update(q, id, input) : await c.Add(q, input));
        }
        await using var verify = db.NewApp();
        Assert.Equal(nonWorkingStatus, (await verify.SalesQuotationTables.SingleAsync(x => x.RecId == q)).SalesQuotationStatus);
        if (update) Assert.Equal(1m, (await verify.SalesQuotationLines.SingleAsync(l => l.RecId == id)).SalesQty);
        else Assert.False(await verify.SalesQuotationLines.AnyAsync(l => l.QuotationId == q));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Existing_inactive_item_is_preserved_but_cannot_be_assigned_to_a_new_line(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor", "editor"), employee);
        var q = await db.AddQuotationAsync("DEV1", "INACTIVE-ITEM", f.Cust1, null);
        await db.MakeEditableAsync(q);
        var id = await db.AddLineAsync("DEV1", q, 1);
        var item = await db.ItemAsync();
        uint version;
        await using (var edit = db.NewApp())
        {
            (await edit.InventTables.SingleAsync(i => i.RecId == item)).IsActive = false;
            await edit.SaveChangesAsync();
            version = (await edit.SalesQuotationLines.SingleAsync(l => l.RecId == id)).Version;
        }
        await using (var app = db.NewApp(user))
        {
            var c = new SalesQuotationLinesController(app, new FixedCompanyContext("DEV1"), user);
            var input = new SalesQuotationLineInput { ItemId = item, Qty = 2m, SalesPrice = 10m, Version = version };
            Assert.IsType<BadRequestObjectResult>(await c.Add(q, input));
            Assert.IsType<JsonResult>(await c.Update(q, id, input));
        }
        await using var verify = db.NewApp();
        var line = await verify.SalesQuotationLines.SingleAsync(l => l.RecId == id);
        Assert.Equal(item, line.ItemId);
        Assert.Equal(2m, line.SalesQty);
    }

    private sealed class BeforeWrite(Func<Task> action) : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public override async ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData, Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await action();
            return result;
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Discount_precision_missing_and_zero_price_and_document_currency_are_enforced(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
        var item = await db.ItemAsync();
        var quotation = await db.AddQuotationAsync("DEV1", "PR-1", f.Cust1, null);
        await db.MakeEditableAsync(quotation);
        // Oferta w innej walucie niż domyślna waluta testowa; profil P06 nie jest narzucany.
        await using (var app = db.NewApp())
        {
            var eur = new CurrencyTable { CurrencyCode = "EUR", CurrencyName = "Euro", IsActive = true };
            app.CurrencyTables.Add(eur);
            await app.SaveChangesAsync();
            (await app.SalesQuotationTables.SingleAsync(q => q.RecId == quotation)).CurrencyCode = eur.RecId;
            await app.SaveChangesAsync();
        }

        SalesQuotationLinesController In(AppDbContext app) => new(app, new FixedCompanyContext("DEV1"), userContext);
        static SalesQuotationLineInput Input(long itemId, decimal? price = 100m, decimal discount = 0m, bool confirmZero = false, uint? version = null)
            => new() { ItemId = itemId, Qty = 1m, SalesPrice = price, DiscountPercentage = discount, ConfirmZeroPrice = confirmZero, Version = version };
        async Task<int> CountAsync() { await using var r = db.NewApp(); return await r.SalesQuotationLines.CountAsync(l => l.QuotationId == quotation); }

        // Rabat z nadmiarową precyzją jest odrzucony, zamiast zapisu zaokrąglonego przez bazę.
        await using (var app = db.NewApp(userContext))
        {
            var c = In(app);
            Assert.IsType<BadRequestObjectResult>(await c.Add(quotation, Input(item, discount: 10.005m)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(quotation, Input(item, discount: 33.333m)));
        }
        Assert.Equal(0, await CountAsync());
        // Rabat z dwoma miejscami przechodzi, a kwota zgadza się z wartością odczytaną z PostgreSQL.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<JsonResult>(await In(app).Add(quotation, Input(item, price: 99.99m, discount: 12.34m)));
        long lineId; uint version;
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.QuotationId == quotation);
            (lineId, version) = (saved.RecId, saved.Version);
            Assert.Equal(12.34m, saved.LineDiscountPercent);
            Assert.Equal(QuotationLineCalculator.Amount(1m, 99.99m, saved.LineDiscountPercent!.Value), saved.LineAmount);
        }
        // Aktualizacja z nadmiarową precyzją też jest odrzucona i nie zmienia zapisanej pozycji.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<BadRequestObjectResult>(await In(app).Update(quotation, lineId, Input(item, discount: 5.555m, version: version)));
        await using (var read = db.NewApp())
            Assert.Equal(12.34m, (await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.RecId == lineId)).LineDiscountPercent);

        // Brak ceny to nie zero; zero wymaga jawnego potwierdzenia (Add i Update).
        await using (var app = db.NewApp(userContext))
        {
            var c = In(app);
            Assert.IsType<BadRequestObjectResult>(await c.Add(quotation, Input(item, price: null)));
            Assert.IsType<BadRequestObjectResult>(await c.Add(quotation, Input(item, price: 0m)));
            Assert.IsType<BadRequestObjectResult>(await c.Update(quotation, lineId, Input(item, price: null, version: version)));
            Assert.IsType<BadRequestObjectResult>(await c.Update(quotation, lineId, Input(item, price: 0m, version: version)));
        }
        Assert.Equal(1, await CountAsync());
        await using (var read = db.NewApp())
            Assert.Equal(99.99m, (await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.RecId == lineId)).SalesPrice);
        await using (var app = db.NewApp(userContext))
            Assert.IsType<JsonResult>(await In(app).Add(quotation, Input(item, price: 0m, confirmZero: true)));
        await using (var read = db.NewApp())
        {
            Assert.Equal(2, await read.SalesQuotationLines.CountAsync(l => l.QuotationId == quotation));
            Assert.Contains(await read.SalesQuotationLines.Where(l => l.QuotationId == quotation).ToListAsync(), l => l.SalesPrice == 0m && l.LineAmount == 0m);
        }

        // Odpowiedź i podgląd używają waluty dokumentu, nie PLN ani kultury serwera.
        await using (var app = db.NewApp(userContext))
        {
            var json = Assert.IsType<JsonResult>(await In(app).Add(quotation, Input(item, price: 1234.5m)));
            var total = (string)json.Value!.GetType().GetProperty("total")!.GetValue(json.Value)!;
            Assert.Equal("1 234,50 EUR", total.Replace('\u00A0', ' ').Replace('\u202F', ' '));
            Assert.DoesNotContain("PLN", total);
            Assert.DoesNotContain("zł", total);
        }
        await using (var app = db.NewApp(userContext))
        {
            var quotations = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), null!, new FixedCompanyContext("DEV1"));
            var vm = Assert.IsType<SalesQuotationTableVM>(Assert.IsType<ViewResult>(await quotations.Details(quotation)).Model);
            Assert.Equal("EUR", vm.Quotation.CurrencyCodeNavigation!.CurrencyCode);
        }
    }

    [Fact]
    public void Money_format_uses_the_document_currency_code_without_assuming_a_profile()
    {
        static string Norm(string v) => v.Replace('\u00A0', ' ').Replace('\u202F', ' ');
        Assert.Equal("1 234,50 EUR", Norm(MoneyFormat.Format(1234.5m, "EUR")));
        Assert.Equal("0,00 USD", Norm(MoneyFormat.Format(0m, " USD ")));
        Assert.Equal("10,00", Norm(MoneyFormat.Format(10m, null)));
    }
}
