using Gr8B.Companies;
using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// TSK-015 (US-008) na PostgreSQL: kartoteka towaru/usługi bez domyślnych RecId słowników, rodzaj odrębny od sposobu
/// realizacji, kontrola wersji i wycofanie zamiast usunięcia kartoteki użytej w dokumentach.
/// </summary>
public partial class PostgreSqlItemCardTests
{
    private sealed record Dicts(long Unit, long Currency, long Group, long Type, long Vendor);

    /// <summary>Spółka kartotek w testach karty; kartoteka jest spółkowa (decyzja 4.1).</summary>
    private static readonly ICompanyContext Dev1 = new FixedCompanyContext("DEV1");

    private static async Task<Dicts> DictionariesAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var app = db.NewApp();
        await app.EnsureCompanyAsync("DEV1");
        var currency = new CurrencyTable { CurrencyCode = "ICU", CurrencyName = "Item currency", IsActive = true };
        var unit = new UnitTable { UnitId = "ICU", UnitName = "Item unit", IsActive = true };
        var vendor = new VendTable { VendAlias = "ICV", VendName = "Item vendor" };
        var group = new InventGroupTable { InventGroupAlias = "ICG", InventGroupName = "Item group", IsActive = true };
        var type = new InventTypeTable { TypeCode = "ICT", TypeName = "Item type", IsActive = true };
        app.AddRange(currency, unit, vendor, group, type);
        await app.SaveChangesAsync();
        return new Dicts(unit.RecId, currency.RecId, group.RecId, type.RecId, vendor.RecId);
    }

    private static InventTableVM Input(Dicts d, string itemId, string kind, string method, long? vendor = null) => new()
    {
        ItemId = itemId, ItemName = "Kartoteka " + itemId, ItemKind = kind, FulfillmentMethod = method, IsActive = true,
        UnitId = d.Unit, CurrencyId = d.Currency, InventGroupId = d.Group, InventTypeId = d.Type, VendorId = vendor, Price = 10m
    };

    private static (UserContextService User, IDisposable Scope) Actor(long employee)
    {
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        return (user, user.BeginScope(new Actor("item-account", "items"), employee));
    }

    private static async Task<InventTable> ReadAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, long id)
    {
        await using var app = db.NewApp();
        return await app.InventTables.AsNoTracking().SingleAsync(i => i.RecId == id);
    }

    private static InventTableVM Form(InventTable i) => new()
    {
        RecId = i.RecId, Version = i.Version, ItemId = i.ItemId, ItemName = i.ItemName, ItemKind = i.ItemKind,
        FulfillmentMethod = i.FulfillmentMethod, UnitId = i.UnitId, CurrencyId = i.CurrencyId, InventGroupId = i.InventGroupId,
        InventTypeId = i.InventTypeId, VendorId = i.VendorId, IsActive = i.IsActive, Price = i.Price, PackQty = i.PackQty
    };

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task New_database_reports_missing_dictionaries_instead_of_default_record_ids(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var employee = await db.AddEmployeeAsync();
        var (user, scope) = Actor(employee);
        using var _ = scope;
        await using var app = db.NewApp(user);
        await app.EnsureCompanyAsync("DEV1");
        var service = new ItemCardService(app, user, Dev1);

        Assert.Equal(new[] { "jednostek miary", "walut", "grup towarowych", "typów produktu" }, await service.MissingDictionariesAsync());
        var controller = new InventTablesController(app, null!, null!, user, Dev1);
        var form = Assert.IsType<InventCreateVM>(Assert.IsType<ViewResult>(await controller.Create()).Model);
        Assert.Equal(4, form.MissingDictionaries.Count);
        Assert.Null(form.Invent.UnitId); // brak podstawionego RecId
        Assert.Null(form.Invent.CurrencyId);
        Assert.Null(form.Invent.InventTypeId);

        // Zapis bez wybranych słowników nie trafia do bazy z RecId=1 ani 11: każdy słownik ma czytelny błąd.
        var result = await service.CreateAsync(new InventTableVM { ItemId = "NEW-1", ItemName = "Nowa", ItemKind = ItemKinds.Goods, FulfillmentMethod = FulfillmentMethods.Purchase });
        Assert.False(result.Succeeded);
        Assert.Equal(new[] { "CurrencyId", "InventGroupId", "InventTypeId", "UnitId" }, result.Errors.Keys.Order().ToArray());
        Assert.Equal(0, await app.InventTables.CountAsync());

        // Baza nie ma już wartości domyślnych słowników: pominięta waluta to błąd FK, a nie waluta 11.
        var row = new InventTable { DataAreaId = "DEV1", ItemId = "RAW-1", ItemName = "Raw", ItemKind = ItemKinds.Goods, FulfillmentMethod = FulfillmentMethods.Purchase, IsActive = true };
        app.InventTables.Add(row);
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        Assert.StartsWith("FK_InventTable_", ((PostgresException)ex.InnerException!).ConstraintName);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Kind_is_independent_of_fulfillment_and_the_database_rejects_unknown_codes(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var (user, scope) = Actor(employee);
        using var _ = scope;
        long madeToOrder, assembly, bought;
        await using (var app = db.NewApp(user))
        {
            var service = new ItemCardService(app, user, Dev1);
            // Wyrób na zamówienie: towar realizowany przez produkcję; montaż: usługa z pracy własnej, bez dostawcy.
            var r1 = await service.CreateAsync(Input(d, " WYR-1 ", ItemKinds.Goods, FulfillmentMethods.Production));
            var r2 = await service.CreateAsync(Input(d, "MONT-1", ItemKinds.Service, FulfillmentMethods.OwnWork));
            var r3 = await service.CreateAsync(Input(d, "MAT-1", ItemKinds.Goods, FulfillmentMethods.Purchase, d.Vendor));
            Assert.True(r1.Succeeded && r2.Succeeded && r3.Succeeded, string.Join("; ", r1.Errors.Concat(r2.Errors).Concat(r3.Errors).Select(e => e.Value)));
            (madeToOrder, assembly, bought) = (r1.RecId, r2.RecId, r3.RecId);

            Assert.Contains("już istnieje", (await service.CreateAsync(Input(d, "WYR-1", ItemKinds.Goods, FulfillmentMethods.Purchase))).Errors["ItemId"]);
            var bad = await service.CreateAsync(Input(d, "BAD-1", "PRODUCT", "MAKE"));
            Assert.Equal(new[] { "FulfillmentMethod", "ItemKind" }, bad.Errors.Keys.Order().ToArray());
            Assert.Contains("nie istnieje", (await service.CreateAsync(Input(d, "BAD-2", ItemKinds.Goods, FulfillmentMethods.Purchase, -5))).Errors["VendorId"]);
        }
        var wyr = await ReadAsync(db, madeToOrder);
        Assert.Equal(("WYR-1", ItemKinds.Goods, FulfillmentMethods.Production), (wyr.ItemId, wyr.ItemKind, wyr.FulfillmentMethod));
        Assert.Equal(employee, wyr.CreatedBy);
        var mont = await ReadAsync(db, assembly);
        Assert.Equal((ItemKinds.Service, FulfillmentMethods.OwnWork, (long?)null), (mont.ItemKind, mont.FulfillmentMethod, mont.VendorId));
        Assert.Equal(d.Vendor, (await ReadAsync(db, bought)).VendorId);

        async Task<string?> Constraint(Action<InventTable> change)
        {
            await using var app = db.NewApp();
            change(await app.InventTables.SingleAsync(i => i.RecId == bought));
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ((PostgresException)ex.InnerException!).ConstraintName;
        }
        Assert.Equal("CK_InventTable_ItemKind", await Constraint(i => i.ItemKind = "PRODUCT"));
        Assert.Equal("CK_InventTable_FulfillmentMethod", await Constraint(i => i.FulfillmentMethod = "MAKE"));
        Assert.Equal("FK_InventTable_Unit", await Constraint(i => i.UnitId = -1));
        Assert.Equal("FK_InventTable_Vendor", await Constraint(i => i.VendorId = -1));
    }

    /// <summary>Czeka, aż dokładnie <paramref name="expected"/> sesji tej bazy czeka na blokadę wiersza.</summary>
    private static async Task WaitForLockWaitersAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, int expected)
    {
        await using var probe = new NpgsqlConnection(db.ConnectionString);
        await probe.OpenAsync();
        long waiting = 0;
        for (var i = 0; i < 200 && waiting < expected; i++)
        {
            await Task.Delay(50);
            waiting = (long)(await new NpgsqlCommand(
                "SELECT count(*) FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND datname = current_database()", probe).ExecuteScalarAsync())!;
        }
        Assert.Equal(expected, waiting);
    }

    private static SalesQuotationLine Line(long quotation, int lineNum, long item, long unit) => new()
    {
        DataAreaId = "DEV1", QuotationId = quotation, LineNum = lineNum, ItemId = item, UnitId = unit, Description = "race",
        SalesQty = 1, SalesPrice = 10, LineAmount = 10, CreatedDateTime = DateTime.UtcNow
    };

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Kind_change_and_a_parallel_document_line_cannot_leave_a_used_item_with_a_changed_kind(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var quotation = await db.AddQuotationAsync("DEV1", "OF-RACE", f.Cust1, null);
        var (user, scope) = Actor(employee);
        using var _ = scope;
        long first, second;
        await using (var app = db.NewApp(user))
        {
            var service = new ItemCardService(app, user, Dev1);
            first = (await service.CreateAsync(Input(d, "RACE-1", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
            second = (await service.CreateAsync(Input(d, "RACE-2", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
        }

        // 1. Dokument przed zmianą rodzaju: pozycja jest zapisana, ale niezatwierdzona, gdy aplikacja sprawdza użycie
        //    (nie widzi jej) i zapisuje zmianę. Zmiana czeka na transakcję dokumentu i po jej zatwierdzeniu jest odrzucona.
        await using (var doc = db.NewApp())
        {
            await using var tx = await doc.Database.BeginTransactionAsync();
            doc.SalesQuotationLines.Add(Line(quotation, 1, first, d.Unit));
            await doc.SaveChangesAsync();

            var form = Form(await ReadAsync(db, first));
            form.ItemKind = ItemKinds.Service;
            var change = Task.Run(async () =>
            {
                await using var app = db.NewApp(user);
                return await new ItemCardService(app, user, Dev1).UpdateAsync(form);
            });
            await WaitForLockWaitersAsync(db, 1);
            await tx.CommitAsync();
            var refused = await change;
            Assert.Equal(ItemCardService.KindOfUsedMessage, refused.Errors[nameof(InventTableVM.ItemKind)]);
        }
        Assert.Equal(ItemKinds.Goods, (await ReadAsync(db, first)).ItemKind);

        // 2. Zmiana rodzaju przed dokumentem: pozycja czeka na zatwierdzenie zmiany i powstaje już dla nowego rodzaju.
        await using (var kind = new NpgsqlConnection(db.ConnectionString))
        {
            await kind.OpenAsync();
            await using var tx = await kind.BeginTransactionAsync();
            await new NpgsqlCommand($"""UPDATE erp."InventTable" SET "ItemKind" = 'SERVICE' WHERE "RecId" = {second}""", kind, tx).ExecuteNonQueryAsync();
            var line = Task.Run(async () =>
            {
                await using var doc = db.NewApp();
                doc.SalesQuotationLines.Add(Line(quotation, 2, second, d.Unit));
                await doc.SaveChangesAsync();
            });
            await WaitForLockWaitersAsync(db, 1);
            await tx.CommitAsync();
            await line;
        }
        Assert.Equal(ItemKinds.Service, (await ReadAsync(db, second)).ItemKind);

        // Od teraz kartoteka jest użyta: także bezpośredni zapis z pominięciem aplikacji nie zmieni jej rodzaju.
        await using (var sql = new NpgsqlConnection(db.ConnectionString))
        {
            await sql.OpenAsync();
            var pg = await Assert.ThrowsAsync<PostgresException>(() =>
                new NpgsqlCommand($"""UPDATE erp."InventTable" SET "ItemKind" = 'GOODS' WHERE "RecId" = {second}""", sql).ExecuteNonQueryAsync());
            Assert.Equal(ItemCardService.KindOfUsedConstraint, pg.ConstraintName);
            // Inne pola użytej kartoteki (np. nazwa) wolno zmieniać; trigger dotyczy tylko rodzaju.
            await new NpgsqlCommand($"""UPDATE erp."InventTable" SET "ItemName" = 'Zmieniona' WHERE "RecId" = {second}""", sql).ExecuteNonQueryAsync();
        }
        await using (var read = db.NewApp())
            Assert.Equal(2, await read.SalesQuotationLines.CountAsync(l => l.QuotationId == quotation));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Kind_change_and_a_parallel_purchase_line_cannot_leave_a_used_item_with_a_changed_kind(string variable)
    {
        // Pozycja zakupu nie ma dziś ścieżki zapisu w aplikacji: zapis idzie bezpośrednio przez EF, tak jak zrobiłby to
        // przyszły kod (#171) albo ręczny SQL. FK_PurchOrderLine_InventTable blokuje kartotekę jak przy innych pozycjach.
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var fixtures = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var (user, scope) = Actor(employee);
        using var _ = scope;
        long first, second, order;
        await using (var app = db.NewApp(user))
        {
            var service = new ItemCardService(app, user, Dev1);
            first = (await service.CreateAsync(Input(d, "PRACE-1", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
            second = (await service.CreateAsync(Input(d, "PRACE-2", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
            var po = new PurchOrder { PurchOrderId = "PO-RACE", DataAreaId = "DEV1", ProjId = fixtures.Proj1, VendId = d.Vendor, CurrencyCode = d.Currency, RequestKey = Guid.NewGuid(), CreatedByEmployeeId = employee, CreatedByAccount = "items" };
            app.PurchOrders.Add(po);
            await app.SaveChangesAsync();
            order = po.RecId;
        }
        PurchOrderLine PurchLine(long item) => new() { PurchOrderId = order, ItemId = item, Unit = d.Unit, DiscountAmount = 0, DiscountPercentage = 0, LineNumber = item == first ? 1 : 2, QtyOrdered = 1, Price = 10, TotalAmount = 10 };

        // 1. Pozycja zakupu przed zmianą rodzaju: zmiana czeka na transakcję zakupu i po jej zatwierdzeniu jest odrzucona.
        await using (var doc = db.NewApp())
        {
            await using var tx = await doc.Database.BeginTransactionAsync();
            doc.PurchOrderLines.Add(PurchLine(first));
            await doc.SaveChangesAsync();

            var form = Form(await ReadAsync(db, first));
            form.ItemKind = ItemKinds.Service;
            var change = Task.Run(async () =>
            {
                await using var app = db.NewApp(user);
                return await new ItemCardService(app, user, Dev1).UpdateAsync(form);
            });
            await WaitForLockWaitersAsync(db, 1);
            await tx.CommitAsync();
            Assert.Equal(ItemCardService.KindOfUsedMessage, (await change).Errors[nameof(InventTableVM.ItemKind)]);
        }
        Assert.Equal(ItemKinds.Goods, (await ReadAsync(db, first)).ItemKind);

        // 2. Zmiana rodzaju przed pozycją zakupu: pozycja czeka na zatwierdzenie zmiany i powstaje dla nowego rodzaju.
        await using (var kind = new NpgsqlConnection(db.ConnectionString))
        {
            await kind.OpenAsync();
            await using var tx = await kind.BeginTransactionAsync();
            await new NpgsqlCommand($"""UPDATE erp."InventTable" SET "ItemKind" = 'SERVICE' WHERE "RecId" = {second}""", kind, tx).ExecuteNonQueryAsync();
            var line = Task.Run(async () =>
            {
                await using var doc = db.NewApp();
                doc.PurchOrderLines.Add(PurchLine(second));
                await doc.SaveChangesAsync();
            });
            await WaitForLockWaitersAsync(db, 1);
            await tx.CommitAsync();
            await line;
        }
        Assert.Equal(ItemKinds.Service, (await ReadAsync(db, second)).ItemKind);

        await using (var sql = new NpgsqlConnection(db.ConnectionString))
        {
            await sql.OpenAsync();
            // Od teraz kartoteka jest użyta przez zakup: zmiana rodzaju odrzucona także bezpośrednio w bazie.
            var used = await Assert.ThrowsAsync<PostgresException>(() =>
                new NpgsqlCommand($"""UPDATE erp."InventTable" SET "ItemKind" = 'GOODS' WHERE "RecId" = {second}""", sql).ExecuteNonQueryAsync());
            Assert.Equal(ItemCardService.KindOfUsedConstraint, used.ConstraintName);
            // Pozycja zakupu z nieistniejącą kartoteką nie powstaje (brak sieroty, jak przy FK).
            var orphan = await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand(
                $"""INSERT INTO erp."PurchOrderLine" ("PurchOrderId", "ItemId", "PurchOrderLineStatus", "DiscountAmount", "DiscountPercentage", "TotalAmount", "LineNumber", "Unit", "QtyOrdered", "Price") VALUES ({order}, 999999, 0, 0, 0, 0, 3, {d.Unit}, 1, 0)""",
                sql).ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, orphan.SqlState);
        }
        await using (var read = db.NewApp())
            Assert.Equal(2, await read.PurchOrderLines.CountAsync(l => l.PurchOrderId == order));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Item_used_by_a_purchase_line_cannot_be_deleted_directly_or_in_parallel(string variable)
    {
        // Review P1: bez FK bezpośredni DELETE kartoteki zostawiał PurchOrderLine.ItemId bez źródła, a usunięcie czekające
        // równolegle nie sprawdzało już użycia. Teraz decyduje FK w obu kolejnościach transakcji.
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var fixtures = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var (user, scope) = Actor(employee);
        using var _ = scope;
        long used, first, second, order;
        await using (var app = db.NewApp(user))
        {
            var service = new ItemCardService(app, user, Dev1);
            used = (await service.CreateAsync(Input(d, "PDEL-0", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
            first = (await service.CreateAsync(Input(d, "PDEL-1", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
            second = (await service.CreateAsync(Input(d, "PDEL-2", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
            var po = new PurchOrder { PurchOrderId = "PO-DEL", DataAreaId = "DEV1", ProjId = fixtures.Proj1, VendId = d.Vendor, CurrencyCode = d.Currency, RequestKey = Guid.NewGuid(), CreatedByEmployeeId = employee, CreatedByAccount = "items" };
            app.PurchOrders.Add(po);
            await app.SaveChangesAsync();
            order = po.RecId;
            app.PurchOrderLines.Add(new PurchOrderLine { PurchOrderId = order, ItemId = used, Unit = d.Unit, DiscountAmount = 0, DiscountPercentage = 0, LineNumber = 3, QtyOrdered = 1, Price = 10, TotalAmount = 10 });
            await app.SaveChangesAsync();
        }
        PurchOrderLine PurchLine(long item) => new() { PurchOrderId = order, ItemId = item, Unit = d.Unit, DiscountAmount = 0, DiscountPercentage = 0, LineNumber = item == first ? 1 : 2, QtyOrdered = 1, Price = 10, TotalAmount = 10 };

        // Bezpośredni DELETE użytej kartoteki z pominięciem aplikacji: FK odmawia, pozycja zachowuje źródło.
        await using (var sql = new NpgsqlConnection(db.ConnectionString))
        {
            await sql.OpenAsync();
            var pg = await Assert.ThrowsAsync<PostgresException>(() =>
                new NpgsqlCommand($"""DELETE FROM erp."InventTable" WHERE "RecId" = {used}""", sql).ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
        }
        Assert.NotNull(await ReadAsync(db, used));

        // 1. Pozycja zakupu przed usunięciem: usunięcie w aplikacji (sprawdzenie użycia nie widzi niezatwierdzonej pozycji)
        //    czeka na transakcję pozycji, po czym baza je odrzuca, a usługa zwraca komunikat o użyciu.
        await using (var doc = db.NewApp())
        {
            await using var tx = await doc.Database.BeginTransactionAsync();
            doc.PurchOrderLines.Add(PurchLine(first));
            await doc.SaveChangesAsync();
            var version = (await ReadAsync(db, first)).Version;
            var delete = Task.Run(async () =>
            {
                await using var app = db.NewApp(user);
                return await new ItemCardService(app, user, Dev1).DeleteAsync(first, version);
            });
            await WaitForLockWaitersAsync(db, 1);
            await tx.CommitAsync();
            Assert.Equal(ItemCardService.UsedMessage, Assert.Single((await delete).Errors).Value);
        }
        Assert.NotNull(await ReadAsync(db, first));

        // 2. Usunięcie przed pozycją: pozycja czeka na transakcję usunięcia i po jej zatwierdzeniu nie powstaje (brak sieroty).
        await using (var del = new NpgsqlConnection(db.ConnectionString))
        {
            await del.OpenAsync();
            await using var tx = await del.BeginTransactionAsync();
            await new NpgsqlCommand($"""DELETE FROM erp."InventTable" WHERE "RecId" = {second}""", del, tx).ExecuteNonQueryAsync();
            var line = Task.Run(async () =>
            {
                await using var doc = db.NewApp();
                doc.PurchOrderLines.Add(PurchLine(second));
                await doc.SaveChangesAsync();
            });
            await WaitForLockWaitersAsync(db, 1);
            await tx.CommitAsync();
            var refused = await Assert.ThrowsAsync<DbUpdateException>(() => line);
            var pg = Assert.IsType<PostgresException>(refused.InnerException);
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, pg.SqlState);
        }

        await using var read = db.NewApp();
        Assert.False(await read.InventTables.AnyAsync(i => i.RecId == second));
        Assert.Equal(new[] { used, first }.Order(), (await read.PurchOrderLines.Where(l => l.PurchOrderId == order).Select(l => l.ItemId).ToListAsync()).Order());
        // Żadna pozycja zakupu nie wskazuje nieistniejącej kartoteki.
        Assert.False(await read.PurchOrderLines.AnyAsync(l => !read.InventTables.Any(i => i.RecId == l.ItemId)));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Used_item_is_retired_not_deleted_and_stale_edits_conflict(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var d = await DictionariesAsync(db);
        var quotation = await db.AddQuotationAsync("DEV1", "OF-ITEM", f.Cust1, null);
        await db.AddLineAsync("DEV1", quotation, 1);
        var used = await db.ItemAsync(); // kartoteka pozycji oferty
        var (user, scope) = Actor(employee);
        using var _ = scope;

        long unused;
        await using (var app = db.NewApp(user))
        {
            var service = new ItemCardService(app, user, Dev1);
            unused = (await service.CreateAsync(Input(d, "FREE-1", ItemKinds.Goods, FulfillmentMethods.Purchase))).RecId;
            Assert.True(await service.IsUsedAsync(used));
            Assert.False(await service.IsUsedAsync(unused));

            // Użytej kartoteki nie usuwamy: historia dokumentu pozostaje.
            var item = await ReadAsync(db, used);
            var refused = await service.DeleteAsync(used, item.Version);
            Assert.Equal(ItemCardService.UsedMessage, Assert.Single(refused.Errors).Value);
        }
        Assert.NotNull(await ReadAsync(db, used));

        await using (var app = db.NewApp(user))
        {
            var service = new ItemCardService(app, user, Dev1);
            // Rodzaj użytej kartoteki jest stały (dostawa towaru i akceptacja usługi to inne realizacje).
            var form = Form(await ReadAsync(db, used));
            form.ItemKind = ItemKinds.Service;
            Assert.Contains("nie można zmienić jej rodzaju", (await service.UpdateAsync(form)).Errors["ItemKind"]);

            // Wycofanie (dezaktywacja) jest dozwolone, a nieaktywna już jednostka zostaje zachowana.
            await using (var dict = db.NewApp())
            {
                var unit = await dict.UnitTables.SingleAsync(u => u.RecId == form.UnitId);
                unit.IsActive = false;
                await dict.SaveChangesAsync();
            }
            form = Form(await ReadAsync(db, used));
            var stale = form.Version;
            form.IsActive = false;
            Assert.True((await service.UpdateAsync(form)).Succeeded);
            var retired = await ReadAsync(db, used);
            Assert.False(retired.IsActive);
            Assert.Equal(employee, retired.ModifiedBy);

            // Nowa kartoteka nie wybierze nieaktywnej jednostki.
            var inactive = Input(d, "FREE-2", ItemKinds.Goods, FulfillmentMethods.Purchase);
            inactive.UnitId = retired.UnitId;
            Assert.Contains("aktywną jednostkę", (await service.CreateAsync(inactive)).Errors["UnitId"]);

            // Zapis z nieaktualną wersją formularza jest konfliktem, nie nadpisaniem.
            form.Version = stale;
            form.ItemName = "Nadpisanie";
            Assert.Equal(ItemCardService.ConflictMessage, Assert.Single((await service.UpdateAsync(form)).Errors).Value);
            Assert.Equal(ItemCardService.ConflictMessage, Assert.Single((await service.DeleteAsync(unused, stale)).Errors).Value);
        }
        Assert.NotEqual("Nadpisanie", (await ReadAsync(db, used)).ItemName);

        // Nieużytą kartotekę można usunąć (kontroler: tylko z aktualną wersją).
        await using (var app = db.NewApp(user))
        {
            var controller = new InventTablesController(app, null!, null!, user, Dev1);
            var result = await controller.DeleteConfirmed(unused, (await ReadAsync(db, unused)).Version);
            Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
            Assert.False(await app.InventTables.AnyAsync(i => i.RecId == unused));
            // Użytą kontroler odsyła na kartę z komunikatem zamiast usuwać.
            var back = await controller.DeleteConfirmed(used, (await ReadAsync(db, used)).Version);
            Assert.Equal("Details", Assert.IsType<RedirectToActionResult>(back).ActionName);
            Assert.True(await app.InventTables.AnyAsync(i => i.RecId == used));
        }
    }
}
