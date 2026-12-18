using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Models.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// TSK-003 na rzeczywistym PostgreSQL: konto Identity (tekst, nienumeryczne id) i pracownik (RecId) są odrębne,
/// audyt nie opiera się na HttpContext, a brak powiązania z pracownikiem kończy się odmową bez wartości zastępczych.
/// Baza o losowej nazwie gr8b_actor_* jest tworzona na instancji GR8B_POSTGRES_TEST_A i usuwana po teście.
/// </summary>
public class PostgreSqlActorTests
{
    private const string AccountId = "9f1c2d3e-ab12-4c5d-8e9f-0a1b2c3d4e5f";

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Audit_records_the_employee_for_a_non_numeric_account_and_never_rewrites_creation(string variable)
    {
        await using var db = await TemporaryDatabase.CreateAsync(variable);
        var employee = await db.AddEmployeeAsync("AUD-1", "audit@example.test");
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        var (custId, activityTypeId) = await db.AddActivityFixturesAsync();

        // Zadanie w tle: brak HttpContext, jawny wykonawca.
        await using var ctx = db.NewApp(userContext);
        CrmActivityTable activity;
        using (userContext.BeginScope(new Actor(AccountId, "job"), employee))
        {
            activity = new CrmActivityTable { DataAreaId = "DEV1", CustId = custId, ActivityTypeId = activityTypeId, Subject = "created", ActivityDate = DateTime.UtcNow };
            ctx.CrmActivityTables.Add(activity);
            await ctx.SaveChangesAsync();
        }
        await using (var read = db.NewApp())
        {
            var stored = await read.CrmActivityTables.SingleAsync(a => a.RecId == activity.RecId);
            Assert.Equal(employee, stored.CreatedBy);
            Assert.NotNull(stored.CreatedDateTime);
            Assert.Null(stored.ModifiedBy);
            Assert.Equal(AccountId, stored.CreatedByAccountId);
            Assert.Null(stored.ModifiedByAccountId);
        }
        ctx.ChangeTracker.Clear();
        DateTime createdAt;
        uint storedVersion;
        await using (var read = db.NewApp())
        {
            var row = await read.CrmActivityTables.SingleAsync(a => a.RecId == activity.RecId);
            createdAt = row.CreatedDateTime!.Value;
            storedVersion = row.Version;
        }

        // Edycja z formularza podsyła sfałszowane pola utworzenia; autor i data utworzenia zostają, modyfikacja jest aktualna.
        var otherEmployee = await db.AddEmployeeAsync("AUD-2", "editor@example.test");
        using (userContext.BeginScope(new Actor("another-account-id", "editor"), otherEmployee))
        {
            var forged = new CrmActivityTable
            {
                RecId = activity.RecId, DataAreaId = "DEV1", Version = storedVersion, CustId = custId, ActivityTypeId = activityTypeId, Subject = "edited",
                ActivityDate = DateTime.UtcNow, CreatedBy = 999_999, CreatedDateTime = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };
            ctx.Update(forged);
            await ctx.SaveChangesAsync();
        }
        await using (var read = db.NewApp())
        {
            var stored = await read.CrmActivityTables.SingleAsync(a => a.RecId == activity.RecId);
            Assert.Equal("edited", stored.Subject);
            Assert.Equal(employee, stored.CreatedBy);
            Assert.Equal(createdAt, stored.CreatedDateTime!.Value);
            Assert.Equal(otherEmployee, stored.ModifiedBy);
            Assert.True(stored.ModifiedDateTime!.Value >= createdAt);
            Assert.Equal(AccountId, stored.CreatedByAccountId);
            Assert.Equal("another-account-id", stored.ModifiedByAccountId);
        }

        // Dwa rozne konta powiazane z tym samym pracownikiem: pracownik ten sam, konta rozroznione w audycie.
        ctx.ChangeTracker.Clear();
        await using (var read = db.NewApp())
            storedVersion = (await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == activity.RecId)).Version;
        using (userContext.BeginScope(new Actor("third-account-id", "third"), employee))
        {
            var again = new CrmActivityTable
            {
                RecId = activity.RecId, DataAreaId = "DEV1", Version = storedVersion, CustId = custId, ActivityTypeId = activityTypeId, Subject = "edited again",
                ActivityDate = DateTime.UtcNow, CreatedByAccountId = "forged", CreatedBy = 999_999
            };
            ctx.Update(again);
            await ctx.SaveChangesAsync();
        }
        await using (var read = db.NewApp())
        {
            var stored = await read.CrmActivityTables.SingleAsync(a => a.RecId == activity.RecId);
            Assert.Equal(employee, stored.CreatedBy);
            Assert.Equal(employee, stored.ModifiedBy);
            Assert.Equal(AccountId, stored.CreatedByAccountId);
            Assert.Equal("third-account-id", stored.ModifiedByAccountId);
            Assert.Equal(createdAt, stored.CreatedDateTime!.Value);
        }

