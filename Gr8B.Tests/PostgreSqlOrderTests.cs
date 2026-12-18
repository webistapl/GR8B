using AutoMapper;
using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Mapping;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>TSK-025 na PostgreSQL: zamówienie należy do spółki, a klient i projekt muszą być z tej samej spółki.</summary>
public class PostgreSqlOrderTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_orders_with_foreign_customers_projects_and_duplicate_numbers_per_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var rep = await db.AddEmployeeAsync();
        await db.AddOrderAsync("DEV1", "SO-1", f.Cust1, f.Proj1, rep);
        await db.AddOrderAsync("DEV2", "SO-1", f.Cust2, null, rep); // ten sam numer w innej spółce jest dozwolony

        var customer = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddOrderAsync("DEV2", "SO-2", f.Cust1, null, rep));
        Assert.Equal("FK_SalesOrder_Customer", ((PostgresException)customer.InnerException!).ConstraintName);
        var project = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddOrderAsync("DEV2", "SO-3", f.Cust2, f.Proj1, rep));
        Assert.Equal("FK_SalesOrder_ProjTable", ((PostgresException)project.InnerException!).ConstraintName);
        var company = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddOrderAsync("NOPE", "SO-4", f.Cust1, null, rep));
        Assert.Equal("23503", ((PostgresException)company.InnerException!).SqlState);
        var duplicate = await Assert.ThrowsAsync<DbUpdateException>(() => db.AddOrderAsync("DEV1", "SO-1", f.Cust1, null, rep));
        Assert.Equal("UQ_SalesOrder_Company_SalesOrderId", ((PostgresException)duplicate.InnerException!).ConstraintName);
        await using var verify = db.NewApp();
        Assert.Equal(2, await verify.SalesOrders.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Controller_scopes_orders_by_company_validates_references_and_detects_lost_updates(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var rep = await db.AddEmployeeAsync();
        var otherCustomerProject = await db.AddProjectAsync("DEV1", "P-OTHER", await db.AddCustomerAsync("DEV1", "C1B"));
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), rep);
        await db.EnsureOrderFixturesAsync();

        SalesOrdersController In(AppDbContext app, string company) =>
            new(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, userContext, new FixedCompanyContext(company))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        SalesOrderInput Vm(string number, long? cust, long? proj) => new()
        {
            SalesOrderId = number, CustId = cust, ProjId = proj, OrderTypeId = db.OrderType, SalesRepId = rep
        };

        // Poprawne zamówienie: spółka i autor po stronie serwera.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Create(Vm("SO-A", f.Cust1, f.Proj1)));
        long orderId;
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesOrders.SingleAsync(o => o.SalesOrderId == "SO-A");
            orderId = saved.RecId;
            Assert.Equal("DEV1", saved.DataAreaId);
            Assert.Equal(rep, saved.CreatedUser);
        }

        // Klient lub projekt innej spółki, projekt innego klienta oraz duplikat numeru: widok z błędem, bez zapisu.
        foreach (var vm in new[] { Vm("SO-B", f.Cust2, null), Vm("SO-C", f.Cust1, 0), Vm("SO-D", f.Cust1, otherCustomerProject), Vm("SO-A", f.Cust1, null) })
        {
            await using var app = db.NewApp(userContext);
            var controller = In(app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Create(vm));
            Assert.False(controller.ModelState.IsValid);
        }
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesOrders.CountAsync());

        // Spółka DEV2 nie widzi, nie edytuje i nie usuwa zamówienia spółki DEV1.
        await using (var app = db.NewApp(userContext))
        {
            var dev2 = In(app, "DEV2");
            Assert.IsType<NotFoundResult>(await dev2.Details(orderId));
            Assert.IsType<NotFoundResult>(await dev2.Edit(orderId));
            Assert.IsType<NotFoundResult>(await dev2.Delete(orderId));
            Assert.IsType<NotFoundResult>(await dev2.DeleteConfirmed(orderId, 0)); // zamówienie innej spółki jest niewidoczne
        }
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesOrders.CountAsync());

        // Dwie sesje na tej samej wersji: pierwsza wygrywa, druga dostaje konflikt bez nadpisania.
        uint version;
        await using (var read = db.NewApp())
            version = (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == orderId)).Version;
        SalesOrderInput Edit(string description) { var vm = Vm("SO-A", f.Cust1, f.Proj1); vm.RecId = orderId; vm.Version = version; vm.Description = description; return vm; }
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Edit(orderId, Edit("pierwsza")));
        await using (var app = db.NewApp(userContext))
        {
            var controller = In(app, "DEV1");
            var view = Assert.IsType<ViewResult>(await controller.Edit(orderId, Edit("druga")));
            Assert.False(controller.ModelState.IsValid);
            Assert.Equal("pierwsza", Assert.IsType<SalesOrderVM>(view.Model).Description);
        }
        await using (var read = db.NewApp())
            Assert.Equal("pierwsza", (await read.SalesOrders.SingleAsync(o => o.RecId == orderId)).Description);

        // Usunięcie z nieaktualnego formularza (wersja sprzed zapisu "pierwsza") daje konflikt i nie kasuje dokumentu.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<ConflictObjectResult>(await In(app, "DEV1").DeleteConfirmed(orderId, version));
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesOrders.CountAsync());
        uint current;
        await using (var read = db.NewApp())
            current = (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == orderId)).Version;
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").DeleteConfirmed(orderId, current));
        await using (var read = db.NewApp())
            Assert.Equal(0, await read.SalesOrders.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Server_sets_status_and_total_and_ignores_forged_form_fields(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var rep = await db.AddEmployeeAsync();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = userContext.BeginScope(new Actor("editor-account", "editor"), rep);
        await db.EnsureOrderFixturesAsync();
        long otherStatus;
        await using (var seed = db.NewApp())
        {
            var status = new SalesOrderStatus { StatusId = 2, StatusCode = "CLOSED", StatusName = "Closed", IsActive = true, IsDefault = false };
            seed.Add(status);
            await seed.SaveChangesAsync();
            otherStatus = status.RecId;
        }
        SalesOrdersController In(AppDbContext app, IQueryCollection? form = null) =>
            new(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, userContext, new FixedCompanyContext("DEV1"))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

        // Pola statusu i sumy nie należą do wejścia: nawet jeśli klient je dośle, model ich nie wiąże.
        var props = typeof(SalesOrderInput).GetProperties().Select(p => p.Name).ToHashSet();
        Assert.DoesNotContain("SalesOrderStatus", props);
        Assert.DoesNotContain("TotalAmount", props);
        Assert.DoesNotContain("CreatedUser", props);

        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app).Create(new SalesOrderInput { SalesOrderId = "SO-S", CustId = f.Cust1, ProjId = f.Proj1, OrderTypeId = db.OrderType }));
        long id;
        await using (var read = db.NewApp())
        {
            var created = await read.SalesOrders.SingleAsync(o => o.SalesOrderId == "SO-S");
            id = created.RecId;
            Assert.Equal(db.OrderStatus, created.SalesOrderStatus);
            Assert.Equal(0m, created.TotalAmount);
            Assert.Equal(rep, created.SalesRepId);
        }

        // Pozycja: suma nagłówka wynika z pozycji, a anulowana pozycja się nie liczy.
        var quotation = await db.AddQuotationAsync("DEV1", "ITEM-S", f.Cust1, null);
        var quotationLine = await db.AddLineAsync("DEV1", quotation, 1);
        long lineId;
        await using (var seed = db.NewApp())
        {
            var item = await seed.SalesQuotationLines.SingleAsync(l => l.RecId == quotationLine);
            var line = new SalesOrderLine { SalesOrderId = id, ItemId = item.ItemId, UnitId = item.UnitId, Qty = 1m, SalesPrice = 10m, TotalLineAmount = 10m };
            seed.Add(line);
            await seed.SaveChangesAsync();
            lineId = line.RecId;
        }
        await using (var app = db.NewApp(userContext))
            Assert.IsType<OkObjectResult>(await In(app).EditLine(new Gr8B.DTO.SalesOrderLineEditDto { RecId = lineId, Qty = 3m, SalesPrice = 10m }));
        uint version;
        await using (var read = db.NewApp())
        {
            var order = await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == id);
            Assert.Equal(30m, order.TotalAmount);
            version = order.Version;
        }

        // Zwykła edycja zachowuje status i wylicza sumę z pozycji, a nie z formularza.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app).Edit(id, new SalesOrderInput
            { RecId = id, SalesOrderId = "SO-S", CustId = f.Cust1, ProjId = f.Proj1, OrderTypeId = db.OrderType, Description = "po edycji", Version = version }));
        await using (var read = db.NewApp())
        {
            var order = await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == id);
            Assert.Equal(db.OrderStatus, order.SalesOrderStatus);
            Assert.NotEqual(otherStatus, order.SalesOrderStatus);
            Assert.Equal(30m, order.TotalAmount);
            Assert.Equal("po edycji", order.Description);
        }
    }
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Every_line_write_route_rejects_another_company_and_persists_own_line(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var order = await db.AddOrderAsync("DEV2", "FOREIGN-LINE", f.Cust2, null, employee);
        var quotation = await db.AddQuotationAsync("DEV2", "ITEM-FIXTURE", f.Cust2, null);
        var quotationLine = await db.AddLineAsync("DEV2", quotation, 1);
        long id;
        await using (var seed = db.NewApp())
        {
            var item = await seed.SalesQuotationLines.SingleAsync(l => l.RecId == quotationLine);
            var line = new SalesOrderLine { SalesOrderId = order, ItemId = item.ItemId, UnitId = item.UnitId,
                Qty = 1m, SalesPrice = 10m, Description = "preserve", TotalLineAmount = 10m };
            seed.Add(line);
            await seed.SaveChangesAsync();
            id = line.RecId;
        }
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor", "editor"), employee);
        foreach (var route in new[] { "EditLine", "SaveLine", "UpdateLineInline" })
        {
            async Task<IActionResult> Write(string company)
            {
                await using var app = db.NewApp(user);
                var c = new SalesOrdersController(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, user, new FixedCompanyContext(company))
                { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
                var dto = new Gr8B.DTO.SalesOrderLineEditDto { RecId = id, Qty = 2m, SalesPrice = 10m };
                return route switch { "EditLine" => await c.EditLine(dto), "SaveLine" => await c.SaveLine(dto), _ => await c.UpdateLineInline(dto) };
            }
            Assert.IsType<NotFoundResult>(await Write("DEV1"));
            Assert.IsType<OkObjectResult>(await Write("DEV2"));
        }
        await using var verify = db.NewApp();
        var stored = await verify.SalesOrderLines.SingleAsync(l => l.RecId == id);
        Assert.Equal(2m, stored.Qty);
        Assert.Equal(20m, stored.TotalLineAmount);
        Assert.Equal("preserve", stored.Description);
    }

    /// <summary>Przed zapisem kontrolera zmienia nagłówek niezależnym połączeniem (okno między odczytem i zapisem).</summary>
    private sealed class ConcurrentHeaderWrite(PostgreSqlCompanyKeysTests.TemporaryDb db, long orderId) : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public override async ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData, Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await using var other = db.NewApp();
            await other.Database.ExecuteSqlInterpolatedAsync($@"UPDATE erp.""SalesOrder"" SET ""Description"" = 'równoległa zmiana' WHERE ""RecId"" = {orderId}", cancellationToken);
            return result;
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Concurrent_header_change_during_line_edit_returns_conflict_without_partial_change(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var order = await db.AddOrderAsync("DEV1", "CONFLICT-LINE", f.Cust1, null, employee);
        var quotation = await db.AddQuotationAsync("DEV1", "ITEM-CONFLICT", f.Cust1, null);
        var quotationLine = await db.AddLineAsync("DEV1", quotation, 1);
        long id;
        await using (var seed = db.NewApp())
        {
            var item = await seed.SalesQuotationLines.SingleAsync(l => l.RecId == quotationLine);
            var line = new SalesOrderLine { SalesOrderId = order, ItemId = item.ItemId, UnitId = item.UnitId, Qty = 1m, SalesPrice = 10m, TotalLineAmount = 10m };
            seed.Add(line);
            var header = await seed.SalesOrders.SingleAsync(o => o.RecId == order);
            header.TotalAmount = 10m;
            await seed.SaveChangesAsync();
            id = line.RecId;
        }
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor", "editor"), employee);

        // Każda trasa zapisu pozycji: niezależna zmiana nagłówka w oknie zapisu daje 409, a nie błąd serwera.
        foreach (var route in new[] { "EditLine", "SaveLine", "UpdateLineInline" })
        {
            await using (var app = db.NewApp(user, new ConcurrentHeaderWrite(db, order)))
            {
                var c = new SalesOrdersController(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, user, new FixedCompanyContext("DEV1"))
                { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
                var dto = new Gr8B.DTO.SalesOrderLineEditDto { RecId = id, Qty = 5m, SalesPrice = 10m };
                var result = route switch { "EditLine" => await c.EditLine(dto), "SaveLine" => await c.SaveLine(dto), _ => await c.UpdateLineInline(dto) };
                Assert.IsType<ConflictObjectResult>(result);
            }

            // Brak częściowej zmiany: pozycja i suma bez zmian, równoległa zmiana nagłówka zachowana.
            await using var verify = db.NewApp();
            var stored = await verify.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == id);
            Assert.Equal((1m, 10m), (stored.Qty, stored.TotalLineAmount!.Value));
            var storedHeader = await verify.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order);
            Assert.Equal((10m, "równoległa zmiana"), (storedHeader.TotalAmount!.Value, storedHeader.Description));
        }
    }

}