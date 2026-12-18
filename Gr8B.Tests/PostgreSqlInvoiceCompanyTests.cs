using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using System.Net;
using System.Text.RegularExpressions;
using static Gr8B.Tests.HttpHelpers;

namespace Gr8B.Tests;

/// <summary>
/// TSK-011: faktury robocze należą do spółki. Na rzeczywistym PostgreSQL sprawdzamy złożone klucze (klient, projekt,
/// zamówienie, pozycja i nagłówek), numer unikalny w spółce oraz kontroler: odczyt i zapis tylko we własnej spółce,
/// referencje z obcej spółki odrzucone, pola serwerowe nieprzyjmowane z formularza i konflikt wersji.
/// </summary>
public class PostgreSqlInvoiceCompanyTests
{
    private sealed record World(PostgreSqlCompanyKeysTests.TemporaryDb Db, PostgreSqlCompanyKeysTests.Fixtures F, long Employee,
        long Order1, long Order2, UserContextService User);

    private static async Task<World> SetupAsync(string variable)
    {
        var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var proj2 = await db.AddProjectAsync("DEV2", "P-2", f.Cust2);
        var order1 = await db.AddOrderAsync("DEV1", "SO-1", f.Cust1, f.Proj1, employee);
        var order2 = await db.AddOrderAsync("DEV2", "SO-2", f.Cust2, proj2, employee);
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        return new World(db, f, employee, order1, order2, user);
    }

