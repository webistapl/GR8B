using Gr8B.Companies;
using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.ViewModels;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using System.Net;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>
/// Decyzja 4.1 mapy izolacji (US-006/TSK-011): kartoteka towarów i usług jest prowadzona osobno w każdej spółce.
/// Odczyt i zapis kartoteki dotyczą spółki żądania, kod jest unikalny w spółce, a pozycje dokumentów wskazują
/// wyłącznie kartotekę spółki dokumentu — także z pominięciem aplikacji.
/// </summary>
public partial class PostgreSqlItemCardTests
{
    private static readonly ICompanyContext Dev2 = new FixedCompanyContext("DEV2");

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_item_write_requires_the_company_of_the_open_form(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var dictionaries = await DictionariesAsync(db);
        var (user, scope) = Actor(employee);
        using var actor = scope;

        long itemId;
        string userName;
        Dictionary<string, long> companies;
        await using (var app = db.NewApp(user))
        {
            var created = await new ItemCardService(app, user, Dev1).CreateAsync(
                Input(dictionaries, "HTTP-COMPANY", ItemKinds.Goods, FulfillmentMethods.Purchase));
            Assert.True(created.Succeeded);
            itemId = created.RecId;
            userName = (await app.Employees.SingleAsync(e => e.RecId == employee)).Email!.Split('@')[0];
            companies = await app.Companies.ToDictionaryAsync(c => c.DataAreaId, c => c.RecId);
        }

        using var factory = new AppFactory(configure: services =>
        {
            PostgreSqlOrderHttpTests.UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            PostgreSqlOrderHttpTests.UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        var testPassword = Guid.NewGuid().ToString("N") + "Aa1!";
        var account = await factory.SeedUserAsync(userName, testPassword, "Sprzedaż");
        await factory.SetMembershipAsync(account, companies["DEV1"], true);
        await factory.SetMembershipAsync(account, companies["DEV2"], true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, userName, testPassword)).StatusCode);

        var details = await client.GetStringAsync($"/InventTables/Details/{itemId}?company=DEV1");
        Assert.Contains("name=\"__Company\" value=\"DEV1\"", details);
        var select = await client.GetStringAsync("/Company/Select");
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Company/Select", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["company"] = "DEV2", ["returnUrl"] = "/", ["__RequestVerificationToken"] = FormToken(select) }))).StatusCode);

        var version = (await ReadAsync(db, itemId)).Version.ToString();
        Assert.Contains($"name=\"version\" value=\"{version}\"", details);
        var toggleForm = new Dictionary<string, string> { ["__RequestVerificationToken"] = FormToken(details), ["version"] = version };
        var toggleUrl = $"/InventTables/ToggleStatus/{itemId}";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(toggleUrl, new FormUrlEncodedContent(toggleForm))).StatusCode);
        Assert.True((await ReadAsync(db, itemId)).IsActive);

        toggleForm["__Company"] = "DEV2";
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync(toggleUrl, new FormUrlEncodedContent(toggleForm))).StatusCode);
        toggleForm["__Company"] = "DEV1";
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync(toggleUrl, new FormUrlEncodedContent(toggleForm))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync(toggleUrl, new FormUrlEncodedContent(toggleForm))).StatusCode);
        Assert.False((await ReadAsync(db, itemId)).IsActive);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Item_card_belongs_to_one_company_and_its_code_repeats_only_across_companies(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var (user, scope) = Actor(employee);
        using var _ = scope;

        long own, foreign;
        await using (var app = db.NewApp(user))
        {
            var r1 = await new ItemCardService(app, user, Dev1).CreateAsync(Input(d, "SAME-1", ItemKinds.Goods, FulfillmentMethods.Purchase));
            var r2 = await new ItemCardService(app, user, Dev2).CreateAsync(Input(d, "SAME-1", ItemKinds.Service, FulfillmentMethods.OwnWork));
            Assert.True(r1.Succeeded && r2.Succeeded, string.Join("; ", r1.Errors.Concat(r2.Errors).Select(e => e.Value)));
            (own, foreign) = (r1.RecId, r2.RecId);
            // Ten sam kod drugi raz w tej samej spółce: czytelny błąd pola.
            var again = await new ItemCardService(app, user, Dev1).CreateAsync(Input(d, "SAME-1", ItemKinds.Goods, FulfillmentMethods.Purchase));
            Assert.Equal(ItemCardService.DuplicateCodeMessage, again.Errors[nameof(InventTableVM.ItemId)]);
        }
        Assert.Equal(("DEV1", "DEV2"), ((await ReadAsync(db, own)).DataAreaId, (await ReadAsync(db, foreign)).DataAreaId));

        // Kartoteka innej spółki jest dla karty i usługi nieistniejąca: odczyt, edycja, wycofanie i usunięcie.
        await using (var app = db.NewApp(user))
        {
            var controller = new InventTablesController(app, null!, null!, user, Dev2);
            Assert.IsType<NotFoundResult>(await controller.Details(own));
            Assert.IsType<NotFoundResult>(await controller.Edit(own));
            Assert.IsType<NotFoundResult>(await controller.Delete(own));
            Assert.IsType<NotFoundResult>(await controller.ToggleStatus(own, (await ReadAsync(db, own)).Version));
            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(own, (await ReadAsync(db, own)).Version));
            var service = new ItemCardService(app, user, Dev2);
            var form = Form(await ReadAsync(db, own));
            form.ItemName = "Przejęta";
            Assert.True((await service.UpdateAsync(form)).NotFound);
            Assert.Equal(new[] { foreign }, await (await service.OwnAsync()).Select(i => i.RecId).ToListAsync());
        }
        var unchanged = await ReadAsync(db, own);
        Assert.Equal(("Kartoteka SAME-1", true), (unchanged.ItemName, unchanged.IsActive));

        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        // Baza: duplikat kodu w spółce odrzuca indeks, a spółki kartoteki nie można zmienić.
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand($"""
            INSERT INTO erp."InventTable" ("DataAreaId", "ItemId", "ItemName", "ItemKind", "FulfillmentMethod", "IsActive", "CurrencyId", "UnitId", "InventGroupId", "InventTypeId")
            VALUES ('DEV1', 'SAME-1', 'Kopia', 'GOODS', 'PURCHASE', true, {d.Currency}, {d.Unit}, {d.Group}, {d.Type})
            """, sql).ExecuteNonQueryAsync());
        Assert.Equal((PostgresErrorCodes.UniqueViolation, "UQ_InventTable_Company_ItemId"), (duplicate.SqlState, duplicate.ConstraintName));
        var moved = await Assert.ThrowsAsync<PostgresException>(() =>
            new NpgsqlCommand($"""UPDATE erp."InventTable" SET "DataAreaId" = 'DEV2' WHERE "RecId" = {own}""", sql).ExecuteNonQueryAsync());
        Assert.Equal((PostgresErrorCodes.CheckViolation, "CK_InventTable_DataAreaIdImmutable"), (moved.SqlState, moved.ConstraintName));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_cards_with_one_code_conflict_only_within_a_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var (user, scope) = Actor(employee);
        using var _ = scope;

        // Pierwsza sesja zapisuje kod w niezatwierdzonej transakcji: druga nie widzi go przy walidacji, więc rozstrzyga indeks.
        async Task<ItemResult> ParallelAsync(ICompanyContext first, ICompanyContext second, string code)
        {
            await using var app = db.NewApp(user);
            await using var tx = await app.Database.BeginTransactionAsync();
            Assert.True((await new ItemCardService(app, user, first).CreateAsync(Input(d, code, ItemKinds.Goods, FulfillmentMethods.Purchase))).Succeeded);
            var other = Task.Run(async () =>
            {
                await using var app2 = db.NewApp(user);
                return await new ItemCardService(app2, user, second).CreateAsync(Input(d, code, ItemKinds.Goods, FulfillmentMethods.Purchase));
            });
            if (first == second) await WaitForLockWaitersAsync(db, 1);
            await tx.CommitAsync();
            return await other;
        }

        var sameCompany = await ParallelAsync(Dev1, Dev1, "PAR-1");
        Assert.Equal(ItemCardService.DuplicateCodeMessage, sameCompany.Errors[nameof(InventTableVM.ItemId)]);
        // Kontrola negatywna: ten sam kod w drugiej spółce nie czeka i zapisuje się.
        Assert.True((await ParallelAsync(Dev1, Dev2, "PAR-2")).Succeeded);

        await using var read = db.NewApp();
        Assert.Equal(1, await read.InventTables.CountAsync(i => i.ItemId == "PAR-1"));
        Assert.Equal(new[] { "DEV1", "DEV2" }, await read.InventTables.Where(i => i.ItemId == "PAR-2").Select(i => i.DataAreaId).OrderBy(x => x).ToListAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Document_lines_accept_only_items_of_the_document_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var dev1Item = await db.ItemAsync("DEV1");
        var dev2Item = await db.ItemAsync("DEV2");
        var quotation = await db.AddQuotationAsync("DEV2", "OF-ITEM-2", f.Cust2, null);
        await db.MakeEditableAsync(quotation);
        var (user, scope) = Actor(employee);
        using var _ = scope;

        // Oferta: kontroler przyjmuje tylko kartotekę spółki oferty.
        long line;
        await using (var app = db.NewApp(user))
        {
            var lines = new SalesQuotationLinesController(app, Dev2, user);
            Assert.IsType<BadRequestObjectResult>(await lines.Add(quotation, new SalesQuotationLineInput { ItemId = dev1Item, Qty = 1m, SalesPrice = 1m }));
            Assert.IsType<JsonResult>(await lines.Add(quotation, new SalesQuotationLineInput { ItemId = dev2Item, Qty = 1m, SalesPrice = 1m }));
            line = await app.SalesQuotationLines.Where(l => l.QuotationId == quotation).Select(l => l.RecId).SingleAsync();
        }

        // Zamówienie: pozycja z obcą kartoteką nie powstaje także z pominięciem kontrolera.
        var order = await db.AddOrderAsync("DEV2", "SO-ITEM-2", f.Cust2, null, employee);
        await using (var app = db.NewApp())
        {
            app.SalesOrderLines.Add(new SalesOrderLine { SalesOrderId = order, LineNumber = 1, ItemId = dev1Item, Qty = 1m, SalesPrice = 1m, TotalLineAmount = 1m });
            var refused = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            var pg = Assert.IsType<PostgresException>(refused.InnerException);
            Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_SalesOrderLine_InventTable_Company"), (pg.SqlState, pg.ConstraintName));
        }
        long orderLine;
        await using (var app = db.NewApp())
        {
            var ok = new SalesOrderLine { SalesOrderId = order, LineNumber = 1, ItemId = dev2Item, Qty = 1m, SalesPrice = 1m, TotalLineAmount = 1m };
            app.SalesOrderLines.Add(ok);
            await app.SaveChangesAsync();
            orderLine = ok.RecId;
        }

        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        async Task<PostgresException> Refused(string text) => await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand(text, sql).ExecuteNonQueryAsync());
        var quoted = await Refused($"""UPDATE erp."SalesQuotationLine" SET "ItemId" = {dev1Item} WHERE "RecId" = {line}""");
        Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_SalesQuotationLine_InventTable"), (quoted.SqlState, quoted.ConstraintName));
        var ordered = await Refused($"""UPDATE erp."SalesOrderLine" SET "ItemId" = {dev1Item} WHERE "RecId" = {orderLine}""");
        Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_SalesOrderLine_InventTable_Company"), (ordered.SqlState, ordered.ConstraintName));
        // Spółka zamówienia jest stała, więc pozycja nie trafi do innej spółki razem z zamówieniem.
        var moved = await Refused($"""UPDATE erp."SalesOrder" SET "DataAreaId" = 'DEV1' WHERE "RecId" = {order}""");
        Assert.Equal((PostgresErrorCodes.CheckViolation, "CK_SalesOrder_DataAreaIdImmutable"), (moved.SqlState, moved.ConstraintName));
        // Pozycja faktury wskazuje kartotekę tym samym złożonym kluczem co pozycja oferty.
        var invoiceKey = (string)(await new NpgsqlCommand(
            """SELECT pg_get_constraintdef(oid) FROM pg_constraint WHERE conname = 'FK_SalesInvoiceLine_InventTable'""", sql).ExecuteScalarAsync())!;
        Assert.Contains("(\"DataAreaId\", \"ItemId\") REFERENCES erp.\"InventTable\"(\"DataAreaId\", \"RecId\")", invoiceKey);

        await using var read = db.NewApp();
        Assert.Equal(dev2Item, (await read.SalesQuotationLines.SingleAsync(l => l.RecId == line)).ItemId);
        Assert.Equal(dev2Item, (await read.SalesOrderLines.SingleAsync(l => l.RecId == orderLine)).ItemId);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Upgrade_assigns_items_to_the_company_of_their_documents_and_stops_when_it_cannot(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var q1 = await db.AddQuotationAsync("DEV1", "UPG-Q1", f.Cust1, null);
        var q2 = await db.AddQuotationAsync("DEV2", "UPG-Q2", f.Cust2, null);
        var order = await db.AddOrderAsync("DEV1", "UPG-SO", f.Cust1, null, employee);

        // Dane w kształcie sprzed migracji (kody różne między spółkami, jak przy globalnym indeksie UQ_ItemId).
        long a, b, c, shared, sharedLine;
        await using (var app = db.NewApp())
        {
            InventTable Item(string company, string code) => new()
            {
                DataAreaId = company, ItemId = code, ItemName = code, ItemKind = ItemKinds.Goods, FulfillmentMethod = FulfillmentMethods.Purchase,
                IsActive = true, CurrencyId = d.Currency, UnitId = d.Unit, InventGroupId = d.Group, InventTypeId = d.Type
            };
            var items = new[] { Item("DEV2", "UPG-A"), Item("DEV1", "UPG-B"), Item("DEV1", "UPG-C"), Item("DEV1", "UPG-D") };
            app.InventTables.AddRange(items);
            await app.SaveChangesAsync();
            (a, b, c, shared) = (items[0].RecId, items[1].RecId, items[2].RecId, items[3].RecId);
            SalesQuotationLine QLine(string company, long q, int no, long item) => new()
            {
                DataAreaId = company, QuotationId = q, LineNum = no, ItemId = item, UnitId = d.Unit, Description = "upg",
                SalesQty = 1, SalesPrice = 1, LineAmount = 1, CreatedDateTime = DateTime.UtcNow
            };
            var lineA = QLine("DEV2", q2, 1, a);
            var lineD = QLine("DEV2", q2, 2, a);
            app.SalesQuotationLines.AddRange(lineA, lineD, QLine("DEV1", q1, 1, shared));
            app.SalesOrderLines.Add(new SalesOrderLine { SalesOrderId = order, LineNumber = 1, ItemId = b, Qty = 1m, SalesPrice = 1m, TotalLineAmount = 1m });
            await app.SaveChangesAsync();
            sharedLine = lineD.RecId;
        }
        const string previous = "20261218233129_PurchOrderLineItemForeignKey";
        await using (var app = db.NewApp())
            await app.GetService<IMigrator>().MigrateAsync(previous);

        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        async Task Exec(string text) => await new NpgsqlCommand(text, sql).ExecuteNonQueryAsync();
        async Task<string> UpgradeErrorAsync()
        {
            await using var app = db.NewApp();
            var pg = Assert.IsType<PostgresException>(await Assert.ThrowsAnyAsync<Exception>(() => app.Database.MigrateAsync()));
            Assert.Equal("P0001", pg.SqlState);
            return pg.MessageText;
        }
        // Przed migracją kartoteka była globalna: D trafiła do dokumentów dwóch spółek.
        await Exec($"""UPDATE erp."SalesQuotationLine" SET "ItemId" = {shared} WHERE "RecId" = {sharedLine}""");
        Assert.Equal("Kartoteki uzyte w dokumentach wielu spolek: 1. Rozdziel je na kartoteki spolek przed migracja InventTableCompany.", await UpgradeErrorAsync());

        await Exec($"""DELETE FROM erp."SalesQuotationLine" WHERE "RecId" = {sharedLine}""");
        Assert.Equal("Kartoteki bez dokumentow, ktorych spolki nie da sie ustalic (wiele spolek): 1. Usun je albo uzyj w dokumencie spolki przed migracja InventTableCompany.",
            await UpgradeErrorAsync());

        await Exec($"""DELETE FROM erp."InventTable" WHERE "RecId" = {c}""");
        await using (var app = db.NewApp())
            await app.Database.MigrateAsync();
        await using var read = db.NewApp();
        var companies = await read.InventTables.Where(i => i.ItemId.StartsWith("UPG-")).ToDictionaryAsync(i => i.RecId, i => i.DataAreaId);
        Assert.Equal(new Dictionary<long, string> { [a] = "DEV2", [b] = "DEV1", [shared] = "DEV1" }, companies);
    }
}
