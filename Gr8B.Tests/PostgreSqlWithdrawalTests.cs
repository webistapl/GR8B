using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Gr8B.Tests;

/// <summary>TSK-016 na PostgreSQL: użyty klient jest wycofywany, nie znika z dokumentów i nie wraca do nowych wyborów.</summary>
public class PostgreSqlWithdrawalTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A", false)]
    [InlineData("GR8B_POSTGRES_TEST_A", true)]
    [Trait("Category", "PostgreSQL")]
    public async Task Reference_created_during_delete_preserves_the_customer_and_respects_the_form_version(string variable, bool editCustomer)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var customerId = await db.AddCustomerAsync("DEV1", "RACE");

        uint version;
        await using (var read = db.NewApp())
            version = (await read.CustTables.SingleAsync(c => c.RecId == customerId)).Version;

        var beforeSave = new BeforeFirstSave(async () =>
        {
            await db.AddProjectAsync("DEV1", "P-RACE", customerId);
            if (editCustomer)
            {
                await using var other = db.NewApp();
                var customer = await other.CustTables.SingleAsync(c => c.RecId == customerId);
                customer.CustName = "Zmieniony równolegle";
                await other.SaveChangesAsync();
            }
        });

        await using var app = db.NewApp(interceptor: beforeSave);
        var controller = new CustTablesController(app, null!, new FixedCompanyContext("DEV1"));
        var result = await controller.DeleteConfirmed(customerId, version);
        if (editCustomer)
            Assert.IsType<ConflictObjectResult>(result);
        else
            Assert.IsType<RedirectToActionResult>(result);

        await using var verify = db.NewApp();
        var stored = await verify.CustTables.SingleAsync(c => c.RecId == customerId);
        Assert.Equal(editCustomer, stored.IsActive);
        Assert.True(await verify.ProjTables.AnyAsync(p => p.CustId == customerId));
        if (editCustomer)
            Assert.Equal("Zmieniony równolegle", stored.CustName);
    }

    private sealed class BeforeFirstSave(Func<Task> action) : SaveChangesInterceptor
    {
        private bool _executed;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_executed)
            {
                _executed = true;
                await action();
            }
            return result;
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Used_customer_is_withdrawn_stays_on_documents_and_is_refused_for_new_references(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
        var used = await db.AddCustomerAsync("DEV1", "USED");
        var unused = await db.AddCustomerAsync("DEV1", "UNUSED");
        var quotation = await db.AddQuotationAsync("DEV1", "Q-USED", used, null);
        var project = await db.AddProjectAsync("DEV1", "P-USED", used);
        var contact = await db.AddContactAsync("DEV1", used, "Stary");

        CustTablesController Customers(AppDbContext app) => new(app, null!, new FixedCompanyContext("DEV1"));
        async Task<uint> VersionOf(long id) { await using var r = db.NewApp(); return (await r.CustTables.AsNoTracking().SingleAsync(c => c.RecId == id)).Version; }

        // Nieaktualny formularz: konflikt bez zmiany.
        var staleVersion = await VersionOf(used);
        await using (var other = db.NewApp())
        {
            var c = await other.CustTables.SingleAsync(c => c.RecId == used);
            c.CustName = "Zmieniony";
            await other.SaveChangesAsync();
        }
        await using (var app = db.NewApp(userContext))
            Assert.IsType<ConflictObjectResult>(await Customers(app).DeleteConfirmed(used, staleVersion));
        await using (var read = db.NewApp())
            Assert.True((await read.CustTables.SingleAsync(c => c.RecId == used)).IsActive);

        // Aktualna wersja: użyty klient jest wycofany (wiersz zostaje), nieużyty usunięty.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await Customers(app).DeleteConfirmed(used, await VersionOf(used)));
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await Customers(app).DeleteConfirmed(unused, await VersionOf(unused)));
        await using (var read = db.NewApp())
        {
            var withdrawn = await read.CustTables.SingleAsync(c => c.RecId == used);
            Assert.False(withdrawn.IsActive);
            Assert.Equal("Zmieniony", withdrawn.CustName);
            Assert.False(await read.CustTables.AnyAsync(c => c.RecId == unused));
            // Dokumenty zachowują wskazanie i dane klienta.
            var doc = await read.SalesQuotationTables.Include(q => q.Cust).SingleAsync(q => q.RecId == quotation);
            Assert.Equal("Zmieniony", doc.Cust.CustName);
            Assert.Equal(used, (await read.ProjTables.SingleAsync(p => p.RecId == project)).CustId);
        }

        // Nowa oferta, nowy projekt i nowy kontakt wycofanego klienta są odrzucone, bez zapisu.
        SalesQuotationTablesController Quotes(AppDbContext app) =>
            new(app, userContext, new NumberSequenceService(app), new PostgreSqlCompanyKeysTests.EmptyDropdowns(), new FixedCompanyContext("DEV1"));
        await using (var app = db.NewApp(userContext))
        {
            var controller = Quotes(app);
            var now = DateTime.UtcNow;
            var result = await controller.Create(new QuotationFormVM
            {
                CreateToken = Guid.NewGuid(), CustId = used, QuotationDate = now, ValidUntilDate = now.AddDays(7), CurrencyCode = db.Currency
            });
            Assert.IsType<ViewResult>(result);
            Assert.Contains(controller.ModelState.Values.SelectMany(v => v.Errors), e => e.ErrorMessage == MasterDataReferences.CustomerWithdrawn);
        }
        await using (var app = db.NewApp(userContext))
        {
            var controller = new ProjTablesController(app, new NumberSequenceService(app), null!, userContext, new FixedCompanyContext("DEV1"));
            await controller.Create(new ProjTableVM { CreateToken = Guid.NewGuid(), CustId = used, ProjName = "Nowy" });
            Assert.False(controller.ModelState.IsValid);
            Assert.True(controller.ModelState.ContainsKey(nameof(ProjTableVM.CustId)));
        }
        await using (var app = db.NewApp(userContext))
        {
            var controller = new CrmContactPersonsController(app, new FixedCompanyContext("DEV1"), userContext);
            Assert.IsType<ViewResult>(await controller.Create(new CrmContactPerson { CustAccount = used, FirstName = "Nowy", LastName = "Kontakt" }));
            Assert.False(controller.ModelState.IsValid);
        }
        await using (var read = db.NewApp())
        {
            Assert.Equal(1, await read.SalesQuotationTables.CountAsync(q => q.CustId == used));
            Assert.Equal(1, await read.ProjTables.CountAsync(p => p.CustId == used));
            Assert.Equal(1, await read.CrmContactPeople.CountAsync(c => c.CustAccount == used));
        }

        // Istniejący kontakt wycofanego klienta można edytować bez zmiany klienta; wybór listy nie oferuje wycofanego klienta nowym kontaktom.
        await using (var app = db.NewApp(userContext))
        {
            var controller = new CrmContactPersonsController(app, new FixedCompanyContext("DEV1"), userContext);
            Assert.IsType<ViewResult>(await controller.Create());
            SelectList list = controller.ViewBag.CustAccount;
            Assert.DoesNotContain(list, i => i.Value == used.ToString());
        }
        uint contactVersion;
        await using (var read = db.NewApp())
            contactVersion = (await read.CrmContactPeople.AsNoTracking().SingleAsync(c => c.RecId == contact)).Version;
        await using (var app = db.NewApp(userContext))
        {
            var controller = new CrmContactPersonsController(app, new FixedCompanyContext("DEV1"), userContext);
            Assert.IsType<RedirectToActionResult>(await controller.Edit(contact, new CrmContactPerson
            { RecId = contact, CustAccount = used, FirstName = "Jan", LastName = "Stary-Edytowany", IsActive = true, Version = contactVersion }));
        }

        // Pracownik innej spółki nie wycofa klienta DEV1.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<NotFoundResult>(await new CustTablesController(app, null!, new FixedCompanyContext("DEV2")).DeleteConfirmed(f.Cust1, 0));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Quotation_create_with_empty_dictionaries_is_refused_without_default_record_ids(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
        await using var app = db.NewApp(userContext);
        var controller = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), new PostgreSqlCompanyKeysTests.EmptyDropdowns(), new FixedCompanyContext("DEV1"));
        var now = DateTime.UtcNow;
        // Waluta wskazuje nieistniejące RecId (0), a słowniki warunków są puste; status roboczy ustawia serwer.
        var result = await controller.Create(new QuotationFormVM { CreateToken = Guid.NewGuid(), CustId = f.Cust1, QuotationDate = now, ValidUntilDate = now.AddDays(7) });
        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(QuotationFormVM.CurrencyCode)));
        await using var verify = db.NewApp();
        Assert.False(await verify.SalesQuotationTables.AnyAsync());
    }
}
