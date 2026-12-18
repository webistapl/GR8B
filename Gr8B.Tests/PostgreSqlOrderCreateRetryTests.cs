using System.Net;
using AutoMapper;
using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Mapping;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static Gr8B.Tests.HttpHelpers;
using static Gr8B.Tests.PostgreSqlOrderHttpTests;

namespace Gr8B.Tests;

/// <summary>
/// US-007 na PostgreSQL dla zamówienia sprzedaży: numer nadaje serwer w numeracji spółki (TSK-013), a ponowienie
/// utworzenia po utracie odpowiedzi zwraca to samo zamówienie bez drugiej rezerwacji numeru (wzorzec #165).
/// </summary>
public class PostgreSqlOrderCreateRetryTests
{
    private const string Account = "editor-account";
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private sealed class Env
    {
        public required PostgreSqlCompanyKeysTests.TemporaryDb Db { get; init; }
        public required PostgreSqlCompanyKeysTests.Fixtures F { get; init; }
        public required UserContextService User { get; init; }
        public required long Employee { get; init; }

        public SalesOrdersController In(AppDbContext app, string company, INumberSequenceService? numbers = null) =>
            new(app, Mapper, null!, NullLogger<SalesOrdersController>.Instance, User, new FixedCompanyContext(company), numbers ?? new NumberSequenceService(app))
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

        public SalesOrderInput Input(long cust, string? description = null) => new()
        {
            CreateToken = Guid.NewGuid(), CustId = cust, OrderTypeId = Db.OrderType, SalesRepId = Employee, Description = description
        };

        public async Task<IActionResult> CreateAsync(string company, SalesOrderInput input, Func<AppDbContext, NumberSequenceService>? numbers = null)
        {
            await using var app = Db.NewApp(User);
            return await In(app, company, numbers?.Invoke(app)).Create(Copy(input));
        }

        public async Task<(int Orders, int Operations, int NextNumber)> CountsAsync(string company = "DEV1")
        {
            await using var read = Db.NewApp();
            return (await read.SalesOrders.CountAsync(o => o.DataAreaId == company),
                await read.DocumentCreateOperations.CountAsync(o => o.DataAreaId == company),
                await read.NumberSequences.Where(n => n.DataAreaId == company && n.Code == SalesOrdersController.NumberSequenceCode).Select(n => n.NextNumber).SingleAsync());
        }
    }

