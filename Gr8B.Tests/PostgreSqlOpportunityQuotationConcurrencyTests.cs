using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static Gr8B.Tests.PostgreSqlQuotationHeaderTests;

namespace Gr8B.Tests;

/// <summary>
/// TSK-017, review P1 i P2 (#190) na PostgreSQL: powiązanie oferty z szansą, zmiana klienta szansy i zamknięcie szansy
/// serializują się na wierszu szansy, a baza wiąże ofertę z szansą razem z klientem. Ponowienie operacji utworzenia
/// zapisanej przed polem szansy (skrót v1) zwraca tę samą ofertę.
/// </summary>
public class PostgreSqlOpportunityQuotationConcurrencyTests
{
    private const string Account = "sales-account";

    private sealed class Env
    {
        public required PostgreSqlCompanyKeysTests.TemporaryDb Db { get; init; }
        public required PostgreSqlCompanyKeysTests.Fixtures F { get; init; }
        public required UserContextService User { get; init; }
        public required long Employee { get; init; }
        public required long Stage { get; init; }

        public SalesQuotationTablesController Controller(AppDbContext app, NumberSequenceService? numbers = null) =>
            new(app, User, numbers ?? new NumberSequenceService(app), new PostgreSqlCompanyKeysTests.EmptyDropdowns(), new FixedCompanyContext("DEV1"));

        public CrmOpportunityService Opportunities(AppDbContext app) => new(app, new FixedCompanyContext("DEV1"), User);

        public async Task<long> OpportunityAsync(string title, long cust)
        {
            await using var app = Db.NewApp();
            var o = new CrmOpportunityTable
            {
                DataAreaId = "DEV1", Title = title, CustId = cust, ResponsibleId = Employee, StageId = Stage,
                Outcome = OpportunityOutcome.Open, CreatedDateTime = DateTime.UtcNow
            };
            app.CrmOpportunityTables.Add(o);
            await app.SaveChangesAsync();
            return o.RecId;
        }

        public async Task<CrmOpportunityTable> ReadAsync(long id)
        {
            await using var app = Db.NewApp();
            return await app.CrmOpportunityTables.AsNoTracking().SingleAsync(o => o.RecId == id);
        }

        public async Task<int> QuotationsAsync(long opportunity)
        {
            await using var app = Db.NewApp();
            return await app.SalesQuotationTables.CountAsync(q => q.OpportunityId == opportunity);
        }

        public async Task<int> NextNumberAsync()
        {
            await using var app = Db.NewApp();
            return await app.NumberSequences.Where(n => n.DataAreaId == "DEV1" && n.Code == "SQ").Select(n => n.NextNumber).SingleAsync();
        }
    }

