using System.Net;
using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Gr8B.Tests.HttpHelpers;
using static Gr8B.Tests.PostgreSqlQuotationHeaderTests;

namespace Gr8B.Tests;

/// <summary>
/// US-007 (#165) na PostgreSQL: ponowienie utworzenia ponumerowanej oferty po utracie odpowiedzi zwraca tę samą ofertę,
/// równoległe żądania z jednym tokenem tworzą jeden dokument i jedną rezerwację numeru, a inna treść to konflikt.
/// </summary>
public class PostgreSqlQuotationCreateRetryTests
{
    private const string Account = "editor-account";

    private sealed class Env
    {
        public required PostgreSqlCompanyKeysTests.TemporaryDb Db { get; init; }
        public required PostgreSqlCompanyKeysTests.Fixtures F { get; init; }
        public required UserContextService User { get; init; }
        public required long Employee { get; init; }

        public SalesQuotationTablesController In(AppDbContext app, string company, NumberSequenceService? numbers = null) =>
            new(app, User, numbers ?? new NumberSequenceService(app), new PostgreSqlCompanyKeysTests.EmptyDropdowns(), new FixedCompanyContext(company));

        public async Task<IActionResult> CreateAsync(string company, QuotationFormVM input, Func<AppDbContext, NumberSequenceService>? numbers = null)
        {
            await using var app = Db.NewApp(User);
            return await In(app, company, numbers?.Invoke(app)).Create(Copy(input));
        }

        public async Task<(int Quotations, int Operations, int NextNumber)> CountsAsync(string company = "DEV1")
        {
            await using var read = Db.NewApp();
            return (await read.SalesQuotationTables.CountAsync(q => q.DataAreaId == company),
                await read.DocumentCreateOperations.CountAsync(o => o.DataAreaId == company),
                await read.NumberSequences.Where(n => n.DataAreaId == company && n.Code == "SQ").Select(n => n.NextNumber).SingleAsync());
        }
    }

