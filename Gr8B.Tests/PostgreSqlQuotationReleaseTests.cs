using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Gr8B.Services;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-020 / US-010: wydanie wersji oferty z migawką, nowa wersja robocza, przekazanie i odmowy bez skutków.</summary>
public class PostgreSqlQuotationReleaseTests
{
    private const string Pwd = "Tests-Passw0rd!";

    private sealed class Gate(Func<bool> open) : IFinanceProfileGate
    {
        public Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default)
            => Task.FromResult<string?>(open() ? null : ConfigurationFinanceProfileGate.NotApproved);
    }

    private sealed class Ctx
    {
        public required PostgreSqlCompanyKeysTests.TemporaryDb Db { get; init; }
        public required PostgreSqlCompanyKeysTests.Fixtures F { get; init; }
        public long Employee { get; init; }
        public long Released { get; init; }
        public long Draft { get; init; }
        public QuotationActor Actor => new(Employee, "editor");
    }

    private static async Task<Ctx> SetupAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var probe = await db.AddQuotationAsync("DEV1", "PROBE", f.Cust1, null);
        await db.MakeEditableAsync(probe);
        await using var app = db.NewApp();
        // Stan WYD pochodzi z migracji QuotationReleasedStatus, nie z danych testu.
        var released = await app.SalesQuotationStatuses.AsNoTracking().SingleAsync(s => s.StatusCode == QuotationStatusCodes.Released);
        Assert.True(released.IsActive);
        Assert.False(released.IsDefault);
        var draft = await app.SalesQuotationStatuses.Where(s => s.StatusCode == QuotationStatusCodes.Draft).Select(s => s.RecId).SingleAsync();
        return new Ctx { Db = db, F = f, Employee = employee, Released = released.RecId, Draft = draft };
    }

    /// <summary>Robocza oferta z dwiema pozycjami 1 x 10 (razem 20).</summary>
    private static async Task<long> QuotationAsync(Ctx c, string number, string company = "DEV1", int lines = 2)
    {
        var id = await c.Db.AddQuotationAsync(company, number, company == "DEV1" ? c.F.Cust1 : c.F.Cust2, null);
        await c.Db.MakeEditableAsync(id);
        for (var i = 1; i <= lines; i++)
            await c.Db.AddLineAsync(company, id, i);
        return id;
    }

    private static async Task<uint> VersionAsync(Ctx c, long id)
    {
        await using var app = c.Db.NewApp();
        return (await app.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == id)).Version;
    }

    private static SalesQuotationReleaseService Service(AppDbContext app, bool open = true, DateOnly? today = null)
        => new(app, new Gate(() => open), today == null ? null : () => today.Value);

    private static async Task<(int Versions, int Log)> CountsAsync(Ctx c)
    {
        await using var app = c.Db.NewApp();
        return (await app.SalesQuotationVersions.CountAsync(), await app.SalesQuotationStatusChanges.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Release_snapshots_the_draft_and_a_new_revision_keeps_the_previous_version(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await QuotationAsync(c, "SQ-1");

        QuotationActionResult result;
        await using (var app = db.NewApp())
            result = await Service(app).ReleaseAsync(new("DEV1", q, await VersionAsync(c, q), Guid.NewGuid(), c.Actor));
        Assert.Equal(QuotationOutcome.Done, result.Outcome);

        string custName, itemName;
        await using (var read = db.NewApp())
        {
            var v = await read.SalesQuotationVersions.AsNoTracking().Include(x => x.Lines).SingleAsync();
            var header = await read.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == q);
            custName = (await read.CustTables.AsNoTracking().SingleAsync(x => x.RecId == c.F.Cust1)).CustName;
            itemName = v.Lines.First().ItemName;
            Assert.Equal((1, "SQ-1", 20m, c.F.Cust1, custName), (v.VersionNo, v.QuotationNumber, v.TotalAmount, v.CustId, v.CustName));
            Assert.Equal((c.Employee, "editor", "DEV1"), (v.ReleasedByEmployeeId, v.ReleasedByAccount, v.DataAreaId));
            Assert.Equal(Gr8B.Engine.Pricing.CalculationProfiles.TestPlnHalfUp.Version, v.ProfileVersion);
            Assert.False(string.IsNullOrEmpty(v.CurrencyCode));
            Assert.Equal(new[] { 1, 2 }, v.Lines.OrderBy(l => l.LineNum).Select(l => l.LineNum));
            Assert.All(v.Lines, l => Assert.Equal((1m, 10m, 10m), (l.Qty, l.SalesPrice, l.LineAmount)));
            Assert.Equal(c.Released, header.SalesQuotationStatus);
            var log = await read.SalesQuotationStatusChanges.AsNoTracking().SingleAsync();
            Assert.Equal(("Release", 1, c.Draft, c.Released, "editor", c.Employee), (log.Action, log.VersionNo, log.FromStatus, log.ToStatus, log.ActorAccount, log.ActorEmployeeId));
        }

        // Wydana wersja nie przyjmuje zmian: drugi zapis wydania, edycja nagłówka i pozycji są odrzucane przez serwer.
        await using (var app = db.NewApp())
            Assert.Equal(QuotationOutcome.Conflict, (await Service(app).ReleaseAsync(new("DEV1", q, await VersionAsync(c, q), Guid.NewGuid(), c.Actor))).Outcome);
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using (userContext.BeginScope(new Actor("editor-account", "editor"), c.Employee))
        {
            long lineId; uint lineVersion;
            await using (var read = db.NewApp())
            {
                var line = await read.SalesQuotationLines.AsNoTracking().FirstAsync(l => l.QuotationId == q);
                (lineId, lineVersion) = (line.RecId, line.Version);
            }
            await using (var app = db.NewApp(userContext))
            {
                var lines = new SalesQuotationLinesController(app, new FixedCompanyContext("DEV1"), userContext);
                var item = await db.ItemAsync();
                Assert.IsType<ConflictObjectResult>(await lines.Update(q, lineId, new SalesQuotationLineInput { ItemId = item, Qty = 5m, SalesPrice = 1m, Version = lineVersion }));
                Assert.IsType<ConflictObjectResult>(await lines.Add(q, new SalesQuotationLineInput { ItemId = item, Qty = 5m, SalesPrice = 1m }));
            }
            await using (var app = db.NewApp(userContext))
            {
                var quotations = new SalesQuotationTablesController(app, userContext, new NumberSequenceService(app), null!, new FixedCompanyContext("DEV1"));
                Assert.IsType<ConflictObjectResult>(await quotations.Edit(q));
                Assert.IsType<ConflictObjectResult>(await quotations.DeleteConfirmed(q));
                var vm = Assert.IsType<SalesQuotationTableVM>(Assert.IsType<ViewResult>(await quotations.Details(q)).Model);
                Assert.True(vm.IsReleased);
                Assert.False(vm.IsEditable);
                Assert.Single(vm.Versions);
            }
        }

        // Kartoteki zmieniają się po wydaniu: migawka wersji zostaje bez zmian.
        await using (var app = db.NewApp())
        {
            (await app.CustTables.SingleAsync(x => x.RecId == c.F.Cust1)).CustName = "Nowa nazwa klienta";
            foreach (var i in await app.InventTables.ToListAsync()) i.ItemName = "Nowa nazwa towaru";
            await app.SaveChangesAsync();
        }

        // Nowa wersja: oferta wraca do szkicu, zmiana ceny i ponowne wydanie tworzą wersję 2; wersja 1 zachowuje treść i kwoty.
        await using (var app = db.NewApp())
            Assert.Equal(QuotationOutcome.Done, (await Service(app).NewRevisionAsync("DEV1", q, await VersionAsync(c, q), "klient prosi o rabat", c.Actor)).Outcome);
        await using (var app = db.NewApp())
        {
            Assert.Equal(c.Draft, (await app.SalesQuotationTables.SingleAsync(x => x.RecId == q)).SalesQuotationStatus);
            var line = await app.SalesQuotationLines.FirstAsync(l => l.QuotationId == q && l.LineNum == 1);
            line.SalesPrice = 8m;
            line.LineAmount = 8m;
            await app.SaveChangesAsync();
        }
        await using (var app = db.NewApp())
            Assert.Equal(QuotationOutcome.Done, (await Service(app).ReleaseAsync(new("DEV1", q, await VersionAsync(c, q), Guid.NewGuid(), c.Actor))).Outcome);
        await using (var read = db.NewApp())
        {
            var versions = await read.SalesQuotationVersions.AsNoTracking().Include(x => x.Lines).OrderBy(x => x.VersionNo).ToListAsync();
            Assert.Equal(2, versions.Count);
            Assert.Equal((20m, custName, itemName), (versions[0].TotalAmount, versions[0].CustName, versions[0].Lines.First().ItemName));
            Assert.Equal(10m, versions[0].Lines.Single(l => l.LineNum == 1).LineAmount);
            Assert.Equal((2, 18m, "Nowa nazwa klienta", "Nowa nazwa towaru"), (versions[1].VersionNo, versions[1].TotalAmount, versions[1].CustName, versions[1].Lines.First().ItemName));
            Assert.Equal(new[] { "Release", "NewRevision", "Release" },
                await read.SalesQuotationStatusChanges.AsNoTracking().OrderBy(x => x.RecId).Select(x => x.Action).ToArrayAsync());
            Assert.Equal("klient prosi o rabat", (await read.SalesQuotationStatusChanges.AsNoTracking().SingleAsync(x => x.Action == "NewRevision")).Reason);
        }

        // Wydana wersja jest chroniona także w bazie: ponowne użycie numeru wersji jest odrzucone.
        await using (var app = db.NewApp())
        {
            var v1 = await app.SalesQuotationVersions.AsNoTracking().SingleAsync(x => x.VersionNo == 1);
            app.SalesQuotationVersions.Add(new SalesQuotationVersion
            {
                DataAreaId = "DEV1", QuotationRecId = q, VersionNo = 1, RequestKey = Guid.NewGuid(), ReleasedDateTime = DateTime.UtcNow,
                ReleasedByEmployeeId = c.Employee, ReleasedByAccount = "x", ProfileVersion = "x", QuotationNumber = "SQ-1",
                QuotationDate = v1.QuotationDate, ValidUntilDate = v1.ValidUntilDate, CustId = c.F.Cust1, CustAlias = "x", CustName = "x",
                CurrencyRecId = v1.CurrencyRecId, CurrencyCode = "PLN"
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Refused_release_leaves_no_version_and_no_log(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await QuotationAsync(c, "SQ-R");
        var empty = await QuotationAsync(c, "SQ-E", lines: 0);
        var foreign = await QuotationAsync(c, "SQ-F", company: "DEV2");

        async Task<QuotationOutcome> ReleaseAsync(long id, uint? version = null, string company = "DEV1", bool open = true, DateOnly? today = null)
        {
            await using var app = db.NewApp();
            return (await Service(app, open, today).ReleaseAsync(new(company, id, version ?? await VersionAsync(c, id), Guid.NewGuid(), c.Actor))).Outcome;
        }

        // Profil niezatwierdzony (testowy poza dev), nieaktualna wersja, obca spółka, brak pozycji, minięta ważność.
        Assert.Equal(QuotationOutcome.Blocked, await ReleaseAsync(q, open: false));
        Assert.Equal(QuotationOutcome.Conflict, await ReleaseAsync(q, version: await VersionAsync(c, q) + 1000));
        Assert.Equal(QuotationOutcome.NotFound, await ReleaseAsync(foreign, company: "DEV1"));
        Assert.Equal(QuotationOutcome.NotFound, await ReleaseAsync(q, company: "DEV2"));
        Assert.Equal(QuotationOutcome.Invalid, await ReleaseAsync(empty));
        Assert.Equal(QuotationOutcome.Invalid, await ReleaseAsync(q, today: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))));

        // Kwota pozycji niezgodna z kalkulacją (np. zapis z pominięciem serwera) blokuje wydanie.
        await using (var app = db.NewApp())
        {
            (await app.SalesQuotationLines.FirstAsync(l => l.QuotationId == q)).LineAmount = 999m;
            await app.SaveChangesAsync();
        }
        Assert.Equal(QuotationOutcome.Invalid, await ReleaseAsync(q));

        // Słownik bez stanu WYD: kontrolowana odmowa zamiast zgadywania RecId (oferta poza tym poprawna).
        var valid = await QuotationAsync(c, "SQ-OK");
        await using (var app = db.NewApp())
        {
            (await app.SalesQuotationStatuses.SingleAsync(s => s.RecId == c.Released)).IsActive = false;
            await app.SaveChangesAsync();
        }
        Assert.Equal(QuotationOutcome.Invalid, await ReleaseAsync(valid));

        Assert.Equal((0, 0), await CountsAsync(c));
        await using (var read = db.NewApp())
            Assert.All(await read.SalesQuotationTables.AsNoTracking().Where(x => x.RecId == q || x.RecId == empty).ToListAsync(),
                x => Assert.Equal(c.Draft, x.SalesQuotationStatus));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Repeated_and_parallel_releases_create_one_version(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await QuotationAsync(c, "SQ-P");
        var version = await VersionAsync(c, q);
        var key = Guid.NewGuid();

        // Ponowienie z tym samym kluczem po utracie odpowiedzi zwraca tę samą wersję.
        long first;
        await using (var app = db.NewApp())
            first = (await Service(app).ReleaseAsync(new("DEV1", q, version, key, c.Actor))).VersionRecId!.Value;
        await using (var app = db.NewApp())
        {
            var again = await Service(app).ReleaseAsync(new("DEV1", q, version, key, c.Actor));
            Assert.Equal((QuotationOutcome.Repeated, first), (again.Outcome, again.VersionRecId!.Value));
        }

        // Dwie równoległe sesje z różnymi kluczami wydają tę samą wersję szkicu: powstaje dokładnie jedna wersja.
        var p = await QuotationAsync(c, "SQ-P2");
        var pv = await VersionAsync(c, p);
        async Task<QuotationOutcome> Run()
        {
            await using var app = db.NewApp();
            return (await Service(app).ReleaseAsync(new("DEV1", p, pv, Guid.NewGuid(), c.Actor))).Outcome;
        }
        var outcomes = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Run()));
        Assert.Single(outcomes, o => o == QuotationOutcome.Done);
        Assert.All(outcomes.Where(o => o != QuotationOutcome.Done), o => Assert.Equal(QuotationOutcome.Conflict, o));
        await using var read = db.NewApp();
        Assert.Equal(1, await read.SalesQuotationVersions.CountAsync(v => v.QuotationRecId == p));
        Assert.Equal(1, await read.SalesQuotationStatusChanges.CountAsync(x => x.QuotationRecId == p));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_retry_with_the_same_key_waiting_on_the_lock_returns_the_same_version(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await QuotationAsync(c, "SQ-R");
        var version = await VersionAsync(c, q);
        var key = Guid.NewGuid();

        // Trzecia sesja trzyma blokadę nagłówka: oba żądania przechodzą odczyt klucza i stanu ROB przed transakcją
        // i czekają w LockAsync. Dopiero gdy obie sesje czekają na blokadę, zwalniamy ją.
        await using var holder = new NpgsqlConnection(db.ConnectionString);
        await holder.OpenAsync();
        await using var hold = await holder.BeginTransactionAsync();
        await new NpgsqlCommand($"""SELECT 1 FROM erp."SalesQuotationTable" WHERE "RecId" = {q} FOR UPDATE""", holder, hold).ExecuteNonQueryAsync();

        async Task<QuotationActionResult> Run()
        {
            await using var app = db.NewApp();
            return await Service(app).ReleaseAsync(new("DEV1", q, version, key, c.Actor));
        }
        var first = Run();
        var second = Run();
        await using (var probe = new NpgsqlConnection(db.ConnectionString))
        {
            await probe.OpenAsync();
            var waiting = 0L;
            for (var i = 0; i < 200 && waiting < 2; i++)
            {
                await Task.Delay(50);
                waiting = (long)(await new NpgsqlCommand(
                    "SELECT count(*) FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND datname = current_database()",
                    probe).ExecuteScalarAsync())!;
            }
            Assert.Equal(2, waiting);
        }
        await hold.RollbackAsync();

        var results = await Task.WhenAll(first, second);
        Assert.Equal(new[] { QuotationOutcome.Done, QuotationOutcome.Repeated }, results.Select(r => r.Outcome).Order().ToArray());
        Assert.Equal(results[0].VersionRecId, results[1].VersionRecId);
        await using (var read = db.NewApp())
        {
            Assert.Equal(1, await read.SalesQuotationVersions.CountAsync(v => v.QuotationRecId == q));
            Assert.Equal(1, await read.SalesQuotationStatusChanges.CountAsync(x => x.QuotationRecId == q));
        }

        // Inny klucz po wydaniu to nowe żądanie na nieaktualnym stanie: konflikt, bez nowej wersji.
        await using (var app = db.NewApp())
        {
            var other = await Service(app).ReleaseAsync(new("DEV1", q, version, Guid.NewGuid(), c.Actor));
            Assert.Equal(QuotationOutcome.Conflict, other.Outcome);
            Assert.Null(other.VersionRecId);
        }
        await using (var read = db.NewApp())
            Assert.Equal(1, await read.SalesQuotationVersions.CountAsync(v => v.QuotationRecId == q));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Handover_is_recorded_once_without_changing_the_version(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await QuotationAsync(c, "SQ-H");
        long v;
        await using (var app = db.NewApp())
            v = (await Service(app).ReleaseAsync(new("DEV1", q, await VersionAsync(c, q), Guid.NewGuid(), c.Actor))).VersionRecId!.Value;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        async Task<QuotationOutcome> Record(DateOnly? date, string? channel, string company = "DEV1")
        {
            await using var app = db.NewApp();
            return (await Service(app).RecordHandoverAsync(company, q, v, date, channel, c.Actor)).Outcome;
        }
        Assert.Equal(QuotationOutcome.Invalid, await Record(today.AddDays(1), "e-mail"));
        Assert.Equal(QuotationOutcome.Invalid, await Record(today.AddDays(-1), "e-mail"));
        Assert.Equal(QuotationOutcome.Invalid, await Record(today, " "));
        Assert.Equal(QuotationOutcome.NotFound, await Record(today, "e-mail", "DEV2"));
        Assert.Equal(QuotationOutcome.Done, await Record(today, " e-mail "));
        Assert.Equal(QuotationOutcome.Conflict, await Record(today, "osobiście"));

        await using var read = db.NewApp();
        var version = await read.SalesQuotationVersions.AsNoTracking().SingleAsync();
        Assert.Equal((today, "e-mail", c.Employee, 20m), (version.HandoverDate!.Value, version.HandoverChannel, version.HandoverRecordedByEmployeeId!.Value, version.TotalAmount));
        Assert.Equal(new[] { "Release", "Handover" }, await read.SalesQuotationStatusChanges.AsNoTracking().OrderBy(x => x.RecId).Select(x => x.Action).ToArrayAsync());
        Assert.Equal(c.Released, (await read.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == q)).SalesQuotationStatus);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_release_requires_the_right_and_the_approved_profile(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await QuotationAsync(c, "SQ-HTTP");
        string email;
        await using (var read = db.NewApp())
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == c.Employee)).Email!;
        var user = email.Split('@')[0];

        void Npgsql<TContext>(IServiceCollection s, string schema) where TContext : DbContext
        {
            s.RemoveAll<DbContextOptions<TContext>>();
            foreach (var d in s.Where(d => d.ServiceType.IsGenericType && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                         && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
                s.Remove(d);
            s.AddDbContext<TContext>(o => o.UseNpgsql(db.ConnectionString, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
        }
        var gateOpen = false;
        using var factory = new AppFactory(configure: s =>
        {
            Npgsql<AuthDbContext>(s, "auth");
            Npgsql<AppDbContext>(s, "erp");
            s.RemoveAll<IFinanceProfileGate>();
            s.AddSingleton<IFinanceProfileGate>(new Gate(() => gateOpen));
        });
        var account = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        long dev1;
        await using (var read = db.NewApp())
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(account, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);

        async Task<Dictionary<string, string>> ReleaseFormAsync()
        {
            var html = await client.GetStringAsync($"/SalesQuotationTables/Details/{q}?company=DEV1");
            var form = Regex.Match(html, "<form[^>]*action=\"/SalesQuotationTables/Release/[^\"]*\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
            Assert.True(form.Success, "Brak formularza wydania na karcie oferty.");
            var fields = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(form.Groups[1].Value, "<input[^>]*>"))
            {
                var name = Regex.Match(m.Value, "name=\"([^\"]+)\"");
                var value = Regex.Match(m.Value, "value=\"([^\"]*)\"");
                if (name.Success) fields[name.Groups[1].Value] = value.Success ? WebUtility.HtmlDecode(value.Groups[1].Value) : "";
            }
            return fields;
        }

        // Bez prawa SalesQuotation.Release: odmowa zapisu.
        var fields = await ReleaseFormAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/SalesQuotationTables/Release/{q}?company=DEV1", new FormUrlEncodedContent(fields))).StatusCode);
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesQuotationRelease, "adm", null));

        // Profil niezatwierdzony: kontrolowana odmowa z komunikatem, bez wersji.
        var blocked = await client.PostAsync($"/SalesQuotationTables/Release/{q}?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Contains("US-032", WebUtility.HtmlDecode(await blocked.Content.ReadAsStringAsync()));
        Assert.Equal((0, 0), await CountsAsync(c));

        // Profil zatwierdzony: wydanie, a ponowienie tego samego formularza nie tworzy drugiej wersji.
        gateOpen = true;
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync($"/SalesQuotationTables/Release/{q}?company=DEV1", new FormUrlEncodedContent(fields))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync($"/SalesQuotationTables/Release/{q}?company=DEV1", new FormUrlEncodedContent(fields))).StatusCode);
        Assert.Equal((1, 1), await CountsAsync(c));

        var details = await client.GetStringAsync($"/SalesQuotationTables/Details/{q}?company=DEV1");
        Assert.Contains("quotationVersions", details);
        Assert.DoesNotContain("/SalesQuotationTables/Release/", details);
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync($"/SalesQuotationTables/Edit/{q}?company=DEV1")).StatusCode);
        var page = await client.GetAsync($"/SalesQuotationTables/QuotationVersion/{q}?versionNo=1&company=DEV1");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("SQ-HTTP", await page.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/SalesQuotationTables/QuotationVersion/{q}?versionNo=2&company=DEV1")).StatusCode);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Release_snapshots_the_amount_discount_and_refuses_an_amount_that_does_not_follow_it(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await QuotationAsync(c, "SQ-DA", lines: 1);
        // Pozycja 10 × 100, −10%, −50 = 850 (US-011), zapisana jak przez serwer.
        await using (var app = db.NewApp())
        {
            var l = await app.SalesQuotationLines.SingleAsync(x => x.QuotationId == q);
            (l.SalesQty, l.SalesPrice, l.LineDiscountPercent, l.LineDiscountAmount, l.LineAmount) = (10m, 100m, 10m, 50m, 900m);
            await app.SaveChangesAsync();
        }
        // Kwota bez rabatu kwotowego (900) nie zgadza się z kalkulacją: odmowa wydania.
        await using (var app = db.NewApp())
            Assert.Equal(QuotationOutcome.Invalid, (await Service(app).ReleaseAsync(new("DEV1", q, await VersionAsync(c, q), Guid.NewGuid(), c.Actor))).Outcome);
        await using (var app = db.NewApp())
        {
            (await app.SalesQuotationLines.SingleAsync(x => x.QuotationId == q)).LineAmount = 850m;
            await app.SaveChangesAsync();
        }
        await using (var app = db.NewApp())
            Assert.Equal(QuotationOutcome.Done, (await Service(app).ReleaseAsync(new("DEV1", q, await VersionAsync(c, q), Guid.NewGuid(), c.Actor))).Outcome);
        await using (var read = db.NewApp())
        {
            var v = await read.SalesQuotationVersions.AsNoTracking().Include(x => x.Lines).SingleAsync();
            var line = Assert.Single(v.Lines);
            Assert.Equal((10m, 50m, 850m), (line.DiscountPercent, line.DiscountAmount, line.LineAmount));
            Assert.Equal(850m, v.TotalAmount);
        }
    }
}
