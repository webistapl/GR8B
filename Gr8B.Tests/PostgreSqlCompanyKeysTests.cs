using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// TSK-011 na rzeczywistym PostgreSQL: dwie spółki w jednej bazie, złożone klucze obce (DataAreaId, RecId),
/// odrzucenie obcych powiązań i brak sierot oraz konflikt wersji (xmin) przy dwóch edycjach tej samej wersji.
/// Baza gr8b_company_* jest tworzona na instancji GR8B_POSTGRES_TEST_A i usuwana po teście.
/// </summary>
public class PostgreSqlCompanyKeysTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_cross_company_and_missing_references(string variable)
    {
        await using var db = await TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();

        // Ta sama spółka: klient i projekt są dozwolone; brak projektu (NULL) też.
        await db.AddQuotationAsync("DEV1", "OK-1", f.Cust1, f.Proj1);
        await db.AddQuotationAsync("DEV1", "OK-2", f.Cust1, null);

        // Klient lub projekt innej spółki: baza odrzuca (23503) mimo istniejącego rekordu.
        var customer = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddQuotationAsync("DEV2", "BAD-1", f.Cust1, null));
        Assert.Equal("FK_SalesQuotationTable_CustTable", ((PostgresException)customer.InnerException!).ConstraintName);
        var project = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddQuotationAsync("DEV2", "BAD-2", f.Cust2, f.Proj1));
        Assert.Equal("FK_SalesQuotationTable_ProjTable", ((PostgresException)project.InnerException!).ConstraintName);

        // Nieistniejący klient (bez zastępczego id=0) i nieistniejąca spółka: odrzucone, bez sierot.
        var missing = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddQuotationAsync("DEV1", "BAD-3", 0, null));
        Assert.Equal("23503", ((PostgresException)missing.InnerException!).SqlState);
        var company = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddQuotationAsync("NOPE", "BAD-4", f.Cust1, null));
        Assert.Equal("FK_SalesQuotationTable_Company", ((PostgresException)company.InnerException!).ConstraintName);

        // Klient i projekt nie mogą być też przypisani do nieistniejącej spółki.
        var custCompany = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddCustomerAsync("NOPE", "X"));
        Assert.Equal("FK_CustTable_Company", ((PostgresException)custCompany.InnerException!).ConstraintName);

        await using var verify = db.NewApp();
        Assert.Equal(new[] { "OK-1", "OK-2" }, await verify.SalesQuotationTables.OrderBy(q => q.QuotationId).Select(q => q.QuotationId).ToArrayAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Second_edit_of_the_same_version_is_a_controlled_conflict(string variable)
    {
        await using var db = await TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var quotationId = await db.AddQuotationAsync("DEV1", "VER-1", f.Cust1, null);
        await db.MakeEditableAsync(quotationId);

        // Poziom EF: dwie sesje ładują tę samą wersję, druga zapisuje po pierwszej.
        await using (var a = db.NewApp())
        await using (var b = db.NewApp())
        {
            var first = await a.SalesQuotationTables.SingleAsync(q => q.RecId == quotationId);
            var second = await b.SalesQuotationTables.SingleAsync(q => q.RecId == quotationId);
            Assert.Equal(first.Version, second.Version);
            first.Notes = "A";
            await a.SaveChangesAsync();
            second.Notes = "B";
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
        }

        // Poziom kontrolera: formularz ze starą wersją nie nadpisuje dokumentu, pokazuje aktualne dane i błąd.
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        SalesQuotationTable stale;
        await using (var read = db.NewApp())
            stale = await read.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == quotationId);

        // Ktoś zapisuje nowszą wersję.
        await using (var other = db.NewApp())
        {
            var current = await other.SalesQuotationTables.SingleAsync(q => q.RecId == quotationId);
            current.Notes = "newer";
            await other.SaveChangesAsync();
        }

        await using (var app = db.NewApp(userContext))
        {
            using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
            var controller = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), new EmptyDropdowns(), new FixedCompanyContext("DEV1"));
            stale.Notes = "stale overwrite";
            var result = await controller.Edit(quotationId, Form(stale));
            var view = Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
            Assert.Equal("newer", Assert.IsType<Gr8B.ViewModels.QuotationFormVM>(view.Model).Notes);
        }
        await using (var verify = db.NewApp())
            Assert.Equal("newer", (await verify.SalesQuotationTables.SingleAsync(q => q.RecId == quotationId)).Notes);

        // Aktualna wersja zapisuje się poprawnie.
        SalesQuotationTable fresh;
        await using (var read = db.NewApp())
            fresh = await read.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == quotationId);
        await using (var app = db.NewApp(userContext))
        {
            using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);
            var controller = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), new EmptyDropdowns(), new FixedCompanyContext("DEV1"));
            fresh.Notes = "saved";
            Assert.IsType<RedirectToActionResult>(await controller.Edit(quotationId, Form(fresh)));
        }
        await using (var verify = db.NewApp())
            Assert.Equal("saved", (await verify.SalesQuotationTables.SingleAsync(q => q.RecId == quotationId)).Notes);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Controller_scopes_documents_and_refuses_foreign_customers_without_separate_databases(string variable)
    {
        await using var db = await TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var quotation2 = await db.AddQuotationAsync("DEV2", "ISO-2", f.Cust2, null);
        await db.MakeEditableAsync(quotation2);
        var employee = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());

        await using var app = db.NewApp(userContext);
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), employee);

        // Spółka DEV1 nie widzi dokumentu spółki DEV2 w tej samej bazie.
        var inDev1 = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), new EmptyDropdowns(), new FixedCompanyContext("DEV1"));
        Assert.IsType<NotFoundResult>(await inDev1.Edit(quotation2, new Gr8B.ViewModels.QuotationFormVM { RecId = quotation2 }));
        Assert.IsType<NotFoundResult>(await inDev1.Details(quotation2));

        // W spółce DEV2 aplikacja odrzuca klienta spółki DEV1 przed zapisem (baza i tak by to odrzuciła).
        var inDev2 = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), new EmptyDropdowns(), new FixedCompanyContext("DEV2"));
        SalesQuotationTable posted;
        await using (var read = db.NewApp())
            posted = await read.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == quotation2);
        posted.CustId = f.Cust1;
        var result = await inDev2.Edit(quotation2, Form(posted));
        Assert.IsType<ViewResult>(result);
        Assert.False(inDev2.ModelState.IsValid);
        await using var verify = db.NewApp();
        Assert.Equal(f.Cust2, (await verify.SalesQuotationTables.SingleAsync(q => q.RecId == quotation2)).CustId);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_customer_must_belong_to_the_same_company_in_lookup_application_and_database(string variable)
    {
        await using var db = await TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();

        // Baza: projekt spółki DEV1 z klientem DEV1 oraz bez klienta działa; klient innej spółki jest odrzucony.
        await db.AddProjectAsync("DEV1", "OWN-1", f.Cust1);
        await db.AddProjectAsync("DEV2", "OWN-2", null);
        var foreign = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddProjectAsync("DEV2", "BAD-1", f.Cust1));
        Assert.Equal("FK_ProjTable_CustTable", ((PostgresException)foreign.InnerException!).ConstraintName);
        var missing = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddProjectAsync("DEV1", "BAD-2", 0));
        Assert.Equal("23503", ((PostgresException)missing.InnerException!).SqlState);

        var own2 = await db.AddProjectAsync("DEV2", "OWN-3", f.Cust2);
        await using var app = db.NewApp();
        // Utworzenie wymaga konta wykonawcy (operacja US-007 jest przypisana do konta); odmowa walidacji nie zapisuje niczego.
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), await db.AddEmployeeAsync());
        ProjTablesController In(string company) => new(app, new NumberSequenceService(app), null!, userContext, new FixedCompanyContext(company));

        // Lookup: formularz i wyszukiwarka spółki DEV2 nie pokazują klienta DEV1 (ani jego nazwy), DEV1 widzi własnego.
        var create2 = Assert.IsType<ViewResult>(await In("DEV2").Create());
        Assert.Equal(new[] { "C2" }, Assert.IsType<Gr8B.ViewModels.ProjTableVM>(create2.Model).CustomerOptions!.Select(o => o.Text).ToArray());
        var json2 = System.Text.Json.JsonSerializer.Serialize(Assert.IsType<JsonResult>(await In("DEV2").GetCustomers("C")).Value);
        Assert.Contains("C2", json2);
        Assert.DoesNotContain("C1", json2);
        var create1 = Assert.IsType<ViewResult>(await In("DEV1").Create());
        Assert.Equal(new[] { "C1" }, Assert.IsType<Gr8B.ViewModels.ProjTableVM>(create1.Model).CustomerOptions!.Select(o => o.Text).ToArray());

        // Aplikacja: podstawienie CustId klienta DEV1 w spółce DEV2 jest odrzucone przed zapisem (Create i Edit).
        var createController = In("DEV2");
        var posted = new Gr8B.ViewModels.ProjTableVM { CreateToken = Guid.NewGuid(), ProjName = "Podstawiony", CustId = f.Cust1, IsActive = true };
        var createResult = Assert.IsType<ViewResult>(await createController.Create(posted));
        Assert.False(createController.ModelState.IsValid);
        Assert.Contains(nameof(Gr8B.ViewModels.ProjTableVM.CustId), createController.ModelState.Keys);
        Assert.DoesNotContain("C1", Assert.IsType<Gr8B.ViewModels.ProjTableVM>(createResult.Model).CustomerOptions!.Select(o => o.Text));

        var editController = In("DEV2");
        var editPosted = new Gr8B.ViewModels.ProjTableVM { RecId = own2, ProjName = "Project OWN-3", CustId = f.Cust1, IsActive = true };
        Assert.IsType<ViewResult>(await editController.Edit(own2, editPosted));
        Assert.False(editController.ModelState.IsValid);

        await using var verify = db.NewApp();
        Assert.Equal(f.Cust2, (await verify.ProjTables.SingleAsync(p => p.RecId == own2)).CustId);
        Assert.False(await verify.ProjTables.AnyAsync(p => p.ProjName == "Podstawiony"));
    }
    /// <summary>Wejście formularza oferty zbudowane z zapisanego dokumentu (bez numeru, statusu i autorstwa).</summary>
    internal static Gr8B.ViewModels.QuotationFormVM Form(SalesQuotationTable q) => new()
    {
        RecId = q.RecId, Version = q.Version, QuotationDate = q.QuotationDate, ValidUntilDate = q.ValidUntilDate, CustId = q.CustId,
        ProjectId = q.ProjectId, CurrencyCode = q.CurrencyCode, PaymentTerms = q.PaymentTerms, DeliveryTermsId = q.DeliveryTermsId, Notes = q.Notes
    };

    internal sealed class EmptyDropdowns : Gr8B.Services.IDropdownProvider
    {
        private static Microsoft.AspNetCore.Mvc.Rendering.SelectList Empty() => new(Array.Empty<object>());
        public Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> GetCurrencyListAsync(long? selected = null) => Task.FromResult(Empty());
        public Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> GetCustomerListAsync(long? selected = null) => Task.FromResult(Empty());
        public Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> GetPaymentTermsListAsync(long? selected = null) => Task.FromResult(Empty());
        public Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> GetDeliveryTermsListAsync(long? selected = null) => Task.FromResult(Empty());
        public Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> GetProjectListAsync(long? selected = null) => Task.FromResult(Empty());
        public Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> GetSalesOrderListAsync(long? selected = null) => Task.FromResult(Empty());
        public Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> GetQuotationStatusListAsync(long? selected = null) => Task.FromResult(Empty());
    }

    internal sealed record Fixtures(long Cust1, long Cust2, long Proj1);

    internal sealed class TemporaryDb : IAsyncDisposable
    {
        private readonly NpgsqlConnectionStringBuilder _server;
        private readonly string _name;
        private readonly string _connection;
        private long _currency, _status, _type, _priority;
        private int _seq;

        private TemporaryDb(NpgsqlConnectionStringBuilder server, string name)
        {
            _server = server;
            _name = name;
            _connection = new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = name }.ConnectionString;
        }

        public static async Task<TemporaryDb> CreateAsync(string variable)
        {
            var server = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(variable)!);
            Assert.Contains(server.Host, new[] { "localhost", "127.0.0.1" });
            Assert.StartsWith("gr8b_", server.Database!);
            var name = "gr8b_company_" + Guid.NewGuid().ToString("N");
            await using (var admin = new NpgsqlConnection(server.ConnectionString))
            {
                await admin.OpenAsync();
                await new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin).ExecuteNonQueryAsync();
            }
            var db = new TemporaryDb(server, name);
            await using var auth = PostgreSqlModelTests.Auth(db._connection);
            await using var app = PostgreSqlModelTests.App(db._connection);
            await auth.Database.MigrateAsync();
            await app.Database.MigrateAsync();
            return db;
        }

        public long Currency => _currency;

        public long QuotationStatus => _status;

        /// <summary>Kolejne oferty fixture'u dostają wskazany stan (np. ROB z migracji).</summary>
        public void UseQuotationStatus(long statusId) => _status = statusId;

        public long Priority => _priority;

        public string ConnectionString => _connection;

        public AuthDbContext NewAuth() => PostgreSqlModelTests.Auth(_connection);

        public AppDbContext NewApp(IUserContextService? userContext = null, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? interceptor = null)
        {
            var builder = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(_connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", "erp"));
            if (interceptor != null) builder.AddInterceptors(interceptor);
            var options = builder.Options;
            return userContext == null ? new AppDbContext(options) : new AppDbContext(options, userContext);
        }

        public async Task<Fixtures> SeedAsync()
        {
            await using var app = NewApp();
            await app.EnsureCompanyAsync("DEV1");
            await app.EnsureCompanyAsync("DEV2");
            var currency = new CurrencyTable { CurrencyCode = "CKT", CurrencyName = "Company keys", IsActive = true };
            // Dowolny niedomyślny stan fixture'u (nie ROB): domyślnym roboczym jest ROB z migracji QuotationDraftStatus.
            var status = new SalesQuotationStatus { StatusId = 90, StatusCode = "NEW", StatusName = "New", IsActive = true, IsDefault = false };
            var type = new CustomerTypeTable { TypeCode = "CKT", TypeName = "Company keys", IsActive = true };
            app.AddRange(currency, status, type);
            await app.SaveChangesAsync();
            (_currency, _status, _type) = (currency.RecId, status.RecId, type.RecId);
            var priority = new ProjectPrioryty { Code = "CK", Name = "Company keys", IsActive = true };
            app.Add(priority);
            await app.SaveChangesAsync();
            _priority = priority.RecId;
            var cust1 = await AddCustomerAsync("DEV1", "C1");
            var cust2 = await AddCustomerAsync("DEV2", "C2");
            var proj = new ProjTable { DataAreaId = "DEV1", ProjId = "P-1", ProjName = "Project 1", CreatedDate = DateTime.UtcNow, ProjPriority = priority.RecId };
            app.ProjTables.Add(proj);
            await app.SaveChangesAsync();
            return new Fixtures(cust1, cust2, proj.RecId);
        }

        public async Task<long> AddCustomerAsync(string dataAreaId, string alias)
        {
            await using var app = NewApp();
            var cust = new CustTable { DataAreaId = dataAreaId, CustAlias = alias, CustName = alias, IsActive = true, CustomerTypeId = _type };
            app.CustTables.Add(cust);
            await app.SaveChangesAsync();
            return cust.RecId;
        }

        public async Task<long> AddProjectAsync(string dataAreaId, string id, long? custId)
        {
            await using var app = NewApp();
            var proj = new ProjTable { DataAreaId = dataAreaId, ProjId = id, ProjName = "Project " + id, CreatedDate = DateTime.UtcNow, ProjPriority = _priority, CustId = custId };
            app.ProjTables.Add(proj);
            await app.SaveChangesAsync();
            return proj.RecId;
        }

        public async Task<long> AddContactAsync(string dataAreaId, long custId, string lastName)
        {
            await using var app = NewApp();
            var contact = new CrmContactPerson { DataAreaId = dataAreaId, CustAccount = custId, FirstName = "Jan", LastName = lastName, IsActive = true, CreatedDateTime = DateTime.UtcNow };
            app.CrmContactPeople.Add(contact);
            await app.SaveChangesAsync();
            return contact.RecId;
        }

        public async Task<long> AddQuotationAsync(string dataAreaId, string number, long custId, long? projectId)
        {
            await using var app = NewApp();
            var now = DateTime.UtcNow;
            var q = new SalesQuotationTable
            {
                DataAreaId = dataAreaId, QuotationId = number, QuotationDate = now, ValidUntilDate = now.AddDays(14),
                CustId = custId, ProjectId = projectId, SalesQuotationStatus = _status, CurrencyCode = _currency, CreatedDateTime = now
            };
            app.SalesQuotationTables.Add(q);
            await app.SaveChangesAsync();
            return q.RecId;
        }

        private (long Currency, long Unit, long Vendor, long Group, long Type)? _itemDictionaries;
        private readonly Dictionary<string, long> _items = new();

        /// <summary>Pozycja oferty wskazuje towar spółki oferty i jednostkę; towar tworzony raz na spółkę.</summary>
        public async Task<long> AddLineAsync(string dataAreaId, long quotationId, int lineNum)
        {
            await using var app = NewApp();
            var item = await EnsureItemAsync(app, dataAreaId);
            var line = new SalesQuotationLine
            {
                DataAreaId = dataAreaId, QuotationId = quotationId, LineNum = lineNum, ItemId = item, UnitId = _itemDictionaries!.Value.Unit,
                Description = "line", SalesQty = 1, SalesPrice = 10, LineAmount = 10, CreatedDateTime = DateTime.UtcNow
            };
            app.SalesQuotationLines.Add(line);
            await app.SaveChangesAsync();
            return line.RecId;
        }

        /// <summary>RecId towaru testowego spółki (kartoteka jest spółkowa; tworzony raz na spółkę).</summary>
        public async Task<long> ItemAsync(string dataAreaId = "DEV1")
        {
            await using var app = NewApp();
            return await EnsureItemAsync(app, dataAreaId);
        }

        /// <summary>Przestawia ofertę w status roboczy ROB, w którym wolno zmieniać pozycje.</summary>
        public async Task MakeEditableAsync(long quotationId)
        {
            await using var app = NewApp();
            var status = await app.SalesQuotationStatuses.FirstOrDefaultAsync(s => s.StatusCode == "ROB");
            if (status == null)
            {
                status = new SalesQuotationStatus { StatusId = 2, StatusCode = "ROB", StatusName = "Robocza", IsActive = true };
                app.Add(status);
                await app.SaveChangesAsync();
            }
            var q = await app.SalesQuotationTables.SingleAsync(x => x.RecId == quotationId);
            q.SalesQuotationStatus = status.RecId;
            await app.SaveChangesAsync();
        }

        /// <summary>Jednostka towarów testowych (wspólny słownik).</summary>
        public long ItemUnit => _itemDictionaries!.Value.Unit;

        private async Task<long> EnsureItemAsync(AppDbContext app, string dataAreaId)
        {
            if (_itemDictionaries == null)
            {
                var currency = new CurrencyTable { CurrencyCode = "LNE", CurrencyName = "Lines", IsActive = true };
                var unit = new UnitTable { UnitId = "LNE", UnitName = "Lines", IsActive = true };
                var vendor = new VendTable { VendAlias = "LNE", VendName = "Lines vendor" };
                var group = new InventGroupTable { InventGroupAlias = "LNE", InventGroupName = "Lines group", IsActive = true };
                var type = new InventTypeTable { TypeCode = "LNE", TypeName = "Lines type", IsActive = true };
                app.AddRange(currency, unit, vendor, group, type);
                await app.SaveChangesAsync();
                _itemDictionaries = (currency.RecId, unit.RecId, vendor.RecId, group.RecId, type.RecId);
            }
            if (!_items.TryGetValue(dataAreaId, out var id))
            {
                var d = _itemDictionaries.Value;
                // Ten sam kod w każdej spółce: kod jest unikalny tylko w spółce (decyzja 4.1).
                var item = new InventTable { DataAreaId = dataAreaId, ItemId = "LNE-1", ItemName = "Line item", IsActive = true,
                    CurrencyId = d.Currency, UnitId = d.Unit, VendorId = d.Vendor, InventGroupId = d.Group, InventTypeId = d.Type, PackQty = 1m,
                    ItemKind = ItemKinds.Goods, FulfillmentMethod = FulfillmentMethods.Purchase };
                app.Add(item);
                await app.SaveChangesAsync();
                _items[dataAreaId] = id = item.RecId;
            }
            return id;
        }
        public long OrderStatus { get; private set; }
        public long OrderType { get; private set; }

        /// <summary>Zamówienie sprzedaży spółki (klient i projekt tej samej spółki wymuszają złożone FK).</summary>
        public async Task<long> AddOrderAsync(string dataAreaId, string number, long? custId, long? projectId, long salesRepId)
        {
            await using var app = NewApp();
            await EnsureOrderFixturesAsync(app);
            var order = new SalesOrder { DataAreaId = dataAreaId, SalesOrderId = number, CustId = custId, ProjId = projectId, SalesOrderStatus = OrderStatus,
                OrderTypeId = OrderType, SalesRepId = salesRepId, CreatedDate = DateTime.UtcNow };
            app.SalesOrders.Add(order);
            await app.SaveChangesAsync();
            return order.RecId;
        }

        public async Task EnsureOrderFixturesAsync(AppDbContext? app = null)
        {
            if (OrderStatus != 0) return;
            await using var own = app == null ? NewApp() : null;
            var ctx = app ?? own!;
            var status = new SalesOrderStatus { StatusId = 1, StatusCode = "OPEN", StatusName = "Open", IsActive = true, IsDefault = true };
            var type = new OrderTypeTable { TypeCode = "STD", TypeName = "Standard", IsActive = true };
            ctx.AddRange(status, type);
            // Numerator zamówień w każdej istniejącej spółce: numer nowego zamówienia nadaje serwer (US-007, TSK-013).
            foreach (var company in await ctx.Companies.Select(c => c.DataAreaId).ToListAsync())
                if (!await ctx.NumberSequences.AnyAsync(n => n.DataAreaId == company && n.Code == Gr8B.Controllers.SalesOrdersController.NumberSequenceCode))
                    ctx.NumberSequences.Add(new NumberSequence { DataAreaId = company, Code = Gr8B.Controllers.SalesOrdersController.NumberSequenceCode,
                        Format = "SO-{###}", NextNumber = 1, ResetAnnually = false, LastReset = DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow });
            await ctx.SaveChangesAsync();
            (OrderStatus, OrderType) = (status.RecId, type.RecId);
        }

        public async Task<long> AddEmployeeAsync()
        {
            await using var app = NewApp();
            var n = Interlocked.Increment(ref _seq);
            var e = new Employee { EmployeeCode = "CK-" + n, FirstName = "A", LastName = "B", Email = $"ck{n}@example.test", IsActive = true,
                HireDate = new DateOnly(2026, 1, 2), CreatedDate = DateTime.UtcNow };
            app.Employees.Add(e);
            await app.SaveChangesAsync();
            return e.RecId;
        }

        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();
            await using var admin = new NpgsqlConnection(_server.ConnectionString);
            await admin.OpenAsync();
            await new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)", admin).ExecuteNonQueryAsync();
        }
    }
}
