using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>TSK-015 na PostgreSQL: kontakt należy do klienta tej samej spółki, listy pokazują nazwy, wycofanie nie usuwa.</summary>
public class PostgreSqlContactTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_a_contact_of_a_customer_from_another_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        await db.AddContactAsync("DEV1", f.Cust1, "Wlasny");

        var foreign = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddContactAsync("DEV2", f.Cust1, "Obcy"));
        Assert.Equal("FK_CrmContactPerson_CustTable", ((PostgresException)foreign.InnerException!).ConstraintName);
        var missing = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddContactAsync("DEV1", 987654321, "Brak"));
        Assert.Equal("23503", ((PostgresException)missing.InnerException!).SqlState);
        var company = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddContactAsync("NOPE", f.Cust1, "Spolka"));
        Assert.Equal("23503", ((PostgresException)company.InnerException!).SqlState);
        await using var verify = db.NewApp();
        Assert.Equal(1, await verify.CrmContactPeople.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Controller_scopes_contacts_by_company_shows_names_refuses_foreign_customers_and_withdraws_without_deleting(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
        var contact1 = await db.AddContactAsync("DEV1", f.Cust1, "Kowalski");

        CrmContactPersonsController In(AppDbContext app, string company) => new(app, new FixedCompanyContext(company), userContext);

        // Lista wyboru: nazwy klientów tylko bieżącej spółki, bez RecId i bez klienta innej spółki.
        await using (var app = db.NewApp(userContext))
        {
            var create = In(app, "DEV2");
            Assert.IsType<ViewResult>(await create.Create());
            SelectList list = create.ViewBag.CustAccount;
            var items = list.Select(i => i.Text).ToArray();
            Assert.Equal(new[] { "C2 - C2" }, items);
        }

        // Podstawienie klienta spółki DEV1 w DEV2 jest odrzucone przed zapisem.
        await using (var app = db.NewApp(userContext))
        {
            var controller = In(app, "DEV2");
            var result = await controller.Create(new CrmContactPerson { CustAccount = f.Cust1, FirstName = "Ala", LastName = "Obca" });
            Assert.IsType<ViewResult>(result);
            Assert.Contains(nameof(CrmContactPerson.CustAccount), controller.ModelState.Keys);
        }
        // Poprawny zapis w DEV2: spółka i autor ustawione po stronie serwera, a nie z formularza.
        await using (var app = db.NewApp(userContext))
        {
            var result = await In(app, "DEV2").Create(new CrmContactPerson { CustAccount = f.Cust2, FirstName = "Ola", LastName = "Nowak", DataAreaId = "DEV1", CreatedBy = 999 });
            Assert.IsType<RedirectToActionResult>(result);
        }
        long contact2;
        await using (var read = db.NewApp())
        {
            Assert.Equal(new[] { "Kowalski" }, await read.CrmContactPeople.Where(c => c.DataAreaId == "DEV1").Select(c => c.LastName).ToArrayAsync());
            var created = await read.CrmContactPeople.SingleAsync(c => c.LastName == "Nowak");
            Assert.Equal("DEV2", created.DataAreaId);
            Assert.Equal(employee, created.CreatedBy);
            contact2 = created.RecId;
        }

        // Spółka DEV1 nie widzi i nie zmienia kontaktu spółki DEV2.
        await using (var app = db.NewApp(userContext))
        {
            var dev1 = In(app, "DEV1");
            Assert.IsType<NotFoundResult>(await dev1.Details(contact2));
            Assert.IsType<NotFoundResult>(await dev1.Edit(contact2));
            Assert.IsType<NotFoundResult>(await dev1.DeleteConfirmed(contact2, 0));
        }

        // Stara strona edycji po nowszej zmianie: kontrolowany konflikt, bez nadpisania.
        uint stale;
        await using (var read = db.NewApp())
            stale = (await read.CrmContactPeople.AsNoTracking().SingleAsync(c => c.RecId == contact1)).Version;
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Edit(contact1, new CrmContactPerson { RecId = contact1, CustAccount = f.Cust1, FirstName = "Jan", LastName = "Kowalski-Nowy", IsActive = true, Version = stale }));
        await using (var app = db.NewApp(userContext))
        {
            var controller = In(app, "DEV1");
            var result = await controller.Edit(contact1, new CrmContactPerson { RecId = contact1, CustAccount = f.Cust1, FirstName = "Jan", LastName = "Nadpisanie", IsActive = true, Version = stale });
            var view = Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
            Assert.Equal("Kowalski-Nowy", Assert.IsType<CrmContactPerson>(view.Model).LastName);
        }

        // Wycofanie to dezaktywacja: wiersz zostaje, stara wersja daje konflikt.
        uint current;
        await using (var read = db.NewApp())
            current = (await read.CrmContactPeople.AsNoTracking().SingleAsync(c => c.RecId == contact1)).Version;
        await using (var app = db.NewApp(userContext))
            Assert.IsType<ConflictObjectResult>(await In(app, "DEV1").DeleteConfirmed(contact1, stale));
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").DeleteConfirmed(contact1, current));
        await using var verify = db.NewApp();
        var withdrawn = await verify.CrmContactPeople.SingleAsync(c => c.RecId == contact1);
        Assert.False(withdrawn.IsActive);
        Assert.Equal("Kowalski-Nowy", withdrawn.LastName);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Customer_form_has_no_default_record_ids_and_reports_missing_dictionaries(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable); // nowa baza bez słowników
        await using var app = db.NewApp();
        var controller = new CustTablesController(app, null!, new FixedCompanyContext("DEV1"));
        var view = Assert.IsType<ViewResult>(await controller.Create());
        var model = Assert.IsType<Gr8B.ViewModels.CustTableVM>(view.Model);
        Assert.Null(model.Country);
        Assert.Equal(0, model.CustomerTypeId);
        Assert.Equal(2, model.DictionaryWarnings.Count);

        // Brak wybranego rodzaju odbiorcy jest odrzucony, zamiast zapisu z rodzajem o RecId=1.
        var posted = await controller.Create(new Gr8B.ViewModels.CustTableVM { CustAlias = "X", CustName = "X", IsActive = true });
        Assert.IsType<ViewResult>(posted);
        Assert.False(controller.ModelState.IsValid);
        await using var verify = db.NewApp();
        Assert.False(await verify.CustTables.AnyAsync());
    }
}