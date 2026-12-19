using System.Net;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Gr8B.Tests.HttpHelpers;
using static Gr8B.Tests.PostgreSqlOrderConfirmationTests;

namespace Gr8B.Tests;

/// <summary>
/// TSK-029: fazy projektu ze stabilnymi kodami, dziennik zmian i kontrola zamknięcia (TSK-030) na PostgreSQL.
/// Faza nie zmienia statusów dokumentów; wstrzymany, zamknięty i anulowany projekt nie przyjmuje nowych zamówień.
/// </summary>
public class PostgreSqlProjectPhaseTests
{
    private const string Pwd = "Tests-Passw0rd!";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private static IProjectPhaseService Phases(AppDbContext app)
        => new ProjectPhaseService(app, new ProjectMeasuresService(app, new FulfillmentExecutionReader(app), new NoAllocationReader()));

    private static async Task<PhaseChangeResult> ChangeAsync(Ctx c, long project, string expected, string target, string? reason = null,
        bool exceptionRight = false, Guid? key = null, string company = "DEV1", uint? version = null)
    {
        await using var app = c.Db.NewApp();
        return await Phases(app).ChangeAsync(new ChangeProjectPhaseCommand(company, project, expected, target, reason, key ?? Guid.NewGuid(), "manager", exceptionRight, version));
    }

