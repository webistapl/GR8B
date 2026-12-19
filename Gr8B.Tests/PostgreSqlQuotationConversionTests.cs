using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Security;
using Gr8B.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-023/024 / US-012: konwersja wydanej wersji oferty do jednego roboczego zamówienia.</summary>
public class PostgreSqlQuotationConversionTests
{
    private const string Pwd = "Tests-Passw0rd!";

    private sealed class OpenGate : IFinanceProfileGate
    {
        public Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default) => Task.FromResult<string?>(null);
    }

    private sealed class Ctx
    {
        public required PostgreSqlCompanyKeysTests.TemporaryDb Db { get; init; }
        public required PostgreSqlCompanyKeysTests.Fixtures F { get; init; }
        public long Employee { get; init; }
        public QuotationActor Actor => new(Employee, "editor");
    }

    private static async Task<Ctx> SetupAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        await db.EnsureOrderFixturesAsync();
        return new Ctx { Db = db, F = f, Employee = employee };
    }

    /// <summary>Wydana oferta z dwiema pozycjami 1 x 10; zwraca (oferta, wersja).</summary>
    private static async Task<(long Quotation, long Version)> ReleasedAsync(Ctx c, string number, string company = "DEV1")
    {
        var id = await c.Db.AddQuotationAsync(company, number, company == "DEV1" ? c.F.Cust1 : c.F.Cust2, null);
        await c.Db.MakeEditableAsync(id);
        await c.Db.AddLineAsync(company, id, 1);
        await c.Db.AddLineAsync(company, id, 2);
        return (id, await ReleaseAsync(c, id, company));
    }

    private static async Task<long> ReleaseAsync(Ctx c, long quotation, string company = "DEV1")
    {
        await using var app = c.Db.NewApp();
        var version = (await app.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == quotation)).Version;
        var result = await new SalesQuotationReleaseService(app, new OpenGate()).ReleaseAsync(new(company, quotation, version, Guid.NewGuid(), c.Actor));
        Assert.Equal(QuotationOutcome.Done, result.Outcome);
        return result.VersionRecId!.Value;
    }

    private static async Task<ConvertQuotationResult> ConvertAsync(Ctx c, long quotation, long version, string company = "DEV1", long? orderType = null, DateOnly? today = null)
    {
        await using var app = c.Db.NewApp();
        var service = new SalesQuotationConversionService(app, new NumberSequenceService(app), today == null ? null : () => today.Value);
        return await service.ConvertAsync(new(company, quotation, version, orderType ?? c.Db.OrderType, c.Actor));
    }

    private static async Task<int> OrdersAsync(Ctx c)
    {
        await using var app = c.Db.NewApp();
        return await app.SalesOrders.CountAsync();
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Conversion_creates_one_draft_order_from_the_version_snapshot(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (q, v) = await ReleasedAsync(c, "SQ-C1");

        // Kartoteka zmienia się po wydaniu: zamówienie bierze dane z migawki, nie z kartoteki.
        await using (var app = db.NewApp())
        {
            foreach (var i in await app.InventTables.ToListAsync()) i.ItemName = "Zmieniona nazwa";
            await app.SaveChangesAsync();
        }

        var result = await ConvertAsync(c, q, v);
        Assert.Equal(QuotationOutcome.Done, result.Outcome);

        await using (var read = db.NewApp())
        {
            var order = await read.SalesOrders.AsNoTracking().Include(o => o.SalesOrderLines).SingleAsync();
            var version = await read.SalesQuotationVersions.AsNoTracking().Include(x => x.Lines).SingleAsync();
            Assert.Equal((order.RecId, "DEV1", c.F.Cust1, version.CurrencyRecId), (result.OrderRecId!.Value, order.DataAreaId, order.CustId!.Value, order.CurrencyCode!.Value));
            Assert.Equal((q, v, db.OrderStatus, db.OrderType, 20m), (order.SourceQuotationRecId!.Value, order.SourceQuotationVersionRecId!.Value, order.SalesOrderStatus, order.OrderTypeId, order.TotalAmount!.Value));
            Assert.Equal("SO-001", order.SalesOrderId);
            Assert.Null(order.ProjId);
            var lines = order.SalesOrderLines.OrderBy(l => l.LineNumber).ToList();
            Assert.Equal(version.Lines.OrderBy(l => l.LineNum).Select(l => (l.LineNum, l.ItemId, l.UnitId, l.Qty, l.SalesPrice, l.LineAmount, (long?)l.RecId, (long?)l.QuotationLineRecId)),
                lines.Select(l => (l.LineNumber, l.ItemId, l.UnitId!.Value, l.Qty, l.SalesPrice, l.TotalLineAmount!.Value, l.SourceQuotationVersionLineRecId, l.QuotationLineId)));
            var quotation = await read.SalesQuotationTables.AsNoTracking().Include(x => x.SalesQuotationStatusNavigation).SingleAsync(x => x.RecId == q);
            Assert.Equal((order.RecId, QuotationStatusCodes.Confirmed), (quotation.SalesOrderId!.Value, quotation.SalesQuotationStatusNavigation.StatusCode));
            var log = await read.SalesQuotationStatusChanges.AsNoTracking().OrderBy(x => x.RecId).LastAsync();
            Assert.Equal(("Convert", 1, quotation.SalesQuotationStatus, "Zamówienie SO-001", "editor"), (log.Action, log.VersionNo, log.ToStatus, log.Reason, log.ActorAccount));
        }

        // Ponowienie po utracie odpowiedzi: ten sam wynik, bez drugiego zamówienia i bez zużycia numeru.
        var again = await ConvertAsync(c, q, v);
        Assert.Equal((QuotationOutcome.Repeated, result.OrderRecId), (again.Outcome, again.OrderRecId));
        Assert.Equal(1, await OrdersAsync(c));

        // Po konwersji nie można otworzyć nowej wersji, więc ominięcie reguły jednego zamówienia przez rewizję jest zablokowane.
        await using (var app = db.NewApp())
        {
            var version = (await app.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == q)).Version;
            Assert.Equal(QuotationOutcome.Conflict, (await new SalesQuotationReleaseService(app, new OpenGate()).NewRevisionAsync("DEV1", q, version, null, c.Actor)).Outcome);
        }
        // Baza również odrzuca drugie zamówienie tej samej oferty.
        await using (var app = db.NewApp())
        {
            app.SalesOrders.Add(new SalesOrder
            {
                DataAreaId = "DEV1", SalesOrderId = "SO-X", CustId = c.F.Cust1, SalesOrderStatus = db.OrderStatus, OrderTypeId = db.OrderType,
                SalesRepId = c.Employee, CreatedDate = DateTime.UtcNow, SourceQuotationRecId = q, SourceQuotationVersionRecId = v
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Refused_conversion_creates_no_order(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (q, v1) = await ReleasedAsync(c, "SQ-R1");
        var (foreign, foreignVersion) = await ReleasedAsync(c, "SQ-RF", "DEV2");

        // Nowa wersja w toku: oferta jest szkicem, więc konwersja wersji 1 jest odrzucona.
        await using (var app = db.NewApp())
        {
            var version = (await app.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == q)).Version;
            Assert.Equal(QuotationOutcome.Done, (await new SalesQuotationReleaseService(app, new OpenGate()).NewRevisionAsync("DEV1", q, version, null, c.Actor)).Outcome);
        }
        Assert.Equal(QuotationOutcome.Conflict, (await ConvertAsync(c, q, v1)).Outcome);
        var v2 = await ReleaseAsync(c, q);

        // Zastąpiona wersja, obca spółka, wersja innej oferty, minięta ważność, zły typ zamówienia.
        Assert.Equal(QuotationOutcome.Conflict, (await ConvertAsync(c, q, v1)).Outcome);
        Assert.Equal(QuotationOutcome.NotFound, (await ConvertAsync(c, foreign, foreignVersion, "DEV1")).Outcome);
        Assert.Equal(QuotationOutcome.NotFound, (await ConvertAsync(c, q, v2, "DEV2")).Outcome);
        Assert.Equal(QuotationOutcome.NotFound, (await ConvertAsync(c, q, foreignVersion)).Outcome);
        Assert.Equal(QuotationOutcome.Invalid, (await ConvertAsync(c, q, v2, today: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60)))).Outcome);
        Assert.Equal(QuotationOutcome.Invalid, (await ConvertAsync(c, q, v2, orderType: 999999)).Outcome);

        // Kwota wersji z więcej niż 2 miejscami nie jest po cichu zaokrąglana w zamówieniu (P06).
        var odd = await db.AddQuotationAsync("DEV1", "SQ-ODD", c.F.Cust1, null);
        await db.MakeEditableAsync(odd);
        var oddLine = await db.AddLineAsync("DEV1", odd, 1);
        await using (var app = db.NewApp())
        {
            var line = await app.SalesQuotationLines.SingleAsync(l => l.RecId == oddLine);
            (line.SalesPrice, line.LineAmount) = (10.005m, 10.005m);
            await app.SaveChangesAsync();
        }
        var oddVersion = await ReleaseAsync(c, odd);
        var rounding = await ConvertAsync(c, odd, oddVersion);
        Assert.Equal(QuotationOutcome.Invalid, rounding.Outcome);
        Assert.Contains(rounding.Errors, e => e.Contains("P06"));

        // Słownik bez aktywnego stanu POT: kontrolowana odmowa zamiast zgadywania RecId.
        await using (var app = db.NewApp())
        {
            (await app.SalesQuotationStatuses.SingleAsync(x => x.StatusCode == QuotationStatusCodes.Confirmed)).IsActive = false;
            await app.SaveChangesAsync();
        }
        var noStatus = await ConvertAsync(c, q, v2);
        Assert.Equal(QuotationOutcome.Invalid, noStatus.Outcome);
        Assert.Contains(noStatus.Errors, e => e.Contains("POT"));

        Assert.Equal(0, await OrdersAsync(c));
        await using var read = db.NewApp();
        Assert.All(await read.SalesQuotationTables.AsNoTracking().ToListAsync(), x => Assert.Null(x.SalesOrderId));
        Assert.DoesNotContain(await read.SalesQuotationStatusChanges.AsNoTracking().Select(x => x.Action).ToListAsync(), a => a == "Convert");
        Assert.Equal(1, (await read.NumberSequences.AsNoTracking().SingleAsync(n => n.DataAreaId == "DEV1" && n.Code == "SO")).NextNumber);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_conversions_and_a_failed_line_write_leave_one_complete_order(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);

        // Zapis pozycji odrzucony po zapisaniu nagłówka: brak częściowego zamówienia i powiązań, ponowienie kończy pełną konwersję.
        var (q, v) = await ReleasedAsync(c, "SQ-A");
        await using (var app = db.NewApp())
            await app.Database.ExecuteSqlRawAsync("ALTER TABLE erp.\"SalesOrderLine\" ADD CONSTRAINT \"CK_Test_FailLines\" CHECK (\"Qty\" < 0) NOT VALID");
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => ConvertAsync(c, q, v));
        Assert.Equal(0, await OrdersAsync(c));
        await using (var app = db.NewApp())
        {
            Assert.Equal(0, await app.SalesOrderLines.CountAsync());
            Assert.Null((await app.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == q)).SalesOrderId);
            await app.Database.ExecuteSqlRawAsync("ALTER TABLE erp.\"SalesOrderLine\" DROP CONSTRAINT \"CK_Test_FailLines\"");
        }
        Assert.Equal(QuotationOutcome.Done, (await ConvertAsync(c, q, v)).Outcome);

        // Cztery równoległe sesje konwertują tę samą wersję: PostgreSQL potwierdza jedno zamówienie, reszta dostaje ten sam wynik.
        var (p, pv) = await ReleasedAsync(c, "SQ-P");
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ConvertAsync(c, p, pv)));
        Assert.Single(results, r => r.Outcome == QuotationOutcome.Done);
        Assert.All(results, r => Assert.True(r.Success, string.Join(" ", r.Errors)));
        Assert.Single(results.Select(r => r.OrderRecId).Distinct());
        await using var read = db.NewApp();
        Assert.Equal(1, await read.SalesOrders.CountAsync(o => o.SourceQuotationRecId == p));
        Assert.Equal(2, await read.SalesOrderLines.CountAsync(l => l.SalesOrderId == results[0].OrderRecId));
    }

    /// <summary>Tuż przed blokadą oferty (po walidacji) uruchamia jednorazowo działanie innej sesji.</summary>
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

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Version_superseded_between_validation_and_lock_is_not_converted(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (q, v1) = await ReleasedAsync(c, "SQ-W");

        // Konwersja wersji 1 przeszła walidację (wersja 1 była najnowsza); zanim uzyska blokadę oferty, inna sesja otwiera
        // nową wersję i ją wydaje. Po blokadzie oferta znów jest wydana, ale wersja 1 jest zastąpiona: brak zamówienia.
        long v2 = 0;
        var interceptor = new BeforeQuotationLock(async () =>
        {
            await using (var other = db.NewApp())
            {
                var version = (await other.SalesQuotationTables.AsNoTracking().SingleAsync(x => x.RecId == q)).Version;
                Assert.Equal(QuotationOutcome.Done, (await new SalesQuotationReleaseService(other, new OpenGate()).NewRevisionAsync("DEV1", q, version, "zmiana", c.Actor)).Outcome);
            }
            v2 = await ReleaseAsync(c, q);
        });
        ConvertQuotationResult stale;
        await using (var app = db.NewApp(interceptor: interceptor))
            stale = await new SalesQuotationConversionService(app, new NumberSequenceService(app)).ConvertAsync(new("DEV1", q, v1, c.Db.OrderType, c.Actor));
        Assert.NotEqual(0, v2);
        Assert.Equal(QuotationOutcome.Conflict, stale.Outcome);
        Assert.Contains(stale.Errors, e => e.Contains("zastąpiona wersją 2"));
        Assert.Equal(0, await OrdersAsync(c));
        await using (var read = db.NewApp())
        {
            var header = await read.SalesQuotationTables.AsNoTracking().Include(x => x.SalesQuotationStatusNavigation).SingleAsync(x => x.RecId == q);
            Assert.Equal((QuotationStatusCodes.Released, (long?)null), (header.SalesQuotationStatusNavigation!.StatusCode, header.SalesOrderId));
            Assert.DoesNotContain(await read.SalesQuotationStatusChanges.AsNoTracking().Where(x => x.QuotationRecId == q).Select(x => x.Action).ToListAsync(), a => a == "Convert");
        }

        // Najnowsza wersja konwertuje się normalnie, a jej ponowienia (także równoległe) dają to samo zamówienie.
        var results = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => ConvertAsync(c, q, v2)));
        Assert.Single(results, r => r.Outcome == QuotationOutcome.Done);
        Assert.All(results, r => Assert.True(r.Success, string.Join(" ", r.Errors)));
        Assert.Single(results.Select(r => r.OrderRecId).Distinct());
        Assert.Equal(QuotationOutcome.Repeated, (await ConvertAsync(c, q, v2)).Outcome);
        Assert.Equal(QuotationOutcome.Conflict, (await ConvertAsync(c, q, v1)).Outcome);
        await using (var read = db.NewApp())
        {
            var order = await read.SalesOrders.AsNoTracking().SingleAsync(o => o.SourceQuotationRecId == q);
            Assert.Equal(v2, order.SourceQuotationVersionRecId);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Converted_order_passes_confirmation_with_a_new_project(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var (q, v) = await ReleasedAsync(c, "SQ-OK");
        var order = (await ConvertAsync(c, q, v)).OrderRecId!.Value;
        await using (var app = db.NewApp())
        {
            app.SalesOrderStatuses.Add(new SalesOrderStatus { StatusId = 2, StatusCode = OrderStatusCodes.Confirmed, StatusName = "Potwierdzone", IsActive = true });
            app.NumberSequences.Add(new NumberSequence { Code = "PRJ", DataAreaId = "DEV1", Format = "PRJ-{####}", NextNumber = 1, LastReset = DateTime.UtcNow, ResetAnnually = false, CreatedDateTime = DateTime.UtcNow });
            await app.SaveChangesAsync();
        }

        // Zamówienie z konwersji ma kwoty zgodne z regułą zamówienia, więc potwierdzenie (OP-02) przechodzi bez poprawek.
        await using (var app = db.NewApp())
        {
            var version = (await app.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == order)).Version;
            var priority = await app.ProjectPrioryties.Select(p => p.RecId).FirstAsync();
            var confirm = await new SalesOrderConfirmationService(app, new NumberSequenceService(app), new OpenGate()).ConfirmAsync(new ConfirmOrderCommand(
                "DEV1", order, version, Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), null, null,
                new ProjectDraft("Projekt z oferty", null, null, null, priority), c.Employee, "editor"));
            Assert.True(confirm.Success, string.Join(" ", confirm.Errors));
        }
        await using var read = db.NewApp();
        var confirmation = await read.SalesOrderConfirmations.AsNoTracking().Include(x => x.Lines).SingleAsync();
        Assert.Equal((20m, 2), (confirmation.TotalAmount, confirmation.Lines.Count));
        // Oferta zachowuje stan POT i odnośnik do zamówienia; wydana wersja nie zmienia się po potwierdzeniu.
        var quotation = await read.SalesQuotationTables.AsNoTracking().Include(x => x.SalesQuotationStatusNavigation).SingleAsync(x => x.RecId == q);
        Assert.Equal((QuotationStatusCodes.Confirmed, order), (quotation.SalesQuotationStatusNavigation.StatusCode, quotation.SalesOrderId!.Value));
        Assert.Equal(20m, (await read.SalesQuotationVersions.AsNoTracking().SingleAsync(x => x.RecId == v)).TotalAmount);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_conversion_requires_the_right_and_links_both_cards(string variable)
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

        var html = await client.GetStringAsync($"/SalesQuotationTables/Details/{q}?company=DEV1");
        var form = Regex.Match(html, "<form[^>]*action=\"/SalesQuotationTables/Convert/[^\"]*\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
        Assert.True(form.Success, "Brak formularza konwersji na karcie wydanej oferty.");
        var fields = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(form.Groups[1].Value, "<input[^>]*>"))
        {
            var name = Regex.Match(m.Value, "name=\"([^\"]+)\"");
            var value = Regex.Match(m.Value, "value=\"([^\"]*)\"");
            if (name.Success) fields[name.Groups[1].Value] = value.Success ? WebUtility.HtmlDecode(value.Groups[1].Value) : "";
        }
        fields["orderTypeId"] = db.OrderType.ToString();

        // Bez prawa SalesOrder.Maintain: odmowa, brak zamówienia.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/SalesQuotationTables/Convert/{q}?company=DEV1", new FormUrlEncodedContent(fields))).StatusCode);
        Assert.Equal(0, await OrdersAsync(c));
        using (var scope = factory.Services.CreateScope())
            Assert.Equal(RightChangeResult.Changed, await scope.ServiceProvider.GetRequiredService<IOperationRightService>()
                .GrantAsync(dev1, account, OperationRights.SalesOrderMaintain, "adm", null));

        var converted = await client.PostAsync($"/SalesQuotationTables/Convert/{q}?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, converted.StatusCode);
        var location = converted.Headers.Location!.ToString();
        Assert.Contains("/SalesOrders/Details/", location);
        var retry = await client.PostAsync($"/SalesQuotationTables/Convert/{q}?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal((HttpStatusCode.Redirect, location), (retry.StatusCode, retry.Headers.Location!.ToString()));
        Assert.Equal(1, await OrdersAsync(c));

        // Odnośniki w obie strony.
        var orderPage = WebUtility.HtmlDecode(await client.GetStringAsync(location + (location.Contains('?') ? "&" : "?") + "company=DEV1"));
        Assert.Contains("sourceQuotation", orderPage);
        Assert.Contains("SQ-HTTP", orderPage);
        var quotationPage = await client.GetStringAsync($"/SalesQuotationTables/Details/{q}?company=DEV1");
        Assert.Contains("quotationOrder", quotationPage);
        Assert.DoesNotContain("/SalesQuotationTables/Convert/", quotationPage);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Conversion_carries_the_amount_discount_of_the_version_to_the_order_line(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var c = await SetupAsync(db);
        var q = await c.Db.AddQuotationAsync("DEV1", "SQ-DA", c.F.Cust1, null);
        await c.Db.MakeEditableAsync(q);
        await c.Db.AddLineAsync("DEV1", q, 1);
        await using (var app = db.NewApp())
        {
            // 10 × 100, −10%, −50 = 850 (US-011), zapisane jak przez serwer.
            var l = await app.SalesQuotationLines.SingleAsync(x => x.QuotationId == q);
            (l.SalesQty, l.SalesPrice, l.LineDiscountPercent, l.LineDiscountAmount, l.LineAmount) = (10m, 100m, 10m, 50m, 850m);
            await app.SaveChangesAsync();
        }
        var version = await ReleaseAsync(c, q);

        var result = await ConvertAsync(c, q, version);
        Assert.Equal(QuotationOutcome.Done, result.Outcome);
        await using (var read = db.NewApp())
        {
            var line = await read.SalesOrderLines.AsNoTracking().SingleAsync(l => l.SalesOrderId == result.OrderRecId);
            Assert.Equal((10m, 50m, 850m), (line.DiscountPercentage, line.DiscountAmount, line.TotalLineAmount));
            Assert.Equal(850m, (await read.SalesOrders.AsNoTracking().SingleAsync(o => o.RecId == result.OrderRecId)).TotalAmount);
        }
    }
}
