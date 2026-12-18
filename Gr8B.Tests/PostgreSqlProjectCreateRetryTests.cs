using System.Net;
using System.Text.RegularExpressions;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>
/// US-007 na PostgreSQL dla projektu: numer PRJ jest unikalny w spółce (osobne liczniki A i B), a ponowienie utworzenia
/// po utracie odpowiedzi zwraca ten sam projekt bez drugiej rezerwacji numeru (wzorzec #165).
/// </summary>
public class PostgreSqlProjectCreateRetryTests
{
    private const string Account = "editor-account";
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private sealed class Env
    {
        public required PostgreSqlCompanyKeysTests.TemporaryDb Db { get; init; }
        public required PostgreSqlCompanyKeysTests.Fixtures F { get; init; }
        public required UserContextService User { get; init; }
        public required long Employee { get; init; }

        public ProjTablesController In(AppDbContext app, string company, NumberSequenceService? numbers = null) =>
            new(app, numbers ?? new NumberSequenceService(app), Mapper, User, new FixedCompanyContext(company));

        public ProjTableVM Input(long? cust, string name) => new()
        {
            CreateToken = Guid.NewGuid(), ProjName = name, CustId = cust, ProjPriority = Db.Priority, IsActive = true
        };

        public async Task<IActionResult> CreateAsync(string company, ProjTableVM input, Func<AppDbContext, NumberSequenceService>? numbers = null)
        {
            await using var app = Db.NewApp(User);
            return await In(app, company, numbers?.Invoke(app)).Create(Copy(input));
        }

        public async Task<(int Projects, int Operations, int NextNumber)> CountsAsync(string company = "DEV1")
        {
            await using var read = Db.NewApp();
            return (await read.ProjTables.CountAsync(p => p.DataAreaId == company && p.ProjId.StartsWith("PRJ-")),
                await read.DocumentCreateOperations.CountAsync(o => o.DataAreaId == company),
                await read.NumberSequences.Where(n => n.DataAreaId == company && n.Code == "PRJ").Select(n => n.NextNumber).SingleAsync());
        }
    }