    private static async Task<uint> VersionOfAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, long project)
    {
        await using var app = db.NewApp();
        return await app.ProjTables.AsNoTracking().Where(p => p.RecId == project).Select(p => p.Version).SingleAsync();
    }

    private static async Task<(string Phase, string? BeforeHold)> PhaseAsync(Ctx c, long project)
    {
        await using var app = c.Db.NewApp();
        var p = await app.ProjTables.AsNoTracking().SingleAsync(x => x.RecId == project);
        return (p.PhaseCode, p.PhaseBeforeHold);
    }

    private static async Task<List<ProjectPhaseChange>> JournalAsync(Ctx c, long project)
    {
        await using var app = c.Db.NewApp();
        return await app.ProjectPhaseChanges.AsNoTracking().Where(x => x.ProjectRecId == project).OrderBy(x => x.RecId).ToListAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Phase_lifecycle_with_hold_resume_journal_and_idempotent_retry(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var project = await db.AddProjectAsync("DEV1", "P-PHASE", c.F.Cust1);
        Assert.Equal((ProjectPhaseCodes.Created, (string?)null), await PhaseAsync(c, project));

        // Zamknięcie z pominięciem faz i przejście z nieaktualnej fazy są odrzucane.
        Assert.Equal(PhaseChangeOutcome.Invalid, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.Closed)).Outcome);
        Assert.Equal(PhaseChangeOutcome.Invalid, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, "UNKNOWN")).Outcome);
        Assert.Equal(PhaseChangeOutcome.Conflict, (await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Executed)).Outcome);
        Assert.Equal(PhaseChangeOutcome.NotFound, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress, company: "DEV2")).Outcome);

        var key = Guid.NewGuid();
        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress, key: key)).Outcome);
        Assert.Equal(PhaseChangeOutcome.Repeated, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress, key: key)).Outcome);

        // Wstrzymanie zapamiętuje fazę, a wznowienie wraca tylko do niej.
        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.OnHold)).Outcome);
        Assert.Equal((ProjectPhaseCodes.OnHold, (string?)ProjectPhaseCodes.InProgress), await PhaseAsync(c, project));
        Assert.Equal(new[] { ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Cancelled }, ProjectPhaseCodes.AllowedTargets(ProjectPhaseCodes.OnHold, ProjectPhaseCodes.InProgress));
        Assert.Equal(PhaseChangeOutcome.Invalid, (await ChangeAsync(c, project, ProjectPhaseCodes.OnHold, ProjectPhaseCodes.Executed)).Outcome);
        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.OnHold, ProjectPhaseCodes.InProgress)).Outcome);
        Assert.Equal((ProjectPhaseCodes.InProgress, (string?)null), await PhaseAsync(c, project));

        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Executed)).Outcome);
        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.Executed, ProjectPhaseCodes.Closed)).Outcome);
        Assert.Empty(ProjectPhaseCodes.AllowedTargets(ProjectPhaseCodes.Closed, null));

        var journal = await JournalAsync(c, project);
        Assert.Equal(new[]
        {
            (ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress), (ProjectPhaseCodes.InProgress, ProjectPhaseCodes.OnHold),
            (ProjectPhaseCodes.OnHold, ProjectPhaseCodes.InProgress), (ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Executed),
            (ProjectPhaseCodes.Executed, ProjectPhaseCodes.Closed)
        }, journal.Select(j => (j.FromPhase, j.ToPhase)));
        Assert.All(journal, j => Assert.Equal(("DEV1", "manager", false), (j.DataAreaId, j.ChangedByAccount, j.IsException)));

        // Baza nie przyjmie kodu spoza katalogu ani fazy sprzed wstrzymania poza wstrzymaniem.
        await using var raw = db.NewApp();
        await Assert.ThrowsAsync<DbUpdateException>(async () =>
        {
            var p = await raw.ProjTables.SingleAsync(x => x.RecId == project);
            p.PhaseBeforeHold = ProjectPhaseCodes.Created;
            await raw.SaveChangesAsync();
        });
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Closing_with_open_parts_needs_exception_right_and_reason_and_cancel_needs_no_open_parts(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var order = await OrderAsync(c, "SO-PH1");
        await using (var app = db.NewApp())
            Assert.Equal(ConfirmOutcome.Confirmed, (await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order)))).Outcome);
        long project;
        await using (var app = db.NewApp())
            project = (await app.SalesOrderConfirmations.AsNoTracking().SingleAsync()).ProjectRecId;
        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress)).Outcome);

        // Anulowanie: bez powodu i przy otwartej ilości zamówienia odrzucone.
        Assert.Contains("powodu", (await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Cancelled)).Errors.Single());
        Assert.Contains("otwarte części", (await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Cancelled, "Klient zrezygnował")).Errors.Single());

        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Executed)).Outcome);
        var noRight = await ChangeAsync(c, project, ProjectPhaseCodes.Executed, ProjectPhaseCodes.Closed, "Klient zrezygnował z reszty");
        Assert.Equal(PhaseChangeOutcome.Invalid, noRight.Outcome);
        Assert.Contains("Zamknięcie projektu z wyjątkiem", noRight.Errors.Single());
        Assert.Equal(PhaseChangeOutcome.Invalid, (await ChangeAsync(c, project, ProjectPhaseCodes.Executed, ProjectPhaseCodes.Closed, "krótko", exceptionRight: true)).Outcome);
        Assert.Equal((ProjectPhaseCodes.Executed, (string?)null), await PhaseAsync(c, project));

        Assert.Equal(PhaseChangeOutcome.Changed,
            (await ChangeAsync(c, project, ProjectPhaseCodes.Executed, ProjectPhaseCodes.Closed, "Klient zrezygnował z reszty", exceptionRight: true)).Outcome);
        var closing = (await JournalAsync(c, project)).Last();
        Assert.Equal((ProjectPhaseCodes.Closed, true, "Klient zrezygnował z reszty"), (closing.ToPhase, closing.IsException, closing.Reason));
        Assert.Contains("SO-PH1", closing.OpenIssues);

        // Faza nie zmienia statusów dokumentów: zamówienie pozostaje potwierdzone.
        await using var read = db.NewApp();
        Assert.Equal(c.ConfirmedStatus, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).SalesOrderStatus);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Held_closed_and_cancelled_projects_do_not_accept_new_orders(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var project = await db.AddProjectAsync("DEV1", "P-TARGET", c.F.Cust1);
        await using (var app = db.NewApp())
        {
            (await app.ProjTables.SingleAsync(p => p.RecId == project)).IsActive = true; // aktywny: odmowa wynika wyłącznie z fazy
            await app.SaveChangesAsync();
        }

        async Task<ConfirmOrderResult> ConfirmIntoAsync(string number)
        {
            var order = await OrderAsync(c, number);
            await using var app = db.NewApp();
            return await Service(app).ConfirmAsync(Cmd(c, order, await VersionAsync(c, order), existing: project));
        }

        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.OnHold)).Outcome);
        var held = await ConfirmIntoAsync("SO-PH2");
        Assert.Equal(ConfirmOutcome.Invalid, held.Outcome);
        Assert.True(held.Errors.Any(e => e.Contains("Wstrzymany")), string.Join(" | ", held.Errors));

        Assert.Equal(PhaseChangeOutcome.Changed, (await ChangeAsync(c, project, ProjectPhaseCodes.OnHold, ProjectPhaseCodes.Created)).Outcome);
        Assert.Equal(ConfirmOutcome.Confirmed, (await ConfirmIntoAsync("SO-PH3")).Outcome);
        Assert.True(ProjectPhaseCodes.AcceptsNewOrders(ProjectPhaseCodes.Executed));
        Assert.False(ProjectPhaseCodes.AcceptsNewOrders(ProjectPhaseCodes.Closed));
        Assert.False(ProjectPhaseCodes.AcceptsNewOrders(ProjectPhaseCodes.Cancelled));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_phase_changes_from_the_same_phase_leave_one_winner(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var project = await db.AddProjectAsync("DEV1", "P-RACE", c.F.Cust1);

        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => Task.Run(() => ChangeAsync(c, project, ProjectPhaseCodes.Created,
            i % 2 == 0 ? ProjectPhaseCodes.InProgress : ProjectPhaseCodes.OnHold))));
        Assert.Equal(1, results.Count(r => r.Outcome == PhaseChangeOutcome.Changed));
        Assert.Equal(5, results.Count(r => r.Outcome == PhaseChangeOutcome.Conflict));
        Assert.Single(await JournalAsync(c, project));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Change_phase_over_http_requires_project_maintenance_right(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var project = await db.AddProjectAsync("DEV1", "P-HTTP", f.Cust1);
        string email;
        long dev1;
        await using (var read = db.NewApp())
        {
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == employee)).Email!;
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        }
        var user = email.Split('@')[0];
        using var factory = new AppFactory(configure: services =>
        {
            PostgreSqlOrderHttpTests.UseNpgsql<AuthDbContext>(services, db.ConnectionString, "auth");
            PostgreSqlOrderHttpTests.UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        var account = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        await factory.SetMembershipAsync(account, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);
        var token = FormToken(await client.GetStringAsync("/Company/Select"));

        var version = await VersionOfAsync(db, project);
        Task<HttpResponseMessage> Post(string target) => client.PostAsync($"/ProjTables/ChangePhase/{project}?company=DEV1", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["expectedPhase"] = ProjectPhaseCodes.Created, ["targetPhase"] = target, ["requestKey"] = Guid.NewGuid().ToString(),
            ["expectedVersion"] = version.ToString()
        }));

        Assert.Equal(HttpStatusCode.Forbidden, (await Post(ProjectPhaseCodes.InProgress)).StatusCode);
        await using (var read = db.NewApp())
            Assert.Equal(ProjectPhaseCodes.Created, (await read.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == project)).PhaseCode);

        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.ProjectMaintain, "adm", null));

        var ok = await Post(ProjectPhaseCodes.InProgress);
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        var card = WebUtility.HtmlDecode(await client.GetStringAsync(ok.Headers.Location!.ToString()));
        Assert.Contains("data-phase=\"IN_PROGRESS\"", card);
        Assert.Contains("id=\"phase-history\"", card);

        // Nieaktualna faza w formularzu: karta pokazuje błąd zamiast zmiany.
        var stale = await Post(ProjectPhaseCodes.InProgress);
        Assert.Equal(HttpStatusCode.Redirect, stale.StatusCode);
        Assert.Contains("id=\"phase-errors\"", await client.GetStringAsync(stale.Headers.Location!.ToString()));

        // Formularz bez wersji projektu jest odrzucany (karta zawsze ją wysyła).
        var noVersion = await client.PostAsync($"/ProjTables/ChangePhase/{project}?company=DEV1", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["expectedPhase"] = ProjectPhaseCodes.InProgress, ["targetPhase"] = ProjectPhaseCodes.OnHold,
            ["requestKey"] = Guid.NewGuid().ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, noVersion.StatusCode);
        await using (var read = db.NewApp())
            Assert.Equal(ProjectPhaseCodes.InProgress, (await read.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == project)).PhaseCode);

        // Projekt bez zamówień, ale z historią faz: usunięcie kończy się komunikatem, nie błędem bazy, a dziennik zostaje.
        var delete = await client.PostAsync($"/ProjTables/Delete/{project}?company=DEV1", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
        Assert.Contains("/ProjTables/Delete", delete.Headers.Location!.ToString());
        await using (var read = db.NewApp())
        {
            Assert.True(await read.ProjTables.AnyAsync(p => p.RecId == project));
            Assert.Equal(1, await read.ProjectPhaseChanges.CountAsync(x => x.ProjectRecId == project));
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task On_hold_without_previous_phase_is_rejected_by_the_database(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var project = await db.AddProjectAsync("DEV1", "P-CHK", f.Cust1);
        await using var app = db.NewApp();
        var ex = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => app.Database.ExecuteSqlRawAsync(
            "UPDATE erp.\"ProjTable\" SET \"PhaseCode\" = 'ON_HOLD', \"PhaseBeforeHold\" = NULL WHERE \"RecId\" = {0}", project));
        Assert.Equal("23514", ex.SqlState);
        Assert.Equal("CK_ProjTable_PhaseBeforeHold", ex.ConstraintName);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_retry_is_recognised_under_the_lock_and_a_key_cannot_carry_other_content(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var project = await db.AddProjectAsync("DEV1", "P-PAR", c.F.Cust1);
        var key = Guid.NewGuid();

        // Trzecia sesja trzyma blokadę projektu, więc oba identyczne żądania czekają na nią po wstępnych sprawdzeniach.
        PhaseChangeResult[] results;
        await using (var blocker = db.NewApp())
        {
            await using var tx = await blocker.Database.BeginTransactionAsync();
            await blocker.Database.ExecuteSqlRawAsync("SELECT 1 FROM erp.\"ProjTable\" WHERE \"RecId\" = {0} FOR UPDATE", project);
            var first = ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress, key: key);
            var second = ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress, key: key);
            await Task.Delay(1000);
            await tx.CommitAsync();
            results = await Task.WhenAll(first, second);
        }
        Assert.Equal(new[] { PhaseChangeOutcome.Changed, PhaseChangeOutcome.Repeated }, results.Select(r => r.Outcome).OrderBy(o => o));
        Assert.Single(await JournalAsync(c, project));

        // Ten sam klucz z inną treścią (faza docelowa lub powód) nie jest ponowieniem.
        Assert.Equal(PhaseChangeOutcome.Conflict, (await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.OnHold, key: key)).Outcome);
        Assert.Equal(PhaseChangeOutcome.Conflict, (await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress, "inny powód", key: key)).Outcome);
        Assert.Equal((ProjectPhaseCodes.InProgress, (string?)null), await PhaseAsync(c, project));
        Assert.Single(await JournalAsync(c, project));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Stale_form_is_rejected_after_hold_and_resume_back_to_the_same_phase(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var project = await db.AddProjectAsync("DEV1", "P-OLD", c.F.Cust1);
        Assert.True((await ChangeAsync(c, project, ProjectPhaseCodes.Created, ProjectPhaseCodes.InProgress)).Success);

        // Formularz otwarty w fazie „W realizacji”; w tym czasie ktoś wstrzymuje i wznawia projekt (ta sama faza).
        var oldForm = await VersionOfAsync(db, project);
        Assert.True((await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.OnHold, version: oldForm)).Success);
        Assert.True((await ChangeAsync(c, project, ProjectPhaseCodes.OnHold, ProjectPhaseCodes.InProgress, version: await VersionOfAsync(db, project))).Success);

        var stale = await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Executed, version: oldForm);
        Assert.Equal(PhaseChangeOutcome.Conflict, stale.Outcome);
        Assert.Equal((ProjectPhaseCodes.InProgress, (string?)null), await PhaseAsync(c, project));
        Assert.True((await ChangeAsync(c, project, ProjectPhaseCodes.InProgress, ProjectPhaseCodes.Executed, version: await VersionOfAsync(db, project))).Success);
    }
}
