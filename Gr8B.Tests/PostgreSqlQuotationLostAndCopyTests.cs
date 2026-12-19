using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>
/// US-012: oferta utracona lub nieważna nie jest konwertowana ani „poprawiana” wstecz; dalsza sprzedaż idzie przez
/// nową wersję (ważność) albo jawną kopię do nowej oferty, a historia źródła zostaje nietknięta.
/// </summary>
public class PostgreSqlQuotationLostAndCopyTests
{
    private const string Pwd = "Tests-Passw0rd!";

    private sealed class OpenGate : IFinanceProfileGate
    {
        public Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default) => Task.FromResult<string?>(null);
    }

    private sealed record Ctx(PostgreSqlCompanyKeysTests.TemporaryDb Db, PostgreSqlCompanyKeysTests.Fixtures F, long Employee)
    {
        public QuotationActor Actor => new(Employee, "editor");
    }

    private static async Task<Ctx> SetupAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        await db.EnsureOrderFixturesAsync();
        await using var app = db.NewApp();
        app.NumberSequences.Add(new NumberSequence { DataAreaId = "DEV1", Code = "SQ", Format = "SQ-{###}", NextNumber = 1, ResetAnnually = false,
            LastReset = DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow });
        await app.SaveChangesAsync();
        return new Ctx(db, f, employee);
    }

    private static async Task<uint> VersionOf(Ctx c, long quotation)
    {
        await using var app = c.Db.NewApp();
        return (await app.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == quotation)).Version;
    }

    private static async Task<(long Quotation, long Version)> ReleasedAsync(Ctx c, string number)
    {
        var id = await c.Db.AddQuotationAsync("DEV1", number, c.F.Cust1, null);
        await c.Db.MakeEditableAsync(id);
        await c.Db.AddLineAsync("DEV1", id, 1);
        await c.Db.AddLineAsync("DEV1", id, 2);
        await using var app = c.Db.NewApp();
        var result = await new SalesQuotationReleaseService(app, new OpenGate()).ReleaseAsync(new("DEV1", id, await VersionOf(c, id), Guid.NewGuid(), c.Actor));
        Assert.Equal(QuotationOutcome.Done, result.Outcome);
        return (id, result.VersionRecId!.Value);
    }

    private static async Task<QuotationActionResult> MarkLostAsync(Ctx c, long quotation, string? reason)
    {
        await using var app = c.Db.NewApp();
        return await new SalesQuotationReleaseService(app, new OpenGate()).MarkLostAsync("DEV1", quotation, await VersionOf(c, quotation), reason, c.Actor);
    }

    private static async Task<CopyQuotationResult> CopyAsync(Ctx c, long quotation, Guid token, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        return await new SalesQuotationCopyService(app, new NumberSequenceService(app)).CopyAsync(new(company, quotation, token, c.Actor));
    }

    private static async Task<ConvertQuotationResult> ConvertAsync(Ctx c, long quotation, long version)
    {
        await using var app = c.Db.NewApp();
        return await new SalesQuotationConversionService(app, new NumberSequenceService(app)).ConvertAsync(new("DEV1", quotation, version, c.Db.OrderType, c.Actor));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Lost_quotation_cannot_be_converted_or_revised_and_keeps_its_history(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (q, v) = await ReleasedAsync(c, "SQ-L1");

        Assert.Equal(QuotationOutcome.Invalid, (await MarkLostAsync(c, q, "  ")).Outcome);
        Assert.Equal(QuotationOutcome.Done, (await MarkLostAsync(c, q, "Wybrano tańszą ofertę konkurencji")).Outcome);

        await using (var read = db.NewApp())
        {
            var quotation = await read.SalesQuotationTables.AsNoTracking().Include(x => x.SalesQuotationStatusNavigation).SingleAsync(x => x.RecId == q);
            Assert.Equal(QuotationStatusCodes.Lost, quotation.SalesQuotationStatusNavigation.StatusCode);
            var log = await read.SalesQuotationStatusChanges.AsNoTracking().Where(x => x.QuotationRecId == q).OrderBy(x => x.RecId).LastAsync();
            Assert.Equal(("MarkLost", 1, quotation.SalesQuotationStatus, "Wybrano tańszą ofertę konkurencji"), (log.Action, log.VersionNo, log.ToStatus, log.Reason));
        }

        // Utracona oferta: bez konwersji, bez nowej wersji, bez powtórnej utraty.
        Assert.Equal(QuotationOutcome.Conflict, (await ConvertAsync(c, q, v)).Outcome);
        await using (var app = db.NewApp())
            Assert.Equal(QuotationOutcome.Conflict, (await new SalesQuotationReleaseService(app, new OpenGate()).NewRevisionAsync("DEV1", q, await VersionOf(c, q), null, c.Actor)).Outcome);
        Assert.Equal(QuotationOutcome.Conflict, (await MarkLostAsync(c, q, "znowu")).Outcome);

        // Szkic i oferta z zamówieniem nie mogą zostać oznaczone jako utracone.
        var draft = await db.AddQuotationAsync("DEV1", "SQ-L2", c.F.Cust1, null);
        await db.MakeEditableAsync(draft);
        Assert.Equal(QuotationOutcome.Conflict, (await MarkLostAsync(c, draft, "brak")).Outcome);
        var (won, wonVersion) = await ReleasedAsync(c, "SQ-L3");
        Assert.Equal(QuotationOutcome.Done, (await ConvertAsync(c, won, wonVersion)).Outcome);
        Assert.Equal(QuotationOutcome.Conflict, (await MarkLostAsync(c, won, "brak")).Outcome);

        await using var verify = db.NewApp();
        Assert.Equal(0, await verify.SalesOrders.CountAsync(o => o.SourceQuotationRecId == q));
        Assert.Equal(1, await verify.SalesQuotationVersions.CountAsync(x => x.QuotationRecId == q));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Copy_creates_a_new_draft_from_the_last_version_and_leaves_the_source_untouched(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (lost, lostVersion) = await ReleasedAsync(c, "SQ-C1");
        Assert.Equal(QuotationOutcome.Done, (await MarkLostAsync(c, lost, "Termin realizacji")).Outcome);

        // Treść wydanej wersji różni się od bieżącej kartoteki: kopia bierze migawkę, nie kartotekę.
        await using (var app = db.NewApp())
        {
            foreach (var i in await app.InventTables.ToListAsync()) i.ItemName = "Zmieniona nazwa";
            await app.SaveChangesAsync();
        }
        var sourceBefore = await VersionOf(c, lost);
        var token = Guid.NewGuid();
        var copy = await CopyAsync(c, lost, token);
        Assert.Equal(QuotationOutcome.Done, copy.Outcome);
        var again = await CopyAsync(c, lost, token);
        Assert.Equal((QuotationOutcome.Repeated, copy.QuotationRecId), (again.Outcome, again.QuotationRecId));

        await using (var read = db.NewApp())
        {
            var created = await read.SalesQuotationTables.AsNoTracking().Include(x => x.SalesQuotationStatusNavigation).Include(x => x.SalesQuotationLines)
                .SingleAsync(x => x.RecId == copy.QuotationRecId);
            var version = await read.SalesQuotationVersions.AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.RecId == lostVersion);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            Assert.Equal(("SQ-001", QuotationStatusCodes.Draft, lost, c.F.Cust1, version.CurrencyRecId),
                (created.QuotationId, created.SalesQuotationStatusNavigation.StatusCode, created.CopiedFromQuotationRecId!.Value, created.CustId, created.CurrencyCode));
            Assert.Equal(today, DateOnly.FromDateTime(created.QuotationDate));
            Assert.Equal(today.AddDays(version.ValidUntilDate.DayNumber - version.QuotationDate.DayNumber), DateOnly.FromDateTime(created.ValidUntilDate));
            Assert.Equal(version.Lines.OrderBy(l => l.LineNum).Select(l => (l.LineNum, l.ItemId, l.UnitId, l.Description, l.Qty, l.SalesPrice, l.LineAmount)),
                created.SalesQuotationLines.OrderBy(l => l.LineNum).Select(l => (l.LineNum, l.ItemId, l.UnitId, l.Description, l.SalesQty, l.SalesPrice, l.LineAmount)));
            Assert.Empty(await read.SalesQuotationVersions.Where(x => x.QuotationRecId == created.RecId).ToListAsync());

            // Źródło bez zmian: stan, wersje, dziennik i token współbieżności.
            var source = await read.SalesQuotationTables.AsNoTracking().Include(x => x.SalesQuotationStatusNavigation).SingleAsync(x => x.RecId == lost);
            Assert.Equal((QuotationStatusCodes.Lost, sourceBefore), (source.SalesQuotationStatusNavigation.StatusCode, source.Version));
            Assert.Equal(1, await read.SalesQuotationVersions.CountAsync(x => x.QuotationRecId == lost));
        }

        // Kopia przechodzi pełną ścieżkę: wydanie i jedno zamówienie, niezależnie od utraconego źródła.
        await using (var app = db.NewApp())
        {
            var released = await new SalesQuotationReleaseService(app, new OpenGate()).ReleaseAsync(
                new("DEV1", copy.QuotationRecId!.Value, await VersionOf(c, copy.QuotationRecId!.Value), Guid.NewGuid(), c.Actor));
            Assert.Equal(QuotationOutcome.Done, released.Outcome);
            Assert.Equal(QuotationOutcome.Done, (await ConvertAsync(c, copy.QuotationRecId!.Value, released.VersionRecId!.Value)).Outcome);
        }
        // Potwierdzoną (POT) też można skopiować; to nowa oferta, nie druga konwersja źródła.
        var fromConfirmed = await CopyAsync(c, copy.QuotationRecId!.Value, Guid.NewGuid());
        Assert.Equal(QuotationOutcome.Done, fromConfirmed.Outcome);
        Assert.NotEqual(copy.QuotationRecId, fromConfirmed.QuotationRecId);
    }

    /// <summary>Tuż przed blokadą oferty w kopii (po zajęciu tokenu) uruchamia jednorazowo działanie innej sesji.</summary>
    private sealed class BeforeQuotationLock(Func<Task> competitor) : Microsoft.EntityFrameworkCore.Diagnostics.DbCommandInterceptor
    {
        private bool _done;

        public override async ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int>> NonQueryExecutingAsync(
            System.Data.Common.DbCommand command, Microsoft.EntityFrameworkCore.Diagnostics.CommandEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_done && command.CommandText.Contains("FOR UPDATE") && command.CommandText.Contains("SalesQuotationTable"))
            {
                _done = true;
                await competitor();
            }
            return result;
        }
    }

    private static async Task<CopyQuotationResult> CopyWithAsync(Ctx c, long quotation, Guid token, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor interceptor)
    {
        await using var app = c.Db.NewApp(interceptor: interceptor);
        return await new SalesQuotationCopyService(app, new NumberSequenceService(app)).CopyAsync(new("DEV1", quotation, token, c.Actor));
    }

    private static async Task ReopenAsync(Ctx c, long quotation, string? notes = null)
    {
        await using var app = c.Db.NewApp();
        Assert.Equal(QuotationOutcome.Done, (await new SalesQuotationReleaseService(app, new OpenGate()).NewRevisionAsync("DEV1", quotation, await VersionOf(c, quotation), "zmiana", c.Actor)).Outcome);
        if (notes == null) return;
        await using var edit = c.Db.NewApp();
        (await edit.SalesQuotationTables.SingleAsync(q => q.RecId == quotation)).Notes = notes;
        await edit.SaveChangesAsync();
    }

    private static async Task<long> ReleaseAgainAsync(Ctx c, long quotation)
    {
        await using var app = c.Db.NewApp();
        var result = await new SalesQuotationReleaseService(app, new OpenGate()).ReleaseAsync(new("DEV1", quotation, await VersionOf(c, quotation), Guid.NewGuid(), c.Actor));
        Assert.Equal(QuotationOutcome.Done, result.Outcome);
        return result.VersionRecId!.Value;
    }

    private static async Task<(int Quotations, int NextNumber)> CopiesAsync(Ctx c)
    {
        await using var read = c.Db.NewApp();
        return (await read.SalesQuotationTables.CountAsync(q => q.CopiedFromQuotationRecId != null),
            (await read.NumberSequences.AsNoTracking().SingleAsync(n => n.DataAreaId == "DEV1" && n.Code == "SQ")).NextNumber);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Copy_reads_the_source_state_and_last_version_under_the_quotation_lock(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);

        // 1. Między odczytem przed transakcją a blokadą inna sesja otwiera nową wersję: źródło jest szkicem, kopia odrzucona
        //    bez nowej oferty i bez zużycia numeru.
        var (q1, _) = await ReleasedAsync(c, "SQ-L1");
        var token = Guid.NewGuid();
        var reopened = await CopyWithAsync(c, q1, token, new BeforeQuotationLock(() => ReopenAsync(c, q1, "wersja 2")));
        Assert.Equal(QuotationOutcome.Conflict, reopened.Outcome);
        Assert.Contains(reopened.Errors, e => e.Contains("Szkic"));
        Assert.Equal((0, 1), await CopiesAsync(c));

        // Odrzucona próba nie zajmuje tokenu: po wydaniu wersji 2 ponowienie z tym samym tokenem tworzy kopię wersji 2,
        // a kolejne ponowienie zwraca tę samą kopię.
        var q1v2 = await ReleaseAgainAsync(c, q1);
        var retried = await CopyAsync(c, q1, token);
        Assert.Equal(QuotationOutcome.Done, retried.Outcome);
        Assert.Equal((QuotationOutcome.Repeated, retried.QuotationRecId), ((await CopyAsync(c, q1, token)).Outcome, (await CopyAsync(c, q1, token)).QuotationRecId));
        await using (var read = db.NewApp())
        {
            Assert.Equal("wersja 2", (await read.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == retried.QuotationRecId)).Notes);
            Assert.Equal(2, (await read.SalesQuotationVersions.AsNoTracking().SingleAsync(v => v.RecId == q1v2)).VersionNo);
        }
        Assert.Equal((1, 2), await CopiesAsync(c));

        // 2. Przed blokadą inna sesja otwiera i wydaje wersję 2: kopia powstaje z ostatniej wydanej wersji w chwili wykonania
        //    (wersja 2), nie z wersji 1 widzianej przed transakcją.
        var (q2, _) = await ReleasedAsync(c, "SQ-L2");
        var newer = await CopyWithAsync(c, q2, Guid.NewGuid(), new BeforeQuotationLock(async () =>
        {
            await ReopenAsync(c, q2, "wersja 2 L2");
            await ReleaseAgainAsync(c, q2);
        }));
        Assert.Equal(QuotationOutcome.Done, newer.Outcome);
        await using (var read = db.NewApp())
            Assert.Equal("wersja 2 L2", (await read.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == newer.QuotationRecId)).Notes);

        // 3. Inna sesja trzyma blokadę oferty i otwiera ją do zmiany: kopia czeka na blokadę, po zatwierdzeniu widzi szkic.
        var (q3, _) = await ReleasedAsync(c, "SQ-L3");
        long draftStatus;
        await using (var read = db.NewApp())
            draftStatus = await read.SalesQuotationStatuses.Where(s => s.StatusCode == QuotationStatusCodes.Draft).Select(s => s.RecId).SingleAsync();
        await using (var other = new Npgsql.NpgsqlConnection(db.ConnectionString))
        {
            await other.OpenAsync();
            await using var tx = await other.BeginTransactionAsync();
            await new Npgsql.NpgsqlCommand($"""SELECT 1 FROM erp."SalesQuotationTable" WHERE "RecId" = {q3} FOR UPDATE""", other, tx).ExecuteNonQueryAsync();
            var pending = CopyAsync(c, q3, Guid.NewGuid());
            await Task.Delay(700);
            Assert.False(pending.IsCompleted, "Kopia nie czekała na blokadę oferty.");
            await new Npgsql.NpgsqlCommand($"""UPDATE erp."SalesQuotationTable" SET "SalesQuotationStatus" = {draftStatus} WHERE "RecId" = {q3}""", other, tx).ExecuteNonQueryAsync();
            await tx.CommitAsync();
            Assert.Equal(QuotationOutcome.Conflict, (await pending).Outcome);
        }
        Assert.Equal((2, 3), await CopiesAsync(c));

        // Równoległe ponowienia jednego tokenu nadal dają jedną kopię.
        var (q4, _) = await ReleasedAsync(c, "SQ-L4");
        var shared = Guid.NewGuid();
        var parallel = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CopyAsync(c, q4, shared)));
        Assert.All(parallel, r => Assert.True(r.Success, string.Join(" ", r.Errors)));
        Assert.Single(parallel, r => r.Outcome == QuotationOutcome.Done);
        Assert.Single(parallel.Select(r => r.QuotationRecId).Distinct());
        Assert.Equal((3, 4), await CopiesAsync(c));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Copy_is_refused_for_drafts_other_companies_and_retired_customers(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var draft = await db.AddQuotationAsync("DEV1", "SQ-D", c.F.Cust1, null);
        await db.MakeEditableAsync(draft);
        Assert.Equal(QuotationOutcome.Conflict, (await CopyAsync(c, draft, Guid.NewGuid())).Outcome);
        Assert.Equal(QuotationOutcome.Invalid, (await CopyAsync(c, draft, Guid.Empty)).Outcome);

        var (q, _) = await ReleasedAsync(c, "SQ-R");
        Assert.Equal(QuotationOutcome.NotFound, (await CopyAsync(c, q, Guid.NewGuid(), "DEV2")).Outcome);
        await using (var app = db.NewApp())
        {
            (await app.CustTables.SingleAsync(x => x.RecId == c.F.Cust1)).IsActive = false;
            await app.SaveChangesAsync();
        }
        var retired = await CopyAsync(c, q, Guid.NewGuid());
        Assert.Equal(QuotationOutcome.Invalid, retired.Outcome);
        Assert.Contains(retired.Errors, e => e.Contains("wycofany"));

        await using var read = db.NewApp();
        Assert.Equal(0, await read.SalesQuotationTables.CountAsync(x => x.CopiedFromQuotationRecId != null));
        Assert.Equal(1, (await read.NumberSequences.AsNoTracking().SingleAsync(n => n.DataAreaId == "DEV1" && n.Code == "SQ")).NextNumber);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_mark_lost_requires_the_right_and_copy_links_both_cards(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (q, _) = await ReleasedAsync(c, "SQ-HTTP");
        string email;
        await using (var read = db.NewApp())
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == c.Employee)).Email!;
        var user = email.Split('@')[0];

        using var factory = new AppFactory(configure: s =>
        {
            PostgreSqlQuotationHeaderTests.UseNpgsql<AuthDbContext>(s, db.ConnectionString, "auth");
            PostgreSqlQuotationHeaderTests.UseNpgsql<AppDbContext>(s, db.ConnectionString, "erp");
        });
        var account = await factory.SeedUserAsync(user, Pwd, "Sprzedaż");
        long dev1;
        await using (var read = db.NewApp())
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(x => x.DataAreaId == "DEV1")).RecId;
        await factory.SetMembershipAsync(account, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, user, Pwd)).StatusCode);

        static Dictionary<string, string> Form(string html, string action)
        {
            var form = Regex.Match(html, $"<form[^>]*action=\"/SalesQuotationTables/{action}/[^\"]*\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
            Assert.True(form.Success, $"Brak formularza {action}.");
            var fields = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(form.Groups[1].Value, "<input[^>]*>"))
            {
                var name = Regex.Match(m.Value, "name=\"([^\"]+)\"");
                var value = Regex.Match(m.Value, "value=\"([^\"]*)\"");
                if (name.Success) fields[name.Groups[1].Value] = value.Success ? WebUtility.HtmlDecode(value.Groups[1].Value) : "";
            }
            return fields;
        }

        var html = await client.GetStringAsync($"/SalesQuotationTables/Details/{q}?company=DEV1");
        var lost = Form(html, "MarkLost");
        lost["reason"] = "Klient zrezygnował";
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/SalesQuotationTables/MarkLost/{q}?company=DEV1", new FormUrlEncodedContent(lost))).StatusCode);
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesQuotationRelease, "adm", null));
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync($"/SalesQuotationTables/MarkLost/{q}?company=DEV1", new FormUrlEncodedContent(lost))).StatusCode);

        html = await client.GetStringAsync($"/SalesQuotationTables/Details/{q}?company=DEV1");
        Assert.Contains("quotationLost", html);
        Assert.DoesNotContain("/SalesQuotationTables/Convert/", html);
        Assert.DoesNotContain("/SalesQuotationTables/NewRevision/", html);
        var copyForm = Form(html, "CopyToNew");
        var copied = await client.PostAsync($"/SalesQuotationTables/CopyToNew/{q}?company=DEV1", new FormUrlEncodedContent(copyForm));
        Assert.Equal(HttpStatusCode.Redirect, copied.StatusCode);
        var location = copied.Headers.Location!.ToString();
        var retry = await client.PostAsync($"/SalesQuotationTables/CopyToNew/{q}?company=DEV1", new FormUrlEncodedContent(copyForm));
        Assert.Equal(location, retry.Headers.Location!.ToString());

        var copyPage = WebUtility.HtmlDecode(await client.GetStringAsync(location + (location.Contains('?') ? "&" : "?") + "company=DEV1"));
        Assert.Contains("quotationCopiedFrom", copyPage);
        Assert.Contains("SQ-HTTP", copyPage);
        var sourcePage = WebUtility.HtmlDecode(await client.GetStringAsync($"/SalesQuotationTables/Details/{q}?company=DEV1"));
        Assert.Contains("quotationCopiedTo", sourcePage);
        Assert.Contains("SQ-001", sourcePage);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Copy_keeps_the_amount_discount_of_the_last_version(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var id = await c.Db.AddQuotationAsync("DEV1", "SQ-CDA", c.F.Cust1, null);
        await c.Db.MakeEditableAsync(id);
        await c.Db.AddLineAsync("DEV1", id, 1);
        await using (var app = db.NewApp())
        {
            var l = await app.SalesQuotationLines.SingleAsync(x => x.QuotationId == id);
            (l.SalesQty, l.SalesPrice, l.LineDiscountPercent, l.LineDiscountAmount, l.LineAmount) = (10m, 100m, 10m, 50m, 850m);
            await app.SaveChangesAsync();
        }
        await using (var app = db.NewApp())
            Assert.Equal(QuotationOutcome.Done, (await new SalesQuotationReleaseService(app, new OpenGate())
                .ReleaseAsync(new("DEV1", id, await VersionOf(c, id), Guid.NewGuid(), c.Actor))).Outcome);

        var copy = await CopyAsync(c, id, Guid.NewGuid());
        Assert.Equal(QuotationOutcome.Done, copy.Outcome);
        await using var read = db.NewApp();
        var line = await read.SalesQuotationLines.AsNoTracking().SingleAsync(l => l.QuotationId == copy.QuotationRecId);
        Assert.Equal((10m, 50m, 850m), (line.LineDiscountPercent, line.LineDiscountAmount, line.LineAmount));
    }
}
