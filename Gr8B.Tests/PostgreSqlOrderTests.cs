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
            new(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, userContext, new FixedCompanyContext(company), new NumberSequenceService(app))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        SalesOrderInput Vm(long? cust, long? proj) => new()
        {
            CreateToken = Guid.NewGuid(), CustId = cust, ProjId = proj, OrderTypeId = db.OrderType, SalesRepId = rep
        };

        // Poprawne zamówienie: numer, spółka i autor po stronie serwera.
        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Create(Vm(f.Cust1, f.Proj1)));
        long orderId;
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesOrders.SingleAsync(o => o.SalesOrderId == "SO-001");
            orderId = saved.RecId;
            Assert.Equal("DEV1", saved.DataAreaId);
            Assert.Equal(rep, saved.CreatedUser);
        }

        // Klient lub projekt innej spółki oraz projekt innego klienta: widok z błędem, bez zapisu i bez rezerwacji numeru.
        foreach (var vm in new[] { Vm(f.Cust2, null), Vm(f.Cust1, 0), Vm(f.Cust1, otherCustomerProject) })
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
        SalesOrderInput Edit(string description) { var vm = Vm(f.Cust1, f.Proj1); vm.RecId = orderId; vm.Version = version; vm.Description = description; return vm; }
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
            new(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, userContext, new FixedCompanyContext("DEV1"), new NumberSequenceService(app))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

        // Pola statusu i sumy nie należą do wejścia: nawet jeśli klient je dośle, model ich nie wiąże.
        var props = typeof(SalesOrderInput).GetProperties().Select(p => p.Name).ToHashSet();
        Assert.DoesNotContain("SalesOrderStatus", props);
        Assert.DoesNotContain("TotalAmount", props);
        Assert.DoesNotContain("CreatedUser", props);

        await using (var app = db.NewApp(userContext))
            Assert.IsType<RedirectToActionResult>(await In(app).Create(new SalesOrderInput { CreateToken = Guid.NewGuid(), CustId = f.Cust1, ProjId = f.Proj1, OrderTypeId = db.OrderType }));
        long id;
        await using (var read = db.NewApp())
        {
            var created = await read.SalesOrders.SingleAsync(o => o.SalesOrderId == "SO-001");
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
        {
            var current = await app.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == lineId);
            Assert.IsType<OkObjectResult>(await In(app).EditLine(new Gr8B.DTO.SalesOrderLineEditDto { RecId = lineId, Version = current.Version, Qty = 3m, SalesPrice = 10m }));
        }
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
            { RecId = id, CustId = f.Cust1, ProjId = f.Proj1, OrderTypeId = db.OrderType, Description = "po edycji", Version = version }));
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
                var c = new SalesOrdersController(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, user, new FixedCompanyContext(company), new NumberSequenceService(app))
                { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
                var current = await app.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == id);
                var dto = new Gr8B.DTO.SalesOrderLineEditDto { RecId = id, Version = current.Version, Qty = 2m, SalesPrice = 10m };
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


    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_lines_are_added_cancelled_and_edited_with_server_side_parent_numbers_totals_and_versions(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor", "editor"), employee);
        await db.EnsureOrderFixturesAsync();
        var order = await db.AddOrderAsync("DEV1", "SO-LINES", f.Cust1, null, employee); // bez oferty i projektu
        var foreignOrder = await db.AddOrderAsync("DEV2", "SO-FOREIGN", f.Cust2, null, employee);
        var quotation = await db.AddQuotationAsync("DEV1", "ITEM-FIX", f.Cust1, null);
        var quotationLine = await db.AddLineAsync("DEV1", quotation, 1);
        long item;
        await using (var read = db.NewApp())
            item = (await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.RecId == quotationLine)).ItemId;

        SalesOrdersController In(AppDbContext app, string company = "DEV1") =>
            new(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, user, new FixedCompanyContext(company), new NumberSequenceService(app))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Gr8B.DTO.SalesOrderLineInput Add(long orderId, decimal? price = 10m, long? itemId = null, bool confirmZero = false) =>
            new() { SalesOrderId = orderId, ItemId = itemId ?? item, Qty = 2m, SalesPrice = price, ConfirmZeroPrice = confirmZero, DiscountPercentage = 10m };
        async Task<IActionResult> AddAsync(Gr8B.DTO.SalesOrderLineInput input, string company = "DEV1")
        {
            await using var app = db.NewApp(user);
            var controller = In(app, company);
            if (input.SalesPrice == null) controller.ModelState.AddModelError(nameof(input.SalesPrice), "Podaj cenę.");
            return await controller.AddLine(input);
        }

        // Dwie pozycje: właściwy rodzic, kolejne numery LP, jednostka z towaru i suma nagłówka z pozycji.
        Assert.IsType<OkObjectResult>(await AddAsync(Add(order)));
        Assert.IsType<OkObjectResult>(await AddAsync(Add(order, 5m)));
        await using (var read = db.NewApp())
        {
            var lines = await read.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == order).OrderBy(l => l.LineNumber).ToListAsync();
            Assert.Equal(new[] { 1, 2 }, lines.Select(l => l.LineNumber).ToArray());
            Assert.All(lines, l => Assert.Equal(item, l.ItemId));
            Assert.All(lines, l => Assert.NotNull(l.UnitId));
            Assert.Equal(new[] { 18m, 9m }, lines.Select(l => l.TotalLineAmount!.Value).ToArray()); // 2 x 10 x 90%, 2 x 5 x 90%
            Assert.Equal(27m, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).TotalAmount);
        }

        // Odmowy: obcy rodzic, brak towaru, brak ceny, zero bez potwierdzenia, zbyt dokładny rabat, zamówienie niewstępne.
        Assert.IsType<NotFoundResult>(await AddAsync(Add(order), "DEV2"));
        Assert.IsType<NotFoundResult>(await AddAsync(Add(foreignOrder)));
        Assert.IsType<BadRequestObjectResult>(await AddAsync(Add(order, itemId: 987654321)));
        Assert.IsType<BadRequestObjectResult>(await AddAsync(Add(order, price: null)));
        Assert.IsType<BadRequestObjectResult>(await AddAsync(Add(order, price: 0m)));
        var precise = Add(order); precise.DiscountPercentage = 10.123m;
        Assert.IsType<BadRequestObjectResult>(await AddAsync(precise));
        Assert.IsType<OkObjectResult>(await AddAsync(Add(order, price: 0m, confirmZero: true))); // zero potwierdzone jawnie
        await using (var read = db.NewApp())
            Assert.Equal(3, await read.SalesOrderLines.CountAsync(l => l.SalesOrderId == order));

        // Edycja z nieaktualnej wersji: konflikt bez zmiany; z aktualnej: zapis, wersja i suma.
        SalesOrderLine first;
        await using (var read = db.NewApp())
            first = await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.SalesOrderId == order && l.LineNumber == 1);
        await using (var app = db.NewApp(user))
            Assert.IsType<OkObjectResult>(await In(app).EditLine(new Gr8B.DTO.SalesOrderLineEditDto { RecId = first.RecId, Version = first.Version, Qty = 1m, SalesPrice = 100m }));
        await using (var app = db.NewApp(user))
            Assert.IsType<ConflictObjectResult>(await In(app).EditLine(new Gr8B.DTO.SalesOrderLineEditDto { RecId = first.RecId, Version = first.Version, Qty = 9m, SalesPrice = 9m }));
        await using (var read = db.NewApp())
        {
            var edited = await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == first.RecId);
            Assert.Equal(100m, edited.TotalLineAmount);
            Assert.Equal(109m, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).TotalAmount);
            first = edited;
        }

        // Zmiana pozycji bez zmiany sumy (1 x 100 -> 2 x 50) też zmienia wersję nagłówka: potwierdzenie ze starą wersją dostanie konflikt.
        uint headerVersion;
        await using (var read = db.NewApp())
            headerVersion = (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).Version;
        await using (var app = db.NewApp(user))
            Assert.IsType<OkObjectResult>(await In(app).EditLine(new Gr8B.DTO.SalesOrderLineEditDto { RecId = first.RecId, Version = first.Version, Qty = 2m, SalesPrice = 50m }));
        await using (var read = db.NewApp())
        {
            var header = await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order);
            Assert.Equal(109m, header.TotalAmount);
            Assert.NotEqual(headerVersion, header.Version);
            first = await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.RecId == first.RecId);
        }

        // Anulowanie: pozycja zostaje, nie liczy się do sumy; nieaktualna wersja i druga próba dają konflikt.
        await using (var app = db.NewApp(user))
            Assert.IsType<ConflictObjectResult>(await In(app).CancelLine(first.RecId, first.Version - 1));
        await using (var app = db.NewApp(user))
            Assert.IsType<OkObjectResult>(await In(app).CancelLine(first.RecId, first.Version));
        await using (var app = db.NewApp(user))
            Assert.IsType<ConflictObjectResult>(await In(app).CancelLine(first.RecId, first.Version));
        await using (var read = db.NewApp())
        {
            Assert.Equal(3, await read.SalesOrderLines.CountAsync(l => l.SalesOrderId == order));
            Assert.Equal(9m, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).TotalAmount);
        }

        // Baza: numer pozycji jest unikalny w zamówieniu.
        await using (var app = db.NewApp(user))
        {
            app.SalesOrderLines.Add(new SalesOrderLine { SalesOrderId = order, ItemId = item, LineNumber = 2, Qty = 1m, SalesPrice = 1m });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            Assert.Equal("UQ_SalesOrderLine_Order_LineNumber", ((PostgresException)ex.InnerException!).ConstraintName);
        }

        // Zamówienie po zmianie statusu z roboczego: pozycje są zablokowane.
        long closedStatus;
        await using (var seed = db.NewApp())
        {
            var status = new SalesOrderStatus { StatusId = 2, StatusCode = "CLOSED", StatusName = "Closed", IsActive = true, IsDefault = false };
            seed.Add(status);
            await seed.SaveChangesAsync();
            closedStatus = status.RecId;
            var header = await seed.SalesOrders.SingleAsync(o => o.RecId == order);
            header.SalesOrderStatus = closedStatus;
            await seed.SaveChangesAsync();
        }
        Assert.IsType<ConflictObjectResult>(await AddAsync(Add(order)));
    }
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A", "AddLine")]
    [InlineData("GR8B_POSTGRES_TEST_A", "EditLine")]
    [InlineData("GR8B_POSTGRES_TEST_A", "CancelLine")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_line_write_with_unchanged_total_checks_concurrent_header_status(string variable, string operation)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var fixtures = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var orderId = await db.AddOrderAsync("DEV1", "SO-RACE", fixtures.Cust1, null, employee);
        var quotation = await db.AddQuotationAsync("DEV1", "SQ-RACE-ITEM", fixtures.Cust1, null);
        var quotationLine = await db.AddLineAsync("DEV1", quotation, 1);
        long itemId;
        long closedStatus;
        long lineId;
        uint version;
        await using (var seed = db.NewApp())
        {
            var item = await seed.SalesQuotationLines.SingleAsync(l => l.RecId == quotationLine);
            itemId = item.ItemId;
            var order = await seed.SalesOrders.SingleAsync(o => o.RecId == orderId);
            order.TotalAmount = 0m;
            var status = new SalesOrderStatus { StatusId = 2, StatusCode = "END", StatusName = "Końcowy", IsActive = true };
            var line = new SalesOrderLine { SalesOrderId = orderId, LineNumber = 1, ItemId = itemId, UnitId = item.UnitId,
                Qty = 1m, SalesPrice = 0m, TotalLineAmount = 0m, Description = "przed" };
            seed.AddRange(status, line);
            await seed.SaveChangesAsync();
            closedStatus = status.RecId;
            lineId = line.RecId;
            version = line.Version;
        }

        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor", "editor"), employee);
        await using var app = db.NewApp(user, new BeforeOrderLineSave(async () =>
        {
            await using var concurrent = db.NewApp();
            var order = await concurrent.SalesOrders.SingleAsync(o => o.RecId == orderId);
            order.SalesOrderStatus = closedStatus;
            await concurrent.SaveChangesAsync();
        }));
        var controller = new SalesOrdersController(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, user, new FixedCompanyContext("DEV1"), new NumberSequenceService(app))
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        var result = operation switch
        {
            "AddLine" => await controller.AddLine(new Gr8B.DTO.SalesOrderLineInput
                { SalesOrderId = orderId, ItemId = itemId, Qty = 1m, SalesPrice = 0m, ConfirmZeroPrice = true }),
            "EditLine" => await controller.EditLine(new Gr8B.DTO.SalesOrderLineEditDto
                { RecId = lineId, Version = version, Qty = 1m, SalesPrice = 0m, ConfirmZeroPrice = true, Description = "po" }),
            "CancelLine" => await controller.CancelLine(lineId, version),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

        Assert.IsType<ConflictObjectResult>(result);
        await using var verify = db.NewApp();
        var unchanged = await verify.SalesOrderLines.SingleAsync(l => l.SalesOrderId == orderId);
        Assert.Equal(version, unchanged.Version);
        Assert.Equal("przed", unchanged.Description);
        var closed = await verify.SalesOrders.SingleAsync(o => o.RecId == orderId);
        Assert.Equal(closedStatus, closed.SalesOrderStatus);
        Assert.Equal(0m, closed.TotalAmount);
    }

    private sealed class BeforeOrderLineSave(Func<Task> action) : Microsoft.EntityFrameworkCore.Diagnostics.SaveChangesInterceptor
    {
        public override async ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> SavingChangesAsync(
            Microsoft.EntityFrameworkCore.Diagnostics.DbContextEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            await action();
            return result;
        }
    }
}