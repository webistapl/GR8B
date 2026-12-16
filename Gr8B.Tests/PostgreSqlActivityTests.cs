using System.Globalization;
using System.Net;
using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>TSK-018 na PostgreSQL: aktywność powiązana z klientem, kontaktem i szansą tej samej spółki, cykl statusów i filtry.</summary>
public class PostgreSqlActivityTests
{
    private sealed record World(PostgreSqlCompanyKeysTests.TemporaryDb Db, PostgreSqlCompanyKeysTests.Fixtures F, long Employee,
        long Type, long Contact1, long Opportunity, UserContextService User);

    private static async Task<World> CreateWorldAsync(string variable)
    {
        var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        var stage = new CrmOpportunityStageTable { Name = "Kwalifikacja", Sequence = 1, IsDefault = true, IsActive = true };
        var type = new CrmActivityTypeTable { Name = "Spotkanie", IsActive = true };
        var opportunity = new CrmOpportunityTable
        {
            DataAreaId = "DEV1", Title = "Szansa bez projektu", CustId = f.Cust1, ResponsibleId = employee,
            Outcome = OpportunityOutcome.Open, CreatedDateTime = DateTime.UtcNow
        };
        await using (var app = db.NewApp())
        {
            app.AddRange(stage, type);
            await app.SaveChangesAsync();
            opportunity.StageId = stage.RecId;
            app.Add(opportunity);
            await app.SaveChangesAsync();
        }
        var contact = await db.AddContactAsync("DEV1", f.Cust1, "Kowalski");
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        return new World(db, f, employee, type.RecId, contact, opportunity.RecId, user);
    }

    private static ActivityInput Input(World w, string subject = "Spotkanie", long? contact = null, long? opportunity = null, long? cust = null) => new()
    {
        Subject = subject, CustId = cust ?? w.F.Cust1, ContactPersonRecId = contact, OpportunityId = opportunity, ActivityTypeId = w.Type,
        ActivityDate = DateTime.UtcNow.Date.AddDays(3), OwnerId = w.Employee
    };

    private static CrmActivityService Service(World w, AppDbContext app, string company = "DEV1")
        => new(app, new FixedCompanyContext(company), w.User);