    private static async Task<Env> SetUpAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        await SeedSequencesAsync(db);
        await SetDefaultDraftAsync(db);
        var employee = await db.AddEmployeeAsync();
        await using var app = db.NewApp();
        var stage = new CrmOpportunityStageTable { DataAreaId = "DEV1", Name = "Ofertowanie", Sequence = 1, IsDefault = true, IsActive = true };
        app.CrmOpportunityStageTables.Add(stage);
        await app.SaveChangesAsync();
        return new Env
        {
            Db = db, F = f, User = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks()), Employee = employee, Stage = stage.RecId
        };
    }

    private static QuotationFormVM Form(Env e, long? opportunity, string? notes = null)
    {
        var input = Input(e.F.Cust1, e.Db.Currency, notes);
        input.OpportunityId = opportunity;
        return input;
    }

    private static QuotationFormVM Copy(QuotationFormVM i) => new()
    {
        CreateToken = i.CreateToken, QuotationDate = i.QuotationDate, ValidUntilDate = i.ValidUntilDate, CustId = i.CustId, ProjectId = i.ProjectId,
        OpportunityId = i.OpportunityId, CurrencyCode = i.CurrencyCode, PaymentTerms = i.PaymentTerms, DeliveryTermsId = i.DeliveryTermsId, Notes = i.Notes
    };

    private static long DetailsId(IActionResult result)
    {
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(SalesQuotationTablesController.Details), redirect.ActionName);
        return Assert.IsType<long>(redirect.RouteValues!["id"]);
    }

    private static string FormError(IActionResult result, string key = nameof(QuotationFormVM.OpportunityId))
    {
        var view = Assert.IsType<ViewResult>(result);
        Assert.False(view.ViewData.ModelState.IsValid);
        return string.Join(" | ", view.ViewData.ModelState[key]?.Errors.Select(x => x.ErrorMessage) ?? []);
    }

    /// <summary>Czeka, aż wskazana liczba sesji tej bazy czeka na blokadę wiersza.</summary>
    private static async Task WaitForLockWaitersAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, int expected)
    {
        await using var probe = new NpgsqlConnection(db.ConnectionString);
        await probe.OpenAsync();
        var waiting = 0L;
        for (var i = 0; i < 200 && waiting < expected; i++)
        {
            await Task.Delay(50);
            waiting = (long)(await new NpgsqlCommand(
                "SELECT count(*) FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND datname = current_database()", probe).ExecuteScalarAsync())!;
        }
        Assert.Equal(expected, waiting);
    }

    /// <summary>
    /// Druga sesja zamyka szansę (jak CrmOpportunityService.CloseAsync: blokada wiersza, zmiana wyniku) i trzyma transakcję otwartą.
    /// </summary>
    private static async Task<(NpgsqlConnection Connection, NpgsqlTransaction Tx)> HoldClosingAsync(Env e, long opportunity)
    {
        var connection = new NpgsqlConnection(e.Db.ConnectionString);
        await connection.OpenAsync();
        var tx = await connection.BeginTransactionAsync();
        await using (var lockCmd = new NpgsqlCommand(
            "SELECT 1 FROM erp.\"CrmOpportunityTable\" WHERE \"RecId\" = @id AND \"DataAreaId\" = 'DEV1' FOR UPDATE", connection, tx))
        {
            lockCmd.Parameters.AddWithValue("id", opportunity);
            await lockCmd.ExecuteNonQueryAsync();
        }
        await using (var close = new NpgsqlCommand(
            "UPDATE erp.\"CrmOpportunityTable\" SET \"Outcome\" = 'Lost', \"CloseReason\" = 'Wybrano konkurencję', " +
            "\"ClosedDate\" = DATE '2026-12-18', \"ClosedBy\" = @emp WHERE \"RecId\" = @id", connection, tx))
        {
            close.Parameters.AddWithValue("id", opportunity);
            close.Parameters.AddWithValue("emp", e.Employee);
            await close.ExecuteNonQueryAsync();
        }
        return (connection, tx);
    }

    /// <summary>Wstrzymuje utworzenie oferty po zajęciu blokady szansy (przed zatwierdzeniem numeru) aż do zwolnienia przez test.</summary>
    private sealed class GatedNumbers(AppDbContext context, TaskCompletionSource entered, Task release) : NumberSequenceService(context)
    {
        protected override async Task BeforeCommitAsync(int attempt, CancellationToken ct)
        {
            entered.TrySetResult();
            await release.WaitAsync(TimeSpan.FromSeconds(30), ct);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Quotation_create_and_edit_wait_for_a_concurrent_close_and_do_not_link_the_closed_opportunity(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "sales"), e.Employee);
        var forCreate = await e.OpportunityAsync("Zamykana przy tworzeniu", e.F.Cust1);
        var forEdit = await e.OpportunityAsync("Zamykana przy edycji", e.F.Cust1);

        // Utworzenie: zamknięcie trwa w drugiej sesji; zapis oferty czeka na blokadę szansy i po zatwierdzeniu widzi wynik Lost.
        var numberBefore = await e.NextNumberAsync();
        var (holdConnection, hold) = await HoldClosingAsync(e, forCreate);
        Task<IActionResult> create;
        await using (holdConnection)
        {
            create = Task.Run(async () =>
            {
                await using var app = db.NewApp(e.User);
                return await e.Controller(app).Create(Form(e, forCreate));
            });
            await WaitForLockWaitersAsync(db, 1);
            await hold.CommitAsync();
        }
        Assert.Contains("otwartą", FormError(await create));
        Assert.Equal(0, await e.QuotationsAsync(forCreate));
        Assert.Equal(numberBefore, await e.NextNumberAsync()); // numer nie został zarezerwowany

        // Edycja: oferta bez szansy wskazuje szansę zamykaną równolegle — po zamknięciu powiązanie jest odrzucone.
        long quotation;
        await using (var app = db.NewApp(e.User))
            quotation = DetailsId(await e.Controller(app).Create(Form(e, null)));
        uint version;
        await using (var read = db.NewApp())
            version = (await read.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == quotation)).Version;
        var edit = Form(e, forEdit);
        edit.RecId = quotation;
        edit.Version = version;
        (holdConnection, hold) = await HoldClosingAsync(e, forEdit);
        Task<IActionResult> editing;
        await using (holdConnection)
        {
            editing = Task.Run(async () =>
            {
                await using var app = db.NewApp(e.User);
                return await e.Controller(app).Edit(quotation, edit);
            });
            await WaitForLockWaitersAsync(db, 1);
            await hold.CommitAsync();
        }
        Assert.Contains("otwartą", FormError(await editing));
        Assert.Equal(0, await e.QuotationsAsync(forEdit));
        Assert.Equal(OpportunityOutcome.Lost, (await e.ReadAsync(forEdit)).Outcome);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Customer_change_and_close_wait_for_a_quotation_being_linked_and_then_see_it(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "sales"), e.Employee);
        var opportunity = await e.OpportunityAsync("Linia pakująca", e.F.Cust1);
        var otherCustomer = await db.AddCustomerAsync("DEV1", "INNY");
        var before = await e.ReadAsync(opportunity);

        // Sesja 1 tworzy ofertę szansy i zatrzymuje się po zajęciu blokady szansy; sesja 2 zmienia klienta szansy.
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var create = Task.Run(async () =>
        {
            await using var app = db.NewApp(e.User);
            return await e.Controller(app, new GatedNumbers(app, entered, release.Task)).Create(Form(e, opportunity));
        });
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
        var change = Task.Run(async () =>
        {
            await using var app = db.NewApp(e.User);
            return await e.Opportunities(app).UpdateAsync(opportunity, before.Version, new OpportunityInput
            {
                Title = before.Title, CustId = otherCustomer, ResponsibleId = before.ResponsibleId, StageId = before.StageId
            });
        });
        await WaitForLockWaitersAsync(db, 1);
        release.SetResult();

        DetailsId(await create);
        var changed = await change;
        Assert.False(changed.Succeeded);
        Assert.Contains("ma oferty", changed.Errors[nameof(OpportunityInput.CustId)]);
        Assert.Equal(e.F.Cust1, (await e.ReadAsync(opportunity)).CustId);
        Assert.Equal(1, await e.QuotationsAsync(opportunity));

        // Ta sama kolejność z zamknięciem: zamknięcie czeka i zapisuje się po ofercie, która pozostaje powiązana.
        entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var (gateEntered, gateRelease) = (entered, release);
        create = Task.Run(async () =>
        {
            await using var app = db.NewApp(e.User);
            return await e.Controller(app, new GatedNumbers(app, gateEntered, gateRelease.Task)).Create(Form(e, opportunity, "druga"));
        });
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
        var current = await e.ReadAsync(opportunity);
        var close = Task.Run(async () =>
        {
            await using var app = db.NewApp(e.User);
            return await e.Opportunities(app).CloseAsync(opportunity, current.Version, OpportunityOutcome.Lost, "Wybrano konkurencję", new DateOnly(2026, 12, 18));
        });
        await WaitForLockWaitersAsync(db, 1);
        release.SetResult();
        DetailsId(await create);
        Assert.True((await close).Succeeded);
        Assert.Equal(2, await e.QuotationsAsync(opportunity));
        Assert.Equal(OpportunityOutcome.Lost, (await e.ReadAsync(opportunity)).Outcome);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_binds_the_quotation_to_the_opportunity_together_with_its_customer(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "sales"), e.Employee);
        var opportunity = await e.OpportunityAsync("Linia pakująca", e.F.Cust1);
        var otherCustomer = await db.AddCustomerAsync("DEV1", "INNY");
        long quotation;
        await using (var app = db.NewApp(e.User))
            quotation = DetailsId(await e.Controller(app).Create(Form(e, opportunity)));

        // Z pominięciem aplikacji: oferta nie zmieni klienta na innego niż klient szansy, a szansa z ofertami — klienta.
        async Task<string?> ConstraintAsync(Action<AppDbContext> change)
        {
            await using var app = db.NewApp();
            change(app);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ((PostgresException)ex.InnerException!).ConstraintName;
        }
        Assert.Equal(SalesQuotationTablesController.OpportunityCustomerConstraint, await ConstraintAsync(app =>
            app.SalesQuotationTables.Single(q => q.RecId == quotation).CustId = otherCustomer));
        Assert.Equal(SalesQuotationTablesController.OpportunityCustomerConstraint, await ConstraintAsync(app =>
            app.CrmOpportunityTables.Single(o => o.RecId == opportunity).CustId = otherCustomer));

        // Oferta bez szansy może mieć dowolnego klienta spółki.
        await using (var app = db.NewApp())
        {
            var q = await app.SalesQuotationTables.SingleAsync(x => x.RecId == quotation);
            q.OpportunityId = null;
            q.CustId = otherCustomer;
            await app.SaveChangesAsync();
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Retry_of_a_create_recorded_before_the_opportunity_field_returns_the_same_quotation(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "sales"), e.Employee);
        var opportunity = await e.OpportunityAsync("Linia pakująca", e.F.Cust1);

        // Operacja utworzenia zapisana przed wdrożeniem: skrót v1 bez pola szansy.
        var form = Form(e, null, "przed wdrożeniem");
        long quotation;
        await using (var app = db.NewApp(e.User))
            quotation = DetailsId(await e.Controller(app).Create(Copy(form)));
        await using (var app = db.NewApp())
        {
            var operation = await app.DocumentCreateOperations.SingleAsync(o => o.OperationToken == form.CreateToken);
            operation.RequestHash = DocumentCreateOperations.Hash("v1", form.QuotationDate?.Date, form.ValidUntilDate?.Date, form.CustId,
                form.ProjectId, form.CurrencyCode, form.PaymentTerms, form.DeliveryTermsId, form.Notes!.Trim());
            await app.SaveChangesAsync();
        }

        // Ponowienie tej samej treści po aktualizacji: ta sama oferta, bez nowej rezerwacji numeru.
        var number = await e.NextNumberAsync();
        await using (var app = db.NewApp(e.User))
            Assert.Equal(quotation, DetailsId(await e.Controller(app).Create(Copy(form))));
        Assert.Equal(number, await e.NextNumberAsync());

        // Ten sam token ze wskazaną szansą albo inną treścią: konflikt, bez nowego dokumentu.
        var withOpportunity = Copy(form);
        withOpportunity.OpportunityId = opportunity;
        var otherNotes = Copy(form);
        otherNotes.Notes = "inna treść";
        foreach (var changed in new[] { withOpportunity, otherNotes })
        {
            await using var app = db.NewApp(e.User);
            var view = Assert.IsType<ViewResult>(await e.Controller(app).Create(changed));
            Assert.Equal(StatusCodes.Status409Conflict, view.StatusCode);
        }
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesQuotationTables.CountAsync(q => q.DataAreaId == "DEV1"));
        Assert.Equal(0, await e.QuotationsAsync(opportunity));
    }
}