    private static async Task<Env> SetUpAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        await db.EnsureOrderFixturesAsync();
        return new Env { Db = db, F = f, User = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks()), Employee = employee };
    }

    /// <summary>Każde żądanie wiąże własną kopię formularza, jak przy ponownym wysłaniu z przeglądarki.</summary>
    private static SalesOrderInput Copy(SalesOrderInput i) => new()
    {
        CreateToken = i.CreateToken, Description = i.Description, CustId = i.CustId, ExtSalesOrderId = i.ExtSalesOrderId, OrderTypeId = i.OrderTypeId,
        ProjId = i.ProjId, SalesRepId = i.SalesRepId, ExpectedShipDate = i.ExpectedShipDate, CurrencyCode = i.CurrencyCode,
        PaymentTermsId = i.PaymentTermsId, ShippingMethodId = i.ShippingMethodId
    };

    private static long DetailsId(IActionResult result)
    {
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(SalesOrdersController.Details), redirect.ActionName);
        return Assert.IsType<long>(redirect.RouteValues!["id"]);
    }

    private sealed class GatedNumberSequenceService(AppDbContext context, TaskCompletionSource entered, Task release) : NumberSequenceService(context)
    {
        protected override async Task BeforeCommitAsync(int attempt, CancellationToken ct)
        {
            entered.TrySetResult();
            await release.WaitAsync(TimeSpan.FromSeconds(30), ct);
        }
    }

    private sealed class FailingNumberSequenceService(AppDbContext context) : NumberSequenceService(context)
    {
        protected override Task BeforeCommitAsync(int attempt, CancellationToken ct) => throw new InvalidOperationException("awaria przed zapisem");
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_number_comes_from_the_company_sequence_and_a_retry_returns_the_same_order(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);

        // Ponowienie tego samego formularza po udanym zapisie: ten sam RecId, jedna rezerwacja numeru.
        var form = e.Input(e.F.Cust1, "pierwsze");
        var first = DetailsId(await e.CreateAsync("DEV1", form));
        Assert.Equal(first, DetailsId(await e.CreateAsync("DEV1", form)));
        Assert.Equal((1, 1, 2), await e.CountsAsync());
        await using (var read = db.NewApp())
        {
            var operation = await read.DocumentCreateOperations.AsNoTracking().SingleAsync();
            Assert.Equal((SalesOrdersController.CreateOperationDocumentType, first), (operation.DocumentType, operation.DocumentRecId));
        }

        // Kolejne niezależne zamówienie dostaje następny numer spółki, a DEV2 numeruje osobno od SO-001.
        var next = DetailsId(await e.CreateAsync("DEV1", e.Input(e.F.Cust1, "drugie")));
        var inDev2 = Copy(form);
        inDev2.CustId = e.F.Cust2;
        var dev2 = DetailsId(await e.CreateAsync("DEV2", inDev2));
        await using (var read = db.NewApp())
        {
            var numbers = await read.SalesOrders.AsNoTracking().OrderBy(o => o.RecId).Select(o => new { o.RecId, o.DataAreaId, o.SalesOrderId }).ToListAsync();
            Assert.Equal(new[] { (first, "DEV1", "SO-001"), (next, "DEV1", "SO-002"), (dev2, "DEV2", "SO-001") },
                numbers.Select(n => (n.RecId, n.DataAreaId, n.SalesOrderId!)).ToArray());
        }

        // Ten sam token z inną treścią: konflikt 409 z numerem utworzonego zamówienia, bez nowego dokumentu i numeru.
        var changed = Copy(form);
        changed.Description = "inna treść";
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            var conflict = Assert.IsType<ViewResult>(await controller.Create(changed));
            Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
            Assert.Contains(controller.ModelState[string.Empty]!.Errors, x => x.ErrorMessage.Contains("SO-001"));
        }
        Assert.Equal((2, 2, 3), await e.CountsAsync());

        // Edycja nie zmienia numeru nadanego przez serwer (wejście formularza nie ma numeru).
        Assert.DoesNotContain(nameof(SalesOrder.SalesOrderId), typeof(SalesOrderInput).GetProperties().Select(p => p.Name));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_order_create_with_one_token_creates_one_order_and_one_reservation(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);

        var form = e.Input(e.F.Cust1, "równoległe");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstTask = Task.Run(() => e.CreateAsync("DEV1", form, app => new GatedNumberSequenceService(app, entered, release.Task)));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
        var secondTask = Task.Run(() => e.CreateAsync("DEV1", form));
        await Task.Delay(500);
        Assert.False(secondTask.IsCompleted, "Drugie żądanie z tym samym tokenem nie może zakończyć się przed pierwszym.");
        release.SetResult();

        Assert.Equal(DetailsId(await firstTask), DetailsId(await secondTask));
        Assert.Equal((1, 1, 2), await e.CountsAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Refusal_or_failure_before_order_save_leaves_no_result(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);
        var form = e.Input(e.F.Cust1, "poprawiane");

        // Odmowa walidacji (klient innej spółki): token zostaje w formularzu, bez operacji i bez rezerwacji numeru.
        var invalid = Copy(form);
        invalid.CustId = e.F.Cust2;
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            var view = Assert.IsType<ViewResult>(await controller.Create(invalid));
            Assert.False(controller.ModelState.IsValid);
            Assert.Equal(form.CreateToken, Assert.IsType<SalesOrderVM>(view.Model).CreateToken);
        }
        Assert.Equal((0, 0, 1), await e.CountsAsync());

        // Awaria przed zatwierdzeniem numeru: wycofanie usuwa zajęcie operacji; poprawny formularz zapisuje jedno zamówienie.
        await Assert.ThrowsAsync<InvalidOperationException>(() => e.CreateAsync("DEV1", form, app => new FailingNumberSequenceService(app)));
        Assert.Equal((0, 0, 1), await e.CountsAsync());
        var saved = DetailsId(await e.CreateAsync("DEV1", form));
        Assert.Equal(saved, DetailsId(await e.CreateAsync("DEV1", form)));
        Assert.Equal((1, 1, 2), await e.CountsAsync());

        // Brak numeratora w spółce: jawna odmowa (wyjątek numeracji), bez zamówienia i bez zapisanej operacji.
        await using (var seed = db.NewApp())
        {
            await seed.NumberSequences.Where(n => n.DataAreaId == "DEV2").ExecuteDeleteAsync();
        }
        var inDev2 = e.Input(e.F.Cust2);
        await Assert.ThrowsAsync<NumberSequenceException>(() => e.CreateAsync("DEV2", inDev2));
        await using (var read = db.NewApp())
        {
            Assert.Equal(0, await read.SalesOrders.CountAsync(o => o.DataAreaId == "DEV2"));
            Assert.Equal(0, await read.DocumentCreateOperations.CountAsync(o => o.DataAreaId == "DEV2"));
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Order_form_resubmitted_over_http_returns_the_same_order_until_membership_is_revoked(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var rep = await db.AddEmployeeAsync();
        await db.EnsureOrderFixturesAsync();
        string email;
        long dev1;
        await using (var read = db.NewApp())
        {
            email = (await read.Employees.AsNoTracking().SingleAsync(x => x.RecId == rep)).Email!;
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
        }
        var user = email.Split('@')[0];
        using var factory = new AppFactory(configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        var accountId = await factory.SeedUserAsync(user, "Tests-Passw0rd!", "Sprzedaż");
        await factory.SetMembershipAsync(accountId, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, "Tests-Passw0rd!")).StatusCode);
        var select = await client.GetStringAsync("/Company/Select");
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["company"] = "DEV1", ["returnUrl"] = "/", ["__RequestVerificationToken"] = FormToken(select) }))).StatusCode);

        var html = await client.GetStringAsync("/SalesOrders/Create?company=DEV1");
        var fields = FormFields(html, "/SalesOrders/Create");
        Assert.NotEqual(fields["CreateToken"], FormFields(await client.GetStringAsync("/SalesOrders/Create?company=DEV1"), "/SalesOrders/Create")["CreateToken"]);
        fields["CustId"] = f.Cust1.ToString();
        fields["ProjId"] = f.Proj1.ToString();
        fields["OrderTypeId"] = db.OrderType.ToString();
        fields["Description"] = "ponowienie";
        fields["__RequestVerificationToken"] = FormToken(html);
        async Task<HttpResponseMessage> Post() => await client.PostAsync("/SalesOrders/Create?company=DEV1", new FormUrlEncodedContent(fields));

        var first = await Post();
        var retried = await Post();
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, retried.StatusCode);
        Assert.Equal(first.Headers.Location, retried.Headers.Location);
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesOrders.AsNoTracking().SingleAsync();
            Assert.Equal("SO-001", saved.SalesOrderId);
            Assert.EndsWith($"/SalesOrders/Details/{saved.RecId}", first.Headers.Location!.OriginalString);
            Assert.Equal(accountId, (await read.DocumentCreateOperations.AsNoTracking().SingleAsync()).AccountId);
        }

        fields["Description"] = "zmienione";
        Assert.Equal(HttpStatusCode.Conflict, (await Post()).StatusCode);
        fields["Description"] = "ponowienie";

        await factory.SetMembershipAsync(accountId, dev1, false);
        var revoked = await Post();
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
        Assert.Null(revoked.Headers.Location);
        Assert.DoesNotContain("SO-001", await revoked.Content.ReadAsStringAsync());
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesOrders.CountAsync());
    }
}