    private static async Task<Env> SetUpAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        await SeedSequencesAsync(db);
        await SetDefaultDraftAsync(db); // nowa oferta dostaje domyślny status roboczy ROB (#167)
        var employee = await db.AddEmployeeAsync();
        return new Env { Db = db, F = f, User = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks()), Employee = employee };
    }

    /// <summary>Każde żądanie wiąże własną kopię formularza, jak przy ponownym wysłaniu z przeglądarki.</summary>
    private static QuotationFormVM Copy(QuotationFormVM i) => new()
    {
        CreateToken = i.CreateToken, QuotationDate = i.QuotationDate, ValidUntilDate = i.ValidUntilDate, CustId = i.CustId,
        ProjectId = i.ProjectId, CurrencyCode = i.CurrencyCode, PaymentTerms = i.PaymentTerms, DeliveryTermsId = i.DeliveryTermsId, Notes = i.Notes
    };

    private static long DetailsId(IActionResult result)
    {
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(SalesQuotationTablesController.Details), redirect.ActionName);
        return Assert.IsType<long>(redirect.RouteValues!["id"]);
    }

    /// <summary>Wstrzymuje zatwierdzenie rezerwacji numeru, aż test pozwoli kontynuować; transakcja dokumentu pozostaje otwarta.</summary>
    private sealed class GatedNumberSequenceService(AppDbContext context, TaskCompletionSource entered, Task release) : NumberSequenceService(context)
    {
        protected override async Task BeforeCommitAsync(int attempt, CancellationToken ct)
        {
            entered.TrySetResult();
            await release.WaitAsync(TimeSpan.FromSeconds(30), ct);
        }
    }

    /// <summary>Awaria przed zatwierdzeniem numeru: wyjątek przerywa zapis dokumentu.</summary>
    private sealed class FailingNumberSequenceService(AppDbContext context) : NumberSequenceService(context)
    {
        protected override Task BeforeCommitAsync(int attempt, CancellationToken ct) => throw new InvalidOperationException("awaria przed zapisem");
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Retried_create_returns_the_same_quotation_and_reserves_one_number(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);

        // Kryterium 1: drugi POST tego samego formularza po udanym zapisie zwraca ten sam RecId, bez drugiej rezerwacji.
        var form = Input(e.F.Cust1, db.Currency, "pierwsza");
        var first = DetailsId(await e.CreateAsync("DEV1", form));
        var retried = DetailsId(await e.CreateAsync("DEV1", form));
        Assert.Equal(first, retried);
        Assert.Equal((1, 1, 2), await e.CountsAsync());
        await using (var read = db.NewApp())
        {
            var operation = await read.DocumentCreateOperations.AsNoTracking().SingleAsync();
            Assert.Equal(first, operation.DocumentRecId);
            Assert.Equal(form.CreateToken, operation.OperationToken);
            Assert.Equal(("DEV1", DocumentCreateOperations.SalesQuotation, Account), (operation.DataAreaId, operation.DocumentType, operation.AccountId));
        }

        // Następna niezależna oferta (nowy formularz) dostaje kolejny numer.
        var next = DetailsId(await e.CreateAsync("DEV1", Input(e.F.Cust1, db.Currency, "druga")));
        Assert.NotEqual(first, next);
        await using (var read = db.NewApp())
            Assert.Equal(new[] { "SQ-001", "SQ-002" }, await read.SalesQuotationTables.OrderBy(q => q.RecId).Select(q => q.QuotationId).ToArrayAsync());

        // Kryterium 3: ten sam token z inną treścią to kontrolowany konflikt, bez nowego dokumentu i numeru.
        var changed = Copy(form);
        changed.Notes = "inna treść";
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            var conflict = Assert.IsType<ViewResult>(await controller.Create(changed));
            Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
            Assert.False(controller.ModelState.IsValid);
            Assert.Contains(controller.ModelState[string.Empty]!.Errors, x => x.ErrorMessage.Contains("SQ-001"));
        }
        Assert.Equal((2, 2, 3), await e.CountsAsync());

        // Ten sam identyfikator techniczny w innej spółce nie łączy operacji: osobna oferta w numeracji DEV2.
        var inDev2 = Copy(form);
        inDev2.CustId = e.F.Cust2;
        var dev2 = DetailsId(await e.CreateAsync("DEV2", inDev2));
        Assert.NotEqual(first, dev2);
        Assert.Equal((1, 1, 2), await e.CountsAsync("DEV2"));

        // Inne konto z tym samym tokenem nie dostaje cudzego wyniku: operacja jest osobna dla konta.
        using (e.User.BeginScope(new Actor("other-account", "other"), e.Employee))
            Assert.NotEqual(first, DetailsId(await e.CreateAsync("DEV1", form)));
        Assert.Equal((3, 3, 4), await e.CountsAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_create_with_one_token_creates_one_quotation_and_one_reservation(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);

        // Kryterium 2: pierwsze żądanie zajęło operację i stoi przed zatwierdzeniem numeru; drugie (inna sesja) czeka.
        var form = Input(e.F.Cust1, db.Currency, "równoległa");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstTask = Task.Run(() => e.CreateAsync("DEV1", form, app => new GatedNumberSequenceService(app, entered, release.Task)));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
        var secondTask = Task.Run(() => e.CreateAsync("DEV1", form));
        await Task.Delay(500);
        Assert.False(secondTask.IsCompleted, "Drugie żądanie z tym samym tokenem nie może zakończyć się przed pierwszym.");
        release.SetResult();

        var first = DetailsId(await firstTask);
        var second = DetailsId(await secondTask);
        Assert.Equal(first, second);
        Assert.Equal((1, 1, 2), await e.CountsAsync());

        // Ponowienie oczekującego żądania po zakończeniu zwraca ten sam wynik.
        Assert.Equal(first, DetailsId(await e.CreateAsync("DEV1", form)));
        Assert.Equal((1, 1, 2), await e.CountsAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Refusal_or_failure_before_save_leaves_no_result_and_the_form_can_be_corrected(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);
        var form = Input(e.F.Cust1, db.Currency, "poprawiana");

        // Kryterium 4: walidacja odrzuca formularz przed zapisem; token zostaje w formularzu, operacja nie powstaje.
        var invalid = Copy(form);
        invalid.ValidUntilDate = invalid.QuotationDate!.Value.AddDays(-1);
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            var view = Assert.IsType<ViewResult>(await controller.Create(invalid));
            Assert.False(controller.ModelState.IsValid);
            Assert.Null(view.StatusCode);
            Assert.Equal(form.CreateToken, Assert.IsType<QuotationFormVM>(view.Model).CreateToken);
        }
        Assert.Equal((0, 0, 1), await e.CountsAsync());

        // Awaria w trakcie zapisu (przed zatwierdzeniem): wycofanie usuwa zajęcie operacji, numer nie jest zatwierdzony.
        await Assert.ThrowsAsync<InvalidOperationException>(() => e.CreateAsync("DEV1", form, app => new FailingNumberSequenceService(app)));
        Assert.Equal((0, 0, 1), await e.CountsAsync());

        // Poprawiony formularz z tym samym tokenem zapisuje jedną ofertę; jego ponowienie zwraca ją bez duplikatu.
        var saved = DetailsId(await e.CreateAsync("DEV1", form));
        Assert.Equal(saved, DetailsId(await e.CreateAsync("DEV1", form)));
        Assert.Equal((1, 1, 2), await e.CountsAsync());

        // Formularz bez tokenu nie zapisuje niczego i dostaje nowy token do świadomego ponowienia.
        var noToken = Copy(form);
        noToken.CreateToken = Guid.Empty;
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            var view = Assert.IsType<ViewResult>(await controller.Create(noToken));
            Assert.False(controller.ModelState.IsValid);
            Assert.NotEqual(Guid.Empty, Assert.IsType<QuotationFormVM>(view.Model).CreateToken);
        }
        Assert.Equal((1, 1, 2), await e.CountsAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Form_resubmitted_over_http_returns_the_same_quotation_until_membership_is_revoked(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        await SeedSequencesAsync(db);
        await SetDefaultDraftAsync(db); // nowa oferta dostaje domyślny status roboczy ROB (#167)
        var rep = await db.AddEmployeeAsync();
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

        // Każde otwarcie formularza daje nowy token operacji.
        var page = await client.GetStringAsync("/SalesQuotationTables/Create?company=DEV1");
        Assert.NotEqual(CreateToken(page), CreateToken(await client.GetStringAsync("/SalesQuotationTables/Create?company=DEV1")));

        var fields = new Dictionary<string, string>
        {
            ["CreateToken"] = CreateToken(page),
            ["QuotationDate"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            ["ValidUntilDate"] = DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-dd"),
            ["CustId"] = f.Cust1.ToString(), ["CurrencyCode"] = db.Currency.ToString(), ["Notes"] = "ponowienie",
            ["__RequestVerificationToken"] = FormToken(page)
        };
        async Task<HttpResponseMessage> Post() =>
            await client.PostAsync("/SalesQuotationTables/Create?company=DEV1", new FormUrlEncodedContent(fields));

        // Odpowiedź pierwszego POST jest „utracona”; ponowienie tego samego formularza wskazuje tę samą ofertę.
        var first = await Post();
        var retried = await Post();
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, retried.StatusCode);
        Assert.Equal(first.Headers.Location, retried.Headers.Location);
        long id;
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesQuotationTables.AsNoTracking().SingleAsync();
            id = saved.RecId;
            Assert.Equal("SQ-001", saved.QuotationId);
            Assert.Equal(2, await read.NumberSequences.Where(n => n.DataAreaId == "DEV1" && n.Code == "SQ").Select(n => n.NextNumber).SingleAsync());
            Assert.Equal(accountId, (await read.DocumentCreateOperations.AsNoTracking().SingleAsync()).AccountId);
        }
        Assert.EndsWith($"/SalesQuotationTables/Details/{id}", first.Headers.Location!.OriginalString);

        // Zmieniona treść z tym samym tokenem: konflikt 409, bez nowej oferty.
        fields["Notes"] = "zmieniona";
        Assert.Equal(HttpStatusCode.Conflict, (await Post()).StatusCode);
        fields["Notes"] = "ponowienie";

        // Po cofnięciu członkostwa ponowienie nie otrzymuje zapisanego wyniku (odmowa spółki, bez odnośnika do oferty).
        await factory.SetMembershipAsync(accountId, dev1, false);
        var revoked = await Post();
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
        Assert.Null(revoked.Headers.Location);
        Assert.DoesNotContain("SQ-001", await revoked.Content.ReadAsStringAsync());
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesQuotationTables.CountAsync());
    }
}
