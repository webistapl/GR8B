using System.Net;
using System.Text.RegularExpressions;
using Gr8B.Controllers;
using Gr8B.Data;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>TSK-019 na PostgreSQL: roboczy nagłówek oferty z numerem i statusem po stronie serwera, bez nawigacji EF w formularzu.</summary>
public class PostgreSqlQuotationHeaderTests
{
    internal static async Task SeedSequencesAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var app = db.NewApp();
        foreach (var company in new[] { "DEV1", "DEV2" })
            app.NumberSequences.Add(new NumberSequence { DataAreaId = company, Code = "SQ", Format = "SQ-{###}", NextNumber = 1, ResetAnnually = false, LastReset = DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow });
        await app.SaveChangesAsync();
    }

    internal static async Task SetDefaultDraftAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var app = db.NewApp();
        // ROB pochodzi z migracji QuotationDraftStatus; fixture przełącza na niego swoje oferty.
        var status = await app.SalesQuotationStatuses.SingleAsync(s => s.StatusCode == SalesQuotationLinesController.EditableStatusCode);
        status.IsDefault = true;
        status.IsActive = true;
        await app.SaveChangesAsync();
        db.UseQuotationStatus(status.RecId);
    }

    /// <summary>Słownik bez domyślnego stanu ROB: tworzenie oferty ma zakończyć się kontrolowanym komunikatem.</summary>
    internal static async Task ClearDefaultDraftAsync(PostgreSqlCompanyKeysTests.TemporaryDb db)
    {
        await using var app = db.NewApp();
        var status = await app.SalesQuotationStatuses.SingleAsync(s => s.StatusCode == SalesQuotationLinesController.EditableStatusCode);
        status.IsDefault = false;
        await app.SaveChangesAsync();
    }

    internal static void UseNpgsql<TContext>(IServiceCollection services, string connection, string schema) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                     && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                     && d.ServiceType.GenericTypeArguments[0] == typeof(TContext)).ToList())
            services.Remove(d);
        services.AddDbContext<TContext>(o => o.UseNpgsql(connection, p => p.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    }

    internal static QuotationFormVM Input(long cust, long currency, string? notes = null) => new()
    {
        CreateToken = Guid.NewGuid(), QuotationDate = DateTime.UtcNow.Date, ValidUntilDate = DateTime.UtcNow.Date.AddDays(14), CustId = cust, CurrencyCode = currency, Notes = notes
    };

    /// <summary>Token operacji utworzenia z ukrytego pola formularza (US-007).</summary>
    internal static string CreateToken(string html)
    {
        var m = Regex.Match(html, "name=\"CreateToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"CreateToken\"");
        Assert.True(m.Success, "Brak tokenu operacji utworzenia w formularzu.");
        var value = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
        Assert.NotEqual(Guid.Empty, Guid.Parse(value));
        return value;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Create_numbers_per_company_sets_draft_status_and_validates_the_header(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        await SeedSequencesAsync(db);
        await SetDefaultDraftAsync(db);
        var employee = await db.AddEmployeeAsync();
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var scope = user.BeginScope(new Actor("editor-account", "editor"), employee);

        SalesQuotationTablesController In(AppDbContext app, string company) =>
            new(app, user, new NumberSequenceService(app), new PostgreSqlCompanyKeysTests.EmptyDropdowns(), new FixedCompanyContext(company));

        // Zapis bez numeru od użytkownika; numer i status nadaje serwer, a spółki numerują niezależnie.
        await using (var app = db.NewApp(user))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Create(Input(f.Cust1, db.Currency, "pierwsza")));
        await using (var app = db.NewApp(user))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV2").Create(Input(f.Cust2, db.Currency)));
        await using (var app = db.NewApp(user))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Create(Input(f.Cust1, db.Currency)));
        await using (var read = db.NewApp())
        {
            var all = await read.SalesQuotationTables.AsNoTracking().OrderBy(q => q.RecId).ToListAsync();
            Assert.Equal(new[] { "SQ-001", "SQ-001", "SQ-002" }, all.Select(q => q.QuotationId).ToArray());
            Assert.Equal(new[] { "DEV1", "DEV2", "DEV1" }, all.Select(q => q.DataAreaId).ToArray());
            Assert.All(all, q => Assert.Equal(db.QuotationStatus, q.SalesQuotationStatus));
            Assert.All(all, q => Assert.Equal(employee, q.CreatedBy));
            Assert.Null(all[0].SalesOrderId);
        }

        // Odmowa: klient innej spółki, data ważności przed datą oferty, brak waluty, brak dat.
        async Task<ViewResult> Refused(QuotationFormVM input, string company = "DEV1")
        {
            await using var app = db.NewApp(user);
            var controller = In(app, company);
            var view = Assert.IsType<ViewResult>(await controller.Create(input));
            Assert.False(controller.ModelState.IsValid);
            return view;
        }
        await Refused(Input(f.Cust2, db.Currency));
        var backwards = Input(f.Cust1, db.Currency); backwards.ValidUntilDate = backwards.QuotationDate!.Value.AddDays(-1);
        await Refused(backwards);
        await Refused(Input(f.Cust1, 0));
        var noDates = Input(f.Cust1, db.Currency); noDates.QuotationDate = null; noDates.ValidUntilDate = null;
        await Refused(noDates);
        await using (var read = db.NewApp())
            Assert.Equal(3, await read.SalesQuotationTables.CountAsync());

        // Edycja zachowuje numer, status i zamówienie; zmienia dane nagłówka z kontrolą wersji.
        SalesQuotationTable stored;
        await using (var read = db.NewApp())
            stored = await read.SalesQuotationTables.AsNoTracking().OrderBy(q => q.RecId).FirstAsync();
        var edit = PostgreSqlCompanyKeysTests.Form(stored);
        edit.Notes = "zmieniona";
        await using (var app = db.NewApp(user))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Edit(stored.RecId, edit));
        await using (var app = db.NewApp(user))
        {
            var controller = In(app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Edit(stored.RecId, edit)); // ta sama (już nieaktualna) wersja
            Assert.False(controller.ModelState.IsValid);
        }
        await using (var read = db.NewApp())
        {
            var after = await read.SalesQuotationTables.AsNoTracking().SingleAsync(q => q.RecId == stored.RecId);
            Assert.Equal("zmieniona", after.Notes);
            Assert.Equal("SQ-001", after.QuotationId);
            Assert.Equal(stored.SalesQuotationStatus, after.SalesQuotationStatus);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Header_form_submit_over_http_saves_without_number_and_ignores_forged_fields(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        await SeedSequencesAsync(db);
        var rep = await db.AddEmployeeAsync();
        string email;
        long dev1;
        await using (var read = db.NewApp())
        {
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == rep)).Email!;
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

        var page = await client.GetStringAsync("/SalesQuotationTables/Create?company=DEV1");
        Assert.DoesNotContain("name=\"QuotationId\"", page);
        Assert.DoesNotContain("name=\"SalesQuotationStatus\"", page);
        var fields = new Dictionary<string, string>
        {
            ["QuotationDate"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            ["ValidUntilDate"] = DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-dd"),
            ["CustId"] = f.Cust1.ToString(), ["CurrencyCode"] = db.Currency.ToString(), ["Notes"] = "z formularza",
            ["CreateToken"] = CreateToken(page),
            // sfałszowane pola procesu: poza wejściem, więc ignorowane
            ["QuotationId"] = "FORGED-1", ["SalesQuotationStatus"] = "999999", ["SalesOrderId"] = "1", ["CreatedBy"] = "999999",
            ["__RequestVerificationToken"] = FormToken(page)
        };
        await ClearDefaultDraftAsync(db);
        using var rejected = await client.PostAsync("/SalesQuotationTables/Create?company=DEV1", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.Contains("o kodzie ROB", await rejected.Content.ReadAsStringAsync());
        await using (var read = db.NewApp())
            Assert.False(await read.SalesQuotationTables.AnyAsync());
        await SetDefaultDraftAsync(db);

        var posted = await client.PostAsync("/SalesQuotationTables/Create?company=DEV1", new FormUrlEncodedContent(fields));
        var body = posted.StatusCode == HttpStatusCode.Redirect ? "" : WebUtility.HtmlDecode(await posted.Content.ReadAsStringAsync());
        Assert.True(posted.StatusCode == HttpStatusCode.Redirect, "Create nie przekierował: " + posted.StatusCode + " " + Regex.Replace(body, "<[^>]+>|\\s+", " ").Trim()[..Math.Min(body.Length, 500)]);

        long id;
        uint version;
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesQuotationTables.AsNoTracking().SingleAsync();
            id = saved.RecId; version = saved.Version;
            Assert.Equal("SQ-001", saved.QuotationId);
            Assert.Equal("DEV1", saved.DataAreaId);
            Assert.Equal(db.QuotationStatus, saved.SalesQuotationStatus);
            Assert.Null(saved.SalesOrderId);
            Assert.Equal(rep, saved.CreatedBy);
            Assert.Equal("z formularza", saved.Notes);
        }

        // Formularz edycji niesie wersję i nie ma pól procesu; poprawny POST zapisuje bez zmiany numeru i statusu.
        var edit = await client.GetStringAsync($"/SalesQuotationTables/Edit/{id}?company=DEV1");
        Assert.Contains($"value=\"{version}\"", edit);
        Assert.DoesNotContain("name=\"SalesQuotationStatus\"", edit);
        var editFields = new Dictionary<string, string>(fields)
        {
            ["RecId"] = id.ToString(), ["Version"] = version.ToString(), ["Notes"] = "po edycji", ["__RequestVerificationToken"] = FormToken(edit)
        };
        var edited = await client.PostAsync($"/SalesQuotationTables/Edit/{id}?company=DEV1", new FormUrlEncodedContent(editFields));
        Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
        await using (var read = db.NewApp())
        {
            var saved = await read.SalesQuotationTables.AsNoTracking().SingleAsync();
            Assert.Equal("po edycji", saved.Notes);
            Assert.Equal("SQ-001", saved.QuotationId);
            Assert.Equal(db.QuotationStatus, saved.SalesQuotationStatus);
        }

        await using (var other = db.NewApp())
        {
            var finalStatus = new SalesQuotationStatus { StatusId = 2, StatusCode = "END", StatusName = "Końcowa", IsActive = true };
            other.Add(finalStatus);
            await other.SaveChangesAsync();
            var saved = await other.SalesQuotationTables.SingleAsync();
            saved.SalesQuotationStatus = finalStatus.RecId;
            await other.SaveChangesAsync();
            editFields["Version"] = saved.Version.ToString();
        }

        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync($"/SalesQuotationTables/Edit/{id}?company=DEV1")).StatusCode);
        editFields["Notes"] = "Próba zmiany końcowej oferty";
        using var refusedEdit = await client.PostAsync($"/SalesQuotationTables/Edit/{id}?company=DEV1", new FormUrlEncodedContent(editFields));
        Assert.Equal(HttpStatusCode.Conflict, refusedEdit.StatusCode);
        await using (var read = db.NewApp())
            Assert.Equal("po edycji", (await read.SalesQuotationTables.AsNoTracking().SingleAsync()).Notes);
    }
}