    private static async Task<(long Id, uint Version)> CreateAsync(World w, ActivityInput input)
    {
        await using var app = w.Db.NewApp(w.User);
        var result = await Service(w, app).CreateAsync(input);
        Assert.True(result.Succeeded, string.Join(";", result.Errors.Values));
        await using var read = w.Db.NewApp();
        return (result.RecId, (await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == result.RecId)).Version);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Http_activity_form_creates_and_cancels_in_the_company_of_the_open_tab(string variable)
    {
        var world = await CreateWorldAsync(variable);
        await using var db = world.Db;
        await using var read = db.NewApp();
        var employee = await read.Employees.AsNoTracking().SingleAsync(e => e.RecId == world.Employee);
        var companies = await read.Companies.ToDictionaryAsync(c => c.DataAreaId, c => c.RecId);
        using var factory = new AppFactory(configure: services =>
        {
            HttpHelpers.UseNpgsql<Gr8B.Data.AuthDbContext>(services, db.ConnectionString, "auth");
            HttpHelpers.UseNpgsql<AppDbContext>(services, db.ConnectionString, "erp");
        });
        var password = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)) + "Aa1!";
        var userName = employee.Email!.Split('@')[0];
        var account = await factory.SeedUserAsync(userName, password, "Sprzedaż");
        await factory.SetMembershipAsync(account, companies["DEV1"], true);
        await factory.SetMembershipAsync(account, companies["DEV2"], true);

        using var client = HttpHelpers.NewClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await HttpHelpers.LoginAsync(client, userName, password)).StatusCode);
        async Task SelectCompany(string company)
        {
            var html = await client.GetStringAsync("/Company/Select");
            var result = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["company"] = company, ["returnUrl"] = "/CrmActivityTables",
                ["__RequestVerificationToken"] = HttpHelpers.FormToken(html)
            }));
            Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
        }

        await SelectCompany("DEV1");
        const string createUrl = "/CrmActivityTables/Create?company=DEV1";
        var createHtml = await client.GetStringAsync(createUrl);
        await SelectCompany("DEV2");
        var today = DateTime.UtcNow.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = HttpHelpers.FormToken(createHtml),
            ["__Company"] = "DEV1",
            ["CustId"] = world.F.Cust1.ToString(),
            ["ContactPersonRecId"] = world.Contact1.ToString(),
            ["OpportunityId"] = world.Opportunity.ToString(),
            ["ActivityTypeId"] = world.Type.ToString(),
            ["OwnerId"] = world.Employee.ToString(),
            ["Subject"] = "Spotkanie przez HTTP",
            ["ActivityDate"] = today
        };
        var created = await client.PostAsync(createUrl, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);

        var activity = await read.CrmActivityTables.AsNoTracking().SingleAsync();
        Assert.Equal("DEV1", activity.DataAreaId);
        Assert.Equal(world.Opportunity, activity.OpportunityId);
        var details = $"/CrmActivityTables/Details/{activity.RecId}";
        Assert.NotNull(created.Headers.Location);
        Assert.Contains("Spotkanie przez HTTP", await client.GetStringAsync(created.Headers.Location));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(details + "?company=DEV2")).StatusCode);

        var closeUrl = $"/CrmActivityTables/Close/{activity.RecId}?company=DEV1";
        var closeHtml = await client.GetStringAsync(closeUrl + "&cancel=true");
        fields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = HttpHelpers.FormToken(closeHtml),
            ["__Company"] = "DEV1",
            ["RecId"] = activity.RecId.ToString(),
            ["Version"] = activity.Version.ToString(),
            ["Cancel"] = "true",
            ["ClosedDate"] = today,
            ["Reason"] = ""
        };
        var invalid = await client.PostAsync(closeUrl, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        Assert.Contains("Podaj powód anulowania.", WebUtility.HtmlDecode(await invalid.Content.ReadAsStringAsync()));
        Assert.Equal(ActivityStatus.Planned, (await read.CrmActivityTables.AsNoTracking().SingleAsync()).Status);
        fields["Reason"] = "Klient przełożył spotkanie";
        var cancelled = await client.PostAsync(closeUrl, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, cancelled.StatusCode);
        Assert.NotNull(cancelled.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(cancelled.Headers.Location)).StatusCode);
        var stored = await read.CrmActivityTables.AsNoTracking().SingleAsync();
        Assert.Equal(ActivityStatus.Cancelled, stored.Status);
        Assert.Equal(fields["Reason"], stored.CloseReason);
        Assert.Equal("DEV1", stored.DataAreaId);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_foreign_customer_contact_opportunity_and_incomplete_closure(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        var other = await w.Db.AddCustomerAsync("DEV1", "C1B");
        using var scope = w.User.BeginScope(new Actor("editor-account", "editor"), w.Employee);

        CrmActivityTable Row(Action<CrmActivityTable>? tweak = null)
        {
            var row = new CrmActivityTable
            {
                DataAreaId = "DEV1", CustId = w.F.Cust1, ActivityTypeId = w.Type, Subject = "Row", ActivityDate = DateTime.UtcNow.Date,
                OwnerId = w.Employee, Status = ActivityStatus.Planned, CreatedDateTime = DateTime.UtcNow
            };
            tweak?.Invoke(row);
            return row;
        }
        async Task<string?> ConstraintAsync(CrmActivityTable row)
        {
            await using var app = w.Db.NewApp(w.User);
            app.CrmActivityTables.Add(row);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return ((PostgresException)ex.InnerException!).ConstraintName;
        }

        Assert.Equal("FK_CrmActivity_CustTable", await ConstraintAsync(Row(r => r.CustId = w.F.Cust2))); // klient innej spółki
        Assert.Equal("FK_CrmActivity_ContactPerson", await ConstraintAsync(Row(r => { r.CustId = other; r.ContactPersonRecId = w.Contact1; }))); // kontakt innego klienta
        Assert.Equal("FK_CrmActivity_Opportunity", await ConstraintAsync(Row(r => r.OpportunityId = 987654321)));
        Assert.Equal("CK_CrmActivity_Closure", await ConstraintAsync(Row(r => r.Status = ActivityStatus.Cancelled)));
        Assert.Equal("CK_CrmActivity_Closure", await ConstraintAsync(Row(r =>
            { r.Status = ActivityStatus.Cancelled; r.ClosedDate = DateTime.UtcNow.Date; r.ClosedBy = w.Employee; r.CloseReason = "   "; })));
        Assert.Contains(await ConstraintAsync(Row(r => r.Status = "Unknown")), new[] { "CK_CrmActivity_Status", "CK_CrmActivity_Closure" }); // niedozwolony kod łamie oba ograniczenia
        await using var verify = w.Db.NewApp();
        Assert.Equal(0, await verify.CrmActivityTables.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Service_links_activity_to_opportunity_without_project_and_runs_the_status_cycle(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        using var scope = w.User.BeginScope(new Actor("editor-account", "editor"), w.Employee);
        var (id, version) = await CreateAsync(w, Input(w, "Telefon", w.Contact1, w.Opportunity));

        await using (var read = w.Db.NewApp())
        {
            var saved = await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == id);
            Assert.Equal(ActivityStatus.Planned, saved.Status);
            Assert.Equal("DEV1", saved.DataAreaId);
            Assert.Equal(w.Opportunity, saved.OpportunityId);
            Assert.Equal(w.Employee, saved.OwnerId);
            Assert.Equal(w.Employee, saved.CreatedBy);
        }

        // Zakończenie z kontrolą wersji: nieaktualna wersja daje konflikt, aktualna przechodzi.
        await using (var app = w.Db.NewApp(w.User))
            Assert.True((await Service(w, app).StartAsync(id, version)).Succeeded);
        await using (var app = w.Db.NewApp(w.User))
            Assert.Equal(ActivityFailure.Conflict, (await Service(w, app).CompleteAsync(id, version, null, DateOnly.FromDateTime(DateTime.UtcNow))).Failure);
        uint current;
        await using (var read = w.Db.NewApp())
            current = (await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == id)).Version;
        await using (var app = w.Db.NewApp(w.User))
            Assert.True((await Service(w, app).CompleteAsync(id, current, " Umówiono ofertę ", DateOnly.FromDateTime(DateTime.UtcNow))).Succeeded);
        await using (var read = w.Db.NewApp())
        {
            var done = await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == id);
            Assert.Equal(ActivityStatus.Done, done.Status);
            Assert.Equal("Umówiono ofertę", done.CloseReason);
            Assert.Equal(w.Employee, done.ClosedBy);
            current = done.Version;
        }
        // Stan końcowy jest niezmienny.
        await using (var app = w.Db.NewApp(w.User))
            Assert.Equal(ActivityFailure.Closed, (await Service(w, app).UpdateAsync(id, current, Input(w, "Zmiana"))).Failure);
        await using (var app = w.Db.NewApp(w.User))
            Assert.Equal(ActivityFailure.Closed, (await Service(w, app).CancelAsync(id, current, "powód", DateOnly.FromDateTime(DateTime.UtcNow))).Failure);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Service_requires_cancel_reason_and_refuses_foreign_contact_customer_and_opportunity(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        var otherCustomer = await w.Db.AddCustomerAsync("DEV1", "C1B");
        var otherContact = await w.Db.AddContactAsync("DEV1", otherCustomer, "Nowak");
        using var scope = w.User.BeginScope(new Actor("editor-account", "editor"), w.Employee);

        async Task<ActivityResult> Create(ActivityInput input, string company = "DEV1")
        {
            await using var app = w.Db.NewApp(w.User);
            return await Service(w, app, company).CreateAsync(input);
        }
        // Kontakt innego klienta, klient innej spółki, szansa innego klienta i brakujące pola.
        Assert.Contains(nameof(ActivityInput.ContactPersonRecId), (await Create(Input(w, contact: otherContact))).Errors.Keys);
        Assert.Contains(nameof(ActivityInput.CustId), (await Create(Input(w, cust: w.F.Cust2))).Errors.Keys);
        Assert.Contains(nameof(ActivityInput.OpportunityId), (await Create(Input(w, cust: otherCustomer, opportunity: w.Opportunity))).Errors.Keys);
        Assert.Contains(nameof(ActivityInput.Subject), (await Create(Input(w, subject: "  "))).Errors.Keys);
        var noDate = Input(w); noDate.ActivityDate = null;
        Assert.Contains(nameof(ActivityInput.ActivityDate), (await Create(noDate)).Errors.Keys);
        var noOwner = Input(w); noOwner.OwnerId = 0;
        Assert.Contains(nameof(ActivityInput.OwnerId), (await Create(noOwner)).Errors.Keys);
        // Spółka DEV2 nie widzi klienta, kontaktu ani szansy spółki DEV1.
        Assert.Contains(nameof(ActivityInput.CustId), (await Create(Input(w, contact: w.Contact1, opportunity: w.Opportunity), "DEV2")).Errors.Keys);
        await using (var read = w.Db.NewApp())
            Assert.Equal(0, await read.CrmActivityTables.CountAsync());

        // Anulowanie wymaga powodu; z powodem zapisuje datę i autora.
        var (id, version) = await CreateAsync(w, Input(w, "Do anulowania"));
        await using (var app = w.Db.NewApp(w.User))
        {
            var refused = await Service(w, app).CancelAsync(id, version, "  ", DateOnly.FromDateTime(DateTime.UtcNow));
            Assert.Equal(ActivityFailure.Invalid, refused.Failure);
            Assert.Contains("reason", refused.Errors.Keys);
        }
        await using (var app = w.Db.NewApp(w.User))
            Assert.True((await Service(w, app).CancelAsync(id, version, "Klient odwołał", DateOnly.FromDateTime(DateTime.UtcNow))).Succeeded);
        await using (var read = w.Db.NewApp())
        {
            var cancelled = await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == id);
            Assert.Equal(ActivityStatus.Cancelled, cancelled.Status);
            Assert.Equal("Klient odwołał", cancelled.CloseReason);
            Assert.NotNull(cancelled.ClosedDate);
        }
        // Inna spółka nie zamknie cudzej aktywności.
        var (other, otherVersion) = await CreateAsync(w, Input(w, "Cudza"));
        await using (var app = w.Db.NewApp(w.User))
            Assert.Equal(ActivityFailure.NotFound, (await Service(w, app, "DEV2").CancelAsync(other, otherVersion, "x", DateOnly.FromDateTime(DateTime.UtcNow))).Failure);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Controller_details_and_filters_work_in_the_company_scope(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        var colleague = await w.Db.AddEmployeeAsync();
        using var scope = w.User.BeginScope(new Actor("editor-account", "editor"), w.Employee);
        var overdue = Input(w, "Zaległa", opportunity: w.Opportunity); overdue.ActivityDate = DateTime.UtcNow.Date.AddDays(-5);
        var (overdueId, _) = await CreateAsync(w, overdue);
        var (mineId, _) = await CreateAsync(w, Input(w, "Moja"));
        var theirs = Input(w, "Cudza"); theirs.OwnerId = colleague;
        await CreateAsync(w, theirs);

        CrmActivityTablesController In(AppDbContext app, string company) => new(app, new FixedCompanyContext(company), w.User, Service(w, app, company))
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

        // Szczegóły aktywności ładują klienta, typ, szansę i odpowiedzialnego (poprzednio Include(OwnerId) przerywał odczyt).
        await using (var app = w.Db.NewApp(w.User))
        {
            var view = Assert.IsType<ViewResult>(await In(app, "DEV1").Details(overdueId));
            var model = Assert.IsType<CrmActivityTable>(view.Model);
            Assert.Equal("Zaległa", model.Subject);
            Assert.NotNull(model.Opportunity);
            Assert.NotNull(model.Cust);
            Assert.NotNull(model.Owner);
            Assert.Equal("Spotkanie", model.ActivityType.Name);
        }
        await using (var app = w.Db.NewApp(w.User))
            Assert.IsType<NotFoundResult>(await In(app, "DEV2").Details(overdueId));

        async Task<string[]> Subjects(string view, long? ownerId = null)
        {
            await using var app = w.Db.NewApp(w.User);
            var result = Assert.IsType<ViewResult>(await In(app, "DEV1").Index(view, null, ownerId, null));
            return Assert.IsAssignableFrom<IEnumerable<CrmActivityTable>>(result.Model).Select(a => a.Subject!).ToArray();
        }
        Assert.Equal(new[] { "Zaległa" }, await Subjects("overdue"));
        Assert.Equal(new[] { "Zaległa", "Moja" }, (await Subjects("mine")).OrderBy(s => s == "Moja").ToArray());
        Assert.Equal(3, (await Subjects("open")).Length);
        Assert.Equal(new[] { "Cudza" }, await Subjects("open", colleague));
        Assert.Empty(await Subjects("done"));

        // Po zamknięciu aktywność znika z Moje i Zaległe, a pojawia się w Zakończone.
        uint version;
        await using (var read = w.Db.NewApp())
            version = (await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == overdueId)).Version;
        await using (var app = w.Db.NewApp(w.User))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Close(overdueId, new ActivityCloseVM { RecId = overdueId, Version = version, ClosedDate = DateOnly.FromDateTime(DateTime.UtcNow) }));
        Assert.Empty(await Subjects("overdue"));
        Assert.Equal(new[] { "Zaległa" }, await Subjects("done"));

        // Anulowanie bez powodu przez kontroler wraca do formularza z błędem.
        await using (var app = w.Db.NewApp(w.User))
        {
            var controller = In(app, "DEV1");
            var current = await app.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == mineId);
            var view = Assert.IsType<ViewResult>(await controller.Close(mineId, new ActivityCloseVM { RecId = mineId, Version = current.Version, Cancel = true, ClosedDate = DateOnly.FromDateTime(DateTime.UtcNow) }));
            Assert.False(controller.ModelState.IsValid);
            Assert.IsType<ActivityCloseVM>(view.Model);
        }
        await using (var read = w.Db.NewApp())
            Assert.Equal(ActivityStatus.Planned, (await read.CrmActivityTables.AsNoTracking().SingleAsync(a => a.RecId == mineId)).Status);
    }
}
