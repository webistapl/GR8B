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
public class PostgreSqlItemCardTests
{
    private sealed record Dicts(long Unit, long Currency, long Group, long Type, long Vendor);

    private static async Task<Dicts> DictionariesAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var app = db.NewApp();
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
        var service = new ItemCardService(app, user);

        Assert.Equal(new[] { "jednostek miary", "walut", "grup towarowych", "typów produktu" }, await service.MissingDictionariesAsync());
        var controller = new InventTablesController(app, null!, null!, user);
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
        var row = new InventTable { ItemId = "RAW-1", ItemName = "Raw", ItemKind = ItemKinds.Goods, FulfillmentMethod = FulfillmentMethods.Purchase, IsActive = true };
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
            var service = new ItemCardService(app, user);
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
            var service = new ItemCardService(app, user);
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
            var service = new ItemCardService(app, user);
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
            var controller = new InventTablesController(app, null!, null!, user);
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