    private static async Task<Env> SetUpAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        await SeedSequencesAsync(db);
        var employee = await db.AddEmployeeAsync();
        return new Env { Db = db, F = f, User = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks()), Employee = employee };
    }

    private static async Task SeedSequencesAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var app = db.NewApp();
        foreach (var company in new[] { "DEV1", "DEV2" })
            app.NumberSequences.Add(new NumberSequence { DataAreaId = company, Code = "PRJ", Format = "PRJ-{###}", NextNumber = 1, ResetAnnually = false, LastReset = DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow });
        await app.SaveChangesAsync();
    }

    /// <summary>Każde żądanie wiąże własną kopię formularza, jak przy ponownym wysłaniu z przeglądarki.</summary>
    private static ProjTableVM Copy(ProjTableVM i) => new()
    {
        CreateToken = i.CreateToken, ProjName = i.ProjName, Description = i.Description, CustId = i.CustId, ProjPriority = i.ProjPriority,
        IsActive = i.IsActive, StartDate = i.StartDate, EndDate = i.EndDate, Notes = i.Notes, BudgetAmount = i.BudgetAmount
    };

    private static long DetailsId(IActionResult result)
    {
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ProjTablesController.Details), redirect.ActionName);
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
    public async Task Project_numbers_are_unique_per_company_and_a_retry_returns_the_same_project(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);

        // Ponowienie tego samego formularza po udanym zapisie: ten sam RecId, jedna rezerwacja numeru.
        // Przed zmianą ponowienie kończyło się odmową „nazwa już istnieje”, a utracona odpowiedź nie wskazywała projektu.
        var form = e.Input(e.F.Cust1, "Projekt A");
        var first = DetailsId(await e.CreateAsync("DEV1", form));
        Assert.Equal(first, DetailsId(await e.CreateAsync("DEV1", form)));
        Assert.Equal((1, 1, 2), await e.CountsAsync());

        // Spółka DEV2 dostaje własny PRJ-001 (wcześniej globalny indeks i kontrola numeru to blokowały).
        var dev2 = DetailsId(await e.CreateAsync("DEV2", e.Input(e.F.Cust2, "Projekt B")));
        var next = DetailsId(await e.CreateAsync("DEV1", e.Input(e.F.Cust1, "Projekt C")));
        await using (var read = db.NewApp())
        {
            var numbers = await read.ProjTables.AsNoTracking().Where(p => p.ProjId.StartsWith("PRJ-")).OrderBy(p => p.RecId)
                .Select(p => new { p.RecId, p.DataAreaId, p.ProjId }).ToListAsync();
            Assert.Equal(new[] { (first, "DEV1", "PRJ-001"), (dev2, "DEV2", "PRJ-001"), (next, "DEV1", "PRJ-002") },
                numbers.Select(n => (n.RecId, n.DataAreaId, n.ProjId)).ToArray());
        }

        // Baza nadal odrzuca duplikat numeru w tej samej spółce.
        await using (var app = db.NewApp())
        {
            app.ProjTables.Add(new ProjTable { DataAreaId = "DEV1", ProjId = "PRJ-001", ProjName = "duplikat", CreatedDate = DateTime.UtcNow, ProjPriority = db.Priority });
            var duplicate = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            Assert.Equal("UQ_ProjTable_Company_ProjId", ((PostgresException)duplicate.InnerException!).ConstraintName);
        }

        // Ten sam token z inną treścią: konflikt 409 z numerem utworzonego projektu, bez nowego dokumentu i numeru.
        var changed = Copy(form);
        changed.Description = "inna treść";
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            var conflict = Assert.IsType<ViewResult>(await controller.Create(changed));
            Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
            Assert.Contains(controller.ModelState[string.Empty]!.Errors, x => x.ErrorMessage.Contains("PRJ-001"));
        }
        Assert.Equal((2, 2, 3), await e.CountsAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_project_create_with_one_token_creates_one_project_and_one_reservation(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);

        var form = e.Input(e.F.Cust1, "Projekt równoległy");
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
    public async Task Refusal_or_failure_before_project_save_leaves_no_result(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);
        var form = e.Input(e.F.Cust1, "Projekt poprawiany");

        // Odmowa walidacji (klient innej spółki): token zostaje w formularzu, bez operacji i bez rezerwacji numeru.
        var invalid = Copy(form);
        invalid.CustId = e.F.Cust2;
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            var view = Assert.IsType<ViewResult>(await controller.Create(invalid));
            Assert.False(controller.ModelState.IsValid);
            Assert.Equal(form.CreateToken, Assert.IsType<ProjTableVM>(view.Model).CreateToken);
        }
        Assert.Equal((0, 0, 1), await e.CountsAsync());

        // Awaria przed zatwierdzeniem numeru: wycofanie usuwa zajęcie operacji; poprawny formularz zapisuje jeden projekt.
        await Assert.ThrowsAsync<InvalidOperationException>(() => e.CreateAsync("DEV1", form, app => new FailingNumberSequenceService(app)));
        Assert.Equal((0, 0, 1), await e.CountsAsync());
        var saved = DetailsId(await e.CreateAsync("DEV1", form));
        Assert.Equal(saved, DetailsId(await e.CreateAsync("DEV1", form)));
        Assert.Equal((1, 1, 2), await e.CountsAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_name_is_unique_per_company_and_other_companies_do_not_reveal_names(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var e = await SetUpAsync(db);
        using var scope = e.User.BeginScope(new Actor(Account, "editor"), e.Employee);

        // Ta sama nazwa w dwóch spółkach jest dozwolona (D02): każda spółka ma własny projekt.
        DetailsId(await e.CreateAsync("DEV1", e.Input(e.F.Cust1, "Wspólna nazwa")));
        DetailsId(await e.CreateAsync("DEV2", e.Input(e.F.Cust2, "Wspólna nazwa")));

        // W tej samej spółce nazwa jest zajęta: odmowa walidacji (nowy formularz), bez zapisu i bez rezerwacji numeru.
        await using (var app = db.NewApp(e.User))
        {
            var controller = e.In(app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Create(e.Input(e.F.Cust1, "Wspólna nazwa")));
            Assert.Contains(nameof(ProjTableVM.ProjName), controller.ModelState.Keys);
        }
        Assert.Equal((1, 1, 2), await e.CountsAsync("DEV1"));
        Assert.Equal((1, 1, 2), await e.CountsAsync("DEV2"));

        // Sprawdzenie dostępności nazwy widzi tylko projekty własnej spółki.
        DetailsId(await e.CreateAsync("DEV1", e.Input(e.F.Cust1, "Tylko DEV1")));
        async Task<bool> Available(string company, string name)
        {
            await using var app = db.NewApp(e.User);
            return Assert.IsType<bool>((await e.In(app, company).IsProjNameAvailable(name)).Value);
        }
        Assert.False(await Available("DEV1", "Tylko DEV1"));
        Assert.True(await Available("DEV2", "Tylko DEV1"));
    }

    private static void UseNpgsql<TContext>(IServiceCollection services, string connection, string schema) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                     && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                     && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
            services.Remove(d);
        services.AddDbContext<TContext>(o => o.UseNpgsql(connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    }

    private static string HiddenValue(string html, string name)
    {
        var m = Regex.Match(html, $"name=\"{name}\"[^>]*value=\"([^\"]*)\"|value=\"([^\"]*)\"[^>]*name=\"{name}\"");
        Assert.True(m.Success, $"Brak pola {name} w formularzu.");
        return m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Project_form_resubmitted_over_http_returns_the_same_project_until_membership_is_revoked(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        await SeedSequencesAsync(db);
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

        var html = await client.GetStringAsync("/ProjTables/Create?company=DEV1");
        var token = HiddenValue(html, "CreateToken");
        Assert.NotEqual(token, HiddenValue(await client.GetStringAsync("/ProjTables/Create?company=DEV1"), "CreateToken"));
        var fields = new Dictionary<string, string>
        {
            ["CreateToken"] = token, ["ProjName"] = "Projekt HTTP", ["CustId"] = f.Cust1.ToString(),
            ["ProjPriority"] = db.Priority.ToString(), ["IsActive"] = "true", ["__RequestVerificationToken"] = FormToken(html)
        };
        async Task<HttpResponseMessage> Post() => await client.PostAsync("/ProjTables/Create?company=DEV1", new FormUrlEncodedContent(fields));

        var first = await Post();
        var body = first.StatusCode == HttpStatusCode.Redirect ? "" : WebUtility.HtmlDecode(await first.Content.ReadAsStringAsync());
        Assert.True(first.StatusCode == HttpStatusCode.Redirect, "Create nie przekierował: " + first.StatusCode + " " +
            string.Join(" | ", Regex.Matches(body, "(field-validation-error|validation-summary-errors)[^>]*>(.*?)</(span|div)>", RegexOptions.Singleline).Select(m => Regex.Replace(m.Groups[2].Value, "<[^>]+>|\\s+", " ").Trim())));
        var retried = await Post();
        Assert.Equal(HttpStatusCode.Redirect, retried.StatusCode);
        Assert.Equal(first.Headers.Location, retried.Headers.Location);
        await using (var read = db.NewApp())
        {
            var saved = await read.ProjTables.AsNoTracking().SingleAsync(p => p.ProjName == "Projekt HTTP");
            Assert.Equal(("DEV1", "PRJ-001"), (saved.DataAreaId, saved.ProjId));
            Assert.EndsWith($"/ProjTables/Details/{saved.RecId}", first.Headers.Location!.OriginalString);
            Assert.Equal(accountId, (await read.DocumentCreateOperations.AsNoTracking().SingleAsync()).AccountId);
        }

        fields["Notes"] = "zmienione";
        Assert.Equal(HttpStatusCode.Conflict, (await Post()).StatusCode);
        fields.Remove("Notes");

        await factory.SetMembershipAsync(accountId, dev1, false);
        var revoked = await Post();
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
        Assert.Null(revoked.Headers.Location);
        Assert.DoesNotContain("PRJ-001", await revoked.Content.ReadAsStringAsync());
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.ProjTables.CountAsync(p => p.ProjName == "Projekt HTTP"));
    }
}