    private static async Task<long> AddInvoiceAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string company, string number,
        long cust, long employee, long? project = null, long? order = null)
    {
        await using var app = db.NewApp();
        var invoice = new SalesInvoiceTable
        {
            DataAreaId = company, InvoiceId = number, InvoiceDate = new DateOnly(2026, 12, 18), DueDate = new DateOnly(2027, 1, 18),
            CurrencyCode = db.Currency, CustId = cust, ProjectId = project, SalesOrderId = order, CreatedBy = employee
        };
        app.SalesInvoiceTables.Add(invoice);
        await app.SaveChangesAsync();
        return invoice.RecId;
    }

    private static async Task<string> ConstraintAsync(Func<Task> action)
    {
        var ex = await Assert.ThrowsAsync<DbUpdateException>(action);
        return ((PostgresException)ex.InnerException!).ConstraintName ?? ((PostgresException)ex.InnerException!).SqlState;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_foreign_references_duplicate_numbers_and_foreign_lines(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;

        var inv1 = await AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee, w.F.Proj1, w.Order1);

        // Klient, projekt i zamówienie z innej spółki: odrzuca baza (złożone FK).
        Assert.Equal("FK_SalesInvoiceTable_CustTable", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", w.F.Cust2, w.Employee)));
        Assert.Equal("FK_SalesInvoiceTable_ProjTable", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV2", "FV-2", w.F.Cust2, w.Employee, project: w.F.Proj1)));
        Assert.Equal("FK_SalesInvoiceTable_SalesOrder", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-2", w.F.Cust1, w.Employee, order: w.Order2)));
        Assert.Equal("FK_SalesInvoiceTable_Company", await ConstraintAsync(() => AddInvoiceAsync(db, "NOPE", "FV-2", w.F.Cust1, w.Employee)));

        // Numer jest unikalny w spółce, a ten sam numer w drugiej spółce jest dozwolony.
        Assert.Equal("UQ_SalesInvoiceTable_Company_InvoiceId", await ConstraintAsync(() => AddInvoiceAsync(db, "DEV1", "FV-1", w.F.Cust1, w.Employee)));
        var inv2 = await AddInvoiceAsync(db, "DEV2", "FV-1", w.F.Cust2, w.Employee);

        // Pozycja musi mieć spółkę nagłówka, a jej projekt - tę samą spółkę.
        long lineType, lineStatus, unit;
        await using (var seed = db.NewApp())
        {
            var t = new InvoiceLineType { TypeCode = "T", TypeName = "Towar", IsTaxable = true };
            var st = new InvoiceLineStatus { StatusCode = "OPEN", StatusName = "Open", IsActive = true, IsDefault = true, CreatedDateTime = DateTime.UtcNow };
            var u = new UnitTable { UnitId = "szt", UnitName = "sztuka", IsActive = true };
            seed.AddRange(t, st, u);
            await seed.SaveChangesAsync();
            (lineType, lineStatus, unit) = (t.RecId, st.RecId, u.RecId);
        }
        async Task AddLine(string company, long invoice, int no, long? project = null)
        {
            await using var app = db.NewApp();
            app.SalesInvoiceLines.Add(new SalesInvoiceLine
            {
                DataAreaId = company, InvoiceId = invoice, LineNumber = no, LineTypeId = lineType, LineStatusId = lineStatus, UnitId = unit,
                Description = "Pozycja", Quantity = 1, UnitPrice = 1, NetAmount = 1, GrossAmount = 1,
                CurrencyId = db.Currency, ProjectId = project, CreatedBy = w.Employee, CreatedDateTime = DateTime.UtcNow
            });
            await app.SaveChangesAsync();
        }
        await AddLine("DEV1", inv1, 1);
        await AddLine("DEV2", inv2, 1);
        Assert.Equal("FK_SalesInvoiceLine_SalesInvoice", await ConstraintAsync(() => AddLine("DEV1", inv2, 5)));
        Assert.Equal("FK_SalesInvoiceLine_SalesInvoice", await ConstraintAsync(() => AddLine("DEV2", inv1, 5)));
        Assert.Equal("FK_SalesInvoiceLine_Project", await ConstraintAsync(() => AddLine("DEV2", inv2, 2, w.F.Proj1)));
        await using var verify = db.NewApp();
        Assert.Equal(2, await verify.SalesInvoiceLines.CountAsync());
    }

    private static SalesInvoiceTablesController In(World w, AppDbContext app, string company)
        => new(app, new FixedCompanyContext(company), w.User);

    private static SalesInvoiceTable Form(World w, string number, long cust, long? project = null, long? order = null) => new()
    {
        InvoiceId = number, InvoiceDate = new DateOnly(2026, 12, 18), DueDate = new DateOnly(2027, 1, 18),
        CurrencyCode = w.Db.Currency, CustId = cust, ProjectId = project, SalesOrderId = order
    };

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Controller_works_only_inside_its_company_and_ignores_server_fields(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        var db = w.Db;
        using var scope = w.User.BeginScope(new Actor("acct", "tester"), w.Employee);

        var foreign = await AddInvoiceAsync(db, "DEV2", "FV-X", w.F.Cust2, w.Employee);

        // Odczyt cudzej faktury: 404 w każdej akcji; lista pokazuje tylko własne.
        await using (var app = db.NewApp())
        {
            var c = In(w, app, "DEV1");
            Assert.IsType<NotFoundResult>(await c.Details(foreign));
            Assert.IsType<NotFoundResult>(await c.Edit(foreign));
            Assert.IsType<NotFoundResult>(await c.Delete(foreign));
            Assert.IsType<NotFoundResult>(await c.Edit(foreign, 0, Form(w, "FV-Y", w.F.Cust1)));
            Assert.IsType<NotFoundResult>(await c.DeleteConfirmed(foreign, 0));
            var list = Assert.IsAssignableFrom<IEnumerable<SalesInvoiceTable>>(Assert.IsType<ViewResult>(await c.Index(null)).Model);
            Assert.Empty(list);
        }

        // Obce referencje w formularzu: błąd walidacji, brak zapisu.
        foreach (var bad in new[] { Form(w, "FV-1", w.F.Cust2), Form(w, "FV-1", w.F.Cust1, order: w.Order2) })
        {
            await using var app = db.NewApp();
            Assert.IsType<ViewResult>(await In(w, app, "DEV1").Create(bad));
        }
        await using (var app = db.NewApp())
            Assert.Equal(1, await app.SalesInvoiceTables.CountAsync());

        // Poprawny zapis: spółka, autor i data z serwera, mimo wartości podanych w formularzu.
        var spoofed = Form(w, "FV-1", w.F.Cust1, w.F.Proj1, w.Order1);
        spoofed.DataAreaId = "DEV2"; spoofed.IsPosted = true; spoofed.IsExported = true; spoofed.CreatedBy = 999999;
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Create(spoofed));
        SalesInvoiceTable saved;
        await using (var app = db.NewApp())
            saved = await app.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-1" && i.DataAreaId == "DEV1");
        Assert.Equal(w.Employee, saved.CreatedBy);
        Assert.NotEqual(true, saved.IsPosted);
        Assert.NotEqual(true, saved.IsExported);

        // Duplikat numeru w spółce jest odrzucony, ten sam numer w drugiej spółce przechodzi.
        await using (var app = db.NewApp())
            Assert.IsType<ViewResult>(await In(w, app, "DEV1").Create(Form(w, "FV-1", w.F.Cust1)));
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV2").Create(Form(w, "FV-1", w.F.Cust2)));

        // Wersja: nieaktualny token to konflikt bez zapisu, aktualny przechodzi, a usunięcie ze starym tokenem to 409.
        var form = Form(w, "FV-1", w.F.Cust1, w.F.Proj1, w.Order1);
        form.Notes = "zmiana A";
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").Edit(saved.RecId, saved.Version, form));
        var stale = Form(w, "FV-1", w.F.Cust1, w.F.Proj1, w.Order1);
        stale.Notes = "zmiana B (stara strona)";
        await using (var app = db.NewApp())
        {
            var controller = In(w, app, "DEV1");
            Assert.IsType<ViewResult>(await controller.Edit(saved.RecId, saved.Version, stale));
            Assert.Contains(controller.ModelState[string.Empty]!.Errors, e => e.ErrorMessage.Contains("zmieniona przez inną osobę"));
        }
        await using (var read = db.NewApp())
            Assert.Equal("zmiana A", (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == saved.RecId)).Notes);
        await using (var app = db.NewApp())
            Assert.IsType<ConflictObjectResult>(await In(w, app, "DEV1").DeleteConfirmed(saved.RecId, saved.Version));
        uint current;
        await using (var read = db.NewApp())
            current = (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == saved.RecId)).Version;
        await using (var app = db.NewApp())
            Assert.IsType<RedirectToActionResult>(await In(w, app, "DEV1").DeleteConfirmed(saved.RecId, current));
        await using (var read = db.NewApp())
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.RecId == saved.RecId));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Service_creates_the_invoice_in_the_company_of_the_order_and_refuses_a_foreign_order(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        await using (var seed = w.Db.NewApp())
            foreach (var company in new[] { "DEV1", "DEV2" })
                seed.NumberSequences.Add(new NumberSequence { DataAreaId = company, Code = SalesInvoiceService.NumberSequenceCode,
                    Format = "SI-{####}", NextNumber = 1, ResetAnnually = false, LastReset = DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow });
        await using (var seed = w.Db.NewApp()) await seed.SaveChangesAsync();

        async Task<ServiceResult<SalesInvoiceTable>> Create(long order, string company)
        {
            await using var app = w.Db.NewApp();
            return await new SalesInvoiceService(app, Microsoft.Extensions.Logging.Abstractions.NullLogger<SalesInvoiceService>.Instance, new NumberSequenceService(app))
                .CreateInvoiceFromSalesOrderAsync(order, w.Employee, company);
        }

        // Zamówienie spółki DEV2 nie jest dostępne ze spółki DEV1.
        Assert.False((await Create(w.Order2, "DEV1")).IsSuccess);
        await using (var read = w.Db.NewApp())
            Assert.Equal(0, await read.SalesInvoiceTables.CountAsync());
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

    /// <summary>Pole formularza wysyłanego na daną akcję (jak przeglądarka: tylko pola tego formularza).</summary>
    private static string FormField(string html, string action, string name)
    {
        var form = Regex.Match(html, $"<form[^>]*action=\"{Regex.Escape(action)}\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
        Assert.True(form.Success, $"Brak formularza {action}.");
        var m = Regex.Match(form.Groups[1].Value, $"name=\"{name}\"[^>]*value=\"([^\"]*)\"|value=\"([^\"]*)\"[^>]*name=\"{name}\"");
        Assert.True(m.Success, $"Formularz {action} nie ma pola {name}.");
        return WebUtility.HtmlDecode(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_create_edit_conflict_and_delete_keep_the_selected_company(string variable)
    {
        var w = await SetupAsync(variable);
        await using var _ = w.Db;
        string email;
        long dev1;
        await using (var read = w.Db.NewApp())
        {
            email = (await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == w.Employee)).Email!;
            dev1 = (await read.Companies.AsNoTracking().SingleAsync(c => c.DataAreaId == "DEV1")).RecId;
        }
        var userName = email.Split('@')[0]; // konto łączy się z pracownikiem po adresie e-mail
        using var factory = new AppFactory(configure: services =>
        {
            UseNpgsql<AuthDbContext>(services, w.Db.ConnectionString, "auth");
            UseNpgsql<AppDbContext>(services, w.Db.ConnectionString, "erp");
        });
        var accountId = await factory.SeedUserAsync(userName, "Tests-Passw0rd!", "Sprzedaż");
        await factory.SetMembershipAsync(accountId, dev1, true);
        var client = NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await LoginAsync(client, userName, "Tests-Passw0rd!")).StatusCode);
        var select = await client.GetStringAsync("/Company/Select");
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["company"] = "DEV1", ["returnUrl"] = "/", ["__RequestVerificationToken"] = FormToken(select) }))).StatusCode);

        var foreign = await AddInvoiceAsync(w.Db, "DEV2", "FV-X", w.F.Cust2, w.Employee);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/SalesInvoiceTables/Details/{foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/SalesInvoiceTables/Edit/{foreign}")).StatusCode);

        // Create: formularz bez spółki w danych, spółka z kontekstu (pole __Company), numer unikalny w spółce.
        var createPage = await client.GetStringAsync("/SalesInvoiceTables/Create");
        Dictionary<string, string> Body(string page, string action, string notes) => new()
        {
            ["InvoiceId"] = "FV-HTTP", ["InvoiceDate"] = "2026-12-18", ["DueDate"] = "2027-01-18", ["CurrencyCode"] = w.Db.Currency.ToString(),
            ["CustId"] = w.F.Cust1.ToString(), ["Notes"] = notes,
            ["__RequestVerificationToken"] = FormToken(page), ["__Company"] = FormField(page, action, "__Company")
        };
        var created = await client.PostAsync("/SalesInvoiceTables/Create", new FormUrlEncodedContent(Body(createPage, "/SalesInvoiceTables/Create", "start")));
        Assert.True(created.StatusCode == HttpStatusCode.Redirect, "Create: " + created.StatusCode + " " + string.Join(" | ", Regex.Matches(await created.Content.ReadAsStringAsync(), "(field-validation-error|validation-summary-errors|text-danger)[^>]*>(.*?)</(span|div|ul)>", RegexOptions.Singleline).Select(m => WebUtility.HtmlDecode(m.Groups[2].Value).Trim()).Where(t => t.Length > 0)));
        long id;
        uint version;
        await using (var read = w.Db.NewApp())
        {
            var saved = await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.InvoiceId == "FV-HTTP");
            Assert.Equal("DEV1", saved.DataAreaId);
            (id, version) = (saved.RecId, saved.Version);
        }

        // Edit: strona niesie wersję; zapis przechodzi, a ta sama (już nieaktualna) strona kończy się konfliktem bez zapisu.
        var editPage = await client.GetStringAsync($"/SalesInvoiceTables/Edit/{id}");
        Assert.Equal(version.ToString(), FormField(editPage, $"/SalesInvoiceTables/Edit/{id}", "Version"));
        Dictionary<string, string> Edit(string notes) { var b = Body(editPage, $"/SalesInvoiceTables/Edit/{id}", notes); b["Version"] = version.ToString(); b["RecId"] = id.ToString(); return b; }
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync($"/SalesInvoiceTables/Edit/{id}", new FormUrlEncodedContent(Edit("A")))).StatusCode);
        var stale = await client.PostAsync($"/SalesInvoiceTables/Edit/{id}", new FormUrlEncodedContent(Edit("B")));
        Assert.Equal(HttpStatusCode.OK, stale.StatusCode);
        Assert.Contains("zmieniona przez inną osobę", WebUtility.HtmlDecode(await stale.Content.ReadAsStringAsync()));
        await using (var read = w.Db.NewApp())
            Assert.Equal("A", (await read.SalesInvoiceTables.AsNoTracking().SingleAsync(i => i.RecId == id)).Notes);

        // Delete: strona potwierdzenia niesie wersję; usunięcie przechodzi.
        var deletePage = await client.GetStringAsync($"/SalesInvoiceTables/Delete/{id}");
        var deleteVersion = Regex.Match(deletePage, "name=\"version\"[^>]*value=\"(\\d+)\"");
        Assert.True(deleteVersion.Success, "Brak wersji w formularzu usunięcia.");
        var removed = await client.PostAsync($"/SalesInvoiceTables/Delete/{id}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["RecId"] = id.ToString(), ["version"] = deleteVersion.Groups[1].Value,
            ["__RequestVerificationToken"] = FormToken(deletePage), ["__Company"] = FormField(deletePage, $"/SalesInvoiceTables/Delete/{id}", "__Company")
        }));
        Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
        await using (var read = w.Db.NewApp())
        {
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.RecId == id));
            Assert.True(await read.SalesInvoiceTables.AnyAsync(i => i.RecId == foreign));
        }
    }
}