        // Konto bez powiązania z pracownikiem: czytelna odmowa, nic nie zostaje zapisane.
        ctx.ChangeTracker.Clear();
        using (userContext.BeginScope(new Actor("unlinked-account", "unlinked"), null))
        {
            ctx.CrmActivityTables.Add(new CrmActivityTable { DataAreaId = "DEV1", CustId = custId, ActivityTypeId = activityTypeId, Subject = "refused", ActivityDate = DateTime.UtcNow });
            await Assert.ThrowsAsync<ActorRequirementException>(() => ctx.SaveChangesAsync());
        }
        ctx.ChangeTracker.Clear();
        // Brak wykonawcy w ogóle (np. zadanie bez kontekstu): także odmowa.
        ctx.CrmActivityTables.Add(new CrmActivityTable { DataAreaId = "DEV1", CustId = custId, ActivityTypeId = activityTypeId, Subject = "no actor", ActivityDate = DateTime.UtcNow });
        await Assert.ThrowsAsync<ActorRequirementException>(() => ctx.SaveChangesAsync());
        await using var verify = db.NewApp();
        Assert.Equal(1, await verify.CrmActivityTables.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task ProjTables_edit_ignores_forged_creation_fields_and_stamps_the_account(string variable)
    {
        await using var db = await TemporaryDatabase.CreateAsync(variable);
        var mapper = new AutoMapper.MapperConfiguration(
            cfg => cfg.AddProfile<Gr8B.Mapping.MappingProfile>(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        var createdAt = new DateTime(2024, 3, 1, 8, 0, 0, DateTimeKind.Utc);
        long recId, priorityId;
        uint version;
        await using (var seed = db.NewApp())
        {
            var priority = new ProjectPrioryty { Code = "ED", Name = "Edit test", IsActive = true };
            seed.ProjectPrioryties.Add(priority);
            await seed.SaveChangesAsync();
            priorityId = priority.RecId;
            await seed.EnsureCompanyAsync("DEV1");
            var project = new ProjTable { DataAreaId = "DEV1", ProjId = "ED-1", ProjName = "Original", CreatedDate = createdAt, CreatedBy = AccountId, ProjPriority = priorityId };
            seed.ProjTables.Add(project);
            await seed.SaveChangesAsync();
            recId = project.RecId;
            version = project.Version; // formularz edycji odsyła wersję otwartego projektu (US-006)
        }

        await using (var app = db.NewApp(userContext))
        {
            using var scope = userContext.BeginScope(new Actor("editor-account-id", "editor"), null);
            var controller = new Gr8B.Controllers.ProjTablesController(app, null!, mapper, userContext, new FixedCompanyContext("DEV1"));
            var result = await controller.Edit(recId, new Gr8B.ViewModels.ProjTableVM
            {
                RecId = recId, Version = version, ProjId = "ED-1", ProjName = "Renamed", ProjPriority = priorityId,
                CreatedBy = "forged-author", CreatedDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                ModifiedBy = "forged-editor", ModifiedDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            Assert.IsType<Microsoft.AspNetCore.Mvc.RedirectToActionResult>(result);
        }

        await using var read = db.NewApp();
        var stored = await read.ProjTables.SingleAsync(p => p.RecId == recId);
        Assert.Equal("Renamed", stored.ProjName);
        Assert.Equal(AccountId, stored.CreatedBy);
        Assert.Equal(createdAt, stored.CreatedDate);
        Assert.Equal("editor-account-id", stored.ModifiedBy);
        Assert.InRange(stored.ModifiedDate!.Value, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task ProjTables_create_in_background_keeps_string_account_and_refuses_without_employee(string variable)
    {
        await using var db = await TemporaryDatabase.CreateAsync(variable);
        var mapper = new AutoMapper.MapperConfiguration(
            cfg => cfg.AddProfile<Gr8B.Mapping.MappingProfile>(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        var employee = await db.AddEmployeeAsync("PRJ-1", "project@example.test");
        long priorityId;
        await using (var seed = db.NewApp())
        {
            await seed.EnsureCompanyAsync("DEV1");
            var priority = new ProjectPrioryty { Code = "CR", Name = "Create test", IsActive = true };
            seed.ProjectPrioryties.Add(priority);
            if (!await seed.NumberSequences.AnyAsync(n => n.Code == "PRJ" && n.DataAreaId == "DEV1"))
                seed.NumberSequences.Add(new NumberSequence
                {
                    Code = "PRJ", DataAreaId = "DEV1", Format = "PRJ-{####}", NextNumber = 1,
                    LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow
                });
            await seed.SaveChangesAsync();
            priorityId = priority.RecId;
        }

        Gr8B.Controllers.ProjTablesController NewController(AppDbContext app) =>
            new(app, new NumberSequenceService(app), mapper, userContext, new FixedCompanyContext("DEV1"));
        Gr8B.ViewModels.ProjTableVM NewModel(string name) => new() { CreateToken = Guid.NewGuid(), ProjName = name, ProjPriority = priorityId, CreatedBy = "forged-author" };

        // Zadanie w tle bez HttpContext: autor to konto (GUID jako tekst), numerator zapisuje pracownika.
        await using (var app = db.NewApp(userContext))
        {
            using var scope = userContext.BeginScope(new Actor(AccountId, "job"), employee);
            Assert.IsType<Microsoft.AspNetCore.Mvc.RedirectToActionResult>(await NewController(app).Create(NewModel("Created in background")));
        }
        await using (var read = db.NewApp())
        {
            var stored = await read.ProjTables.SingleAsync();
            Assert.Equal("DEV1", stored.DataAreaId);
            Assert.Equal(AccountId, stored.CreatedBy);
            Assert.Equal(AccountId, stored.ModifiedBy);
            Assert.InRange(stored.CreatedDate, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
            var sequence = await read.NumberSequences.SingleAsync(n => n.Code == "PRJ" && n.DataAreaId == "DEV1");
            Assert.Equal(employee, sequence.ModifiedBy);
            Assert.Equal(2, sequence.NextNumber);
        }

        // Konto bez pracownika i brak wykonawcy: odmowa, nic nie zostaje zapisane, numerator bez zmian.
        await using (var app = db.NewApp(userContext))
        {
            using (userContext.BeginScope(new Actor("unlinked-account", "unlinked"), null))
                await Assert.ThrowsAsync<ActorRequirementException>(() => NewController(app).Create(NewModel("Refused unlinked")));
            await Assert.ThrowsAsync<ActorRequirementException>(() => NewController(app).Create(NewModel("Refused no actor")));
        }
        await using (var verify = db.NewApp())
        {
            Assert.Equal(1, await verify.ProjTables.CountAsync());
            Assert.Equal(2, (await verify.NumberSequences.SingleAsync(n => n.Code == "PRJ" && n.DataAreaId == "DEV1")).NextNumber);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task SalesQuotation_edit_keeps_creation_history_and_stamps_the_employee(string variable)
    {
        await using var db = await TemporaryDatabase.CreateAsync(variable);
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        var author = await db.AddEmployeeAsync("QT-1", "author@example.test");
        var editor = await db.AddEmployeeAsync("QT-2", "quotation-editor@example.test");
        var (custId, _) = await db.AddActivityFixturesAsync();
        var createdAt = new DateTime(2024, 5, 2, 9, 0, 0, DateTimeKind.Utc);
        long quotationId;
        await using (var seed = db.NewApp())
        {
            var currency = new CurrencyTable { CurrencyCode = "QTE", CurrencyName = "Quotation test", IsActive = true };
            var status = new SalesQuotationStatus { StatusId = 1, StatusCode = "ROB", StatusName = "Robocza", IsActive = true, IsDefault = true };
            seed.AddRange(currency, status);
            await seed.SaveChangesAsync();
            var quotation = new SalesQuotationTable
            {
                DataAreaId = "DEV1", QuotationId = "QT-0001", QuotationDate = createdAt, ValidUntilDate = createdAt.AddDays(14), CustId = custId,
                SalesQuotationStatus = status.RecId, CurrencyCode = currency.RecId,
                CreatedBy = author, CreatedDateTime = createdAt
            };
            seed.SalesQuotationTables.Add(quotation);
            await seed.SaveChangesAsync();
            quotationId = quotation.RecId;
        }

        await using (var app = db.NewApp(userContext))
        {
            SalesQuotationTable posted;
            await using (var load = db.NewApp())
                posted = await load.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == quotationId);
            posted.Notes = "edited";
            posted.CreatedBy = 999_999;
            posted.CreatedDateTime = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            using var scope = userContext.BeginScope(new Actor("editor-account-id", "editor"), editor);
            var controller = new Gr8B.Controllers.SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), null!, new FixedCompanyContext("DEV1"));
            Assert.IsType<Microsoft.AspNetCore.Mvc.RedirectToActionResult>(await controller.Edit(quotationId, PostgreSqlCompanyKeysTests.Form(posted)));
        }

        await using var read = db.NewApp();
        var stored = await read.SalesQuotationTables.SingleAsync(q => q.RecId == quotationId);
        Assert.Equal("edited", stored.Notes);
        Assert.Equal(author, stored.CreatedBy);
        Assert.Equal(createdAt, stored.CreatedDateTime);
        Assert.Equal(editor, stored.ModifiedBy);
        Assert.InRange(stored.ModifiedDateTime!.Value, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Employee_link_is_unique_active_and_case_insensitive_otherwise_there_is_none(string variable)
    {
        await using var db = await TemporaryDatabase.CreateAsync(variable);
        var linked = await db.AddEmployeeAsync("LNK-1", "Linked@Example.Test");
        await db.AddEmployeeAsync("LNK-2", "inactive@example.test", active: false);
        await db.AddEmployeeAsync("LNK-3", "twice@example.test");
        await db.AddEmployeeAsync("LNK-4", "TWICE@example.test");
        var linkedAccount = await db.AddAccountAsync("linked", "linked@example.test");
        var inactiveAccount = await db.AddAccountAsync("inactive", "inactive@example.test");
        var twiceAccount = await db.AddAccountAsync("twice", "twice@example.test");
        var strangerAccount = await db.AddAccountAsync("stranger", "stranger@example.test");

        using var scope = db.IdentityScope();
        var store = new EmployeeLinkStore(db.AppOptions, scope.Users);
        Assert.Equal(new[] { linked }, await store.FindActiveEmployeeIdsAsync(linkedAccount));
        Assert.Empty(await store.FindActiveEmployeeIdsAsync(inactiveAccount));
        Assert.Equal(2, (await store.FindActiveEmployeeIdsAsync(twiceAccount)).Count);
        Assert.Empty(await store.FindActiveEmployeeIdsAsync(strangerAccount));
        Assert.Empty(await store.FindActiveEmployeeIdsAsync("not-a-known-account"));

        // Przez kontrakt: jednoznaczne powiązanie daje pracownika, brak i niejednoznaczność odmowę; id konta zostaje tekstem.
        // Przez kontrakt i prawdziwy principal żądania: jednoznaczne powiązanie daje pracownika, brak i
        // niejednoznaczność odmowę; id konta zostaje tekstem (GUID), nigdy nie jest parsowane.
        static UserContextService ForRequest(string account, IEmployeeLinkStore links)
        {
            var identity = new System.Security.Claims.ClaimsIdentity(
                new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, account) }, "test");
            var http = new DefaultHttpContext { User = new System.Security.Claims.ClaimsPrincipal(identity) };
            return new UserContextService(new HttpContextAccessor { HttpContext = http }, links);
        }
        foreach (var (account, expected) in new[] { (linkedAccount, (long?)linked), (inactiveAccount, null), (twiceAccount, null), (strangerAccount, null) })
        {
            var svc = ForRequest(account, store);
            Assert.Equal(account, svc.RequireActor().AccountId);
            Assert.Equal(expected, await svc.GetEmployeeRecIdAsync());
            if (expected == null)
            {
                var ex = await Assert.ThrowsAsync<ActorRequirementException>(() => svc.RequireEmployeeRecIdAsync());
                Assert.Contains("powiązane z pracownikiem", ex.Message);
            }
            else
            {
                Assert.Equal(expected.Value, await svc.RequireEmployeeRecIdAsync());
            }
        }
    }

    private sealed class TemporaryDatabase : IAsyncDisposable
    {
        private readonly NpgsqlConnectionStringBuilder _server;
        private readonly string _name;
        private readonly string _connection;
        private long _seq;

        private TemporaryDatabase(NpgsqlConnectionStringBuilder server, string name)
        {
            _server = server;
            _name = name;
            _connection = new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = name }.ConnectionString;
        }

        public DbContextOptions<AppDbContext> AppOptions =>
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", "erp")).Options;

        public static async Task<TemporaryDatabase> CreateAsync(string variable)
        {
            var server = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(variable)!);
            Assert.Contains(server.Host, new[] { "localhost", "127.0.0.1" });
            Assert.StartsWith("gr8b_", server.Database!);
            var name = "gr8b_actor_" + Guid.NewGuid().ToString("N");
            await using (var admin = new NpgsqlConnection(server.ConnectionString))
            {
                await admin.OpenAsync();
                await new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin).ExecuteNonQueryAsync();
            }
            var db = new TemporaryDatabase(server, name);
            await using var auth = PostgreSqlModelTests.Auth(db._connection);
            await using var app = PostgreSqlModelTests.App(db._connection);
            await auth.Database.MigrateAsync();
            await app.Database.MigrateAsync();
            return db;
        }

        public AppDbContext NewApp(IUserContextService? userContext = null)
            => userContext == null ? new AppDbContext(AppOptions) : new AppDbContext(AppOptions, userContext);

        public async Task EnsureCompanyAsync(string code)
        {
            await using var app = NewApp();
            await app.EnsureCompanyAsync(code);
        }

        public async Task<long> AddEmployeeAsync(string code, string email, bool active = true)
        {
            await using var app = NewApp();
            var e = new Employee { EmployeeCode = code, FirstName = "A", LastName = "B", Email = email, IsActive = active,
                HireDate = new DateOnly(2026, 1, 2), CreatedDate = DateTime.UtcNow };
            app.Employees.Add(e);
            await app.SaveChangesAsync();
            return e.RecId;
        }

        public async Task<(long CustId, long ActivityTypeId)> AddActivityFixturesAsync()
        {
            await using var app = NewApp();
            var type = new CustomerTypeTable { TypeCode = "AUD", TypeName = "Audit", IsActive = true };
            var activityType = new CrmActivityTypeTable { Name = "Audit", IsActive = true };
            app.AddRange(type, activityType);
            await app.SaveChangesAsync();
            await EnsureCompanyAsync("DEV1");
            var cust = new CustTable { DataAreaId = "DEV1", CustAlias = "AUD", CustName = "Audit customer", IsActive = true, CustomerTypeId = type.RecId };
            app.Add(cust);
            await app.SaveChangesAsync();
            return (cust.RecId, activityType.RecId);
        }

        public async Task<string> AddAccountAsync(string userName, string email)
        {
            using var scope = IdentityScope();
            var user = new ApplicationUser { UserName = userName, Email = email };
            Assert.True((await scope.Users.CreateAsync(user)).Succeeded);
            Assert.False(long.TryParse(user.Id, out _));
            _seq++;
            return user.Id;
        }

        public IdentityHandle IdentityScope()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            var connection = _connection;
            services.AddScoped(_ => PostgreSqlModelTests.Auth(connection));
            services.AddIdentityCore<ApplicationUser>().AddEntityFrameworkStores<AuthDbContext>();
            return new IdentityHandle(services.BuildServiceProvider());
        }

        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();
            // Usuwamy wyłącznie bazę utworzoną przez ten test (losowa nazwa gr8b_actor_*).
            await using var admin = new NpgsqlConnection(_server.ConnectionString);
            await admin.OpenAsync();
            await new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)", admin).ExecuteNonQueryAsync();
        }
    }

    private sealed class IdentityHandle : IDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;
        public IdentityHandle(ServiceProvider provider) { _provider = provider; _scope = provider.CreateScope(); }
        public UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        public void Dispose() { _scope.Dispose(); _provider.Dispose(); }
    }
}
