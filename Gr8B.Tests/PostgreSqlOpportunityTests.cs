using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>TSK-017 na PostgreSQL: jedna szansa z etapem oddzielonym od wynikiem, bez projektu, w izolacji spółek.</summary>
public class PostgreSqlOpportunityTests
{
    private sealed record World(PostgreSqlCompanyKeysTests.TemporaryDb Db, PostgreSqlCompanyKeysTests.Fixtures F, long Employee,
        long Stage1, long Stage2, long InactiveStage, long Dev2Stage1, long Dev2Stage2, long Contact1, UserContextService User);

    private static async Task<World> CreateWorldAsync(string variable)
    {
        var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var employee = await db.AddEmployeeAsync();
        // Słownik etapów jest osobny dla każdej spółki; DEV2 ma własne etapy (także o tej samej nazwie co w DEV1).
        var stages = new[]
        {
            new CrmOpportunityStageTable { DataAreaId = "DEV1", Name = "Kwalifikacja", Sequence = 1, IsDefault = true, IsActive = true },
            new CrmOpportunityStageTable { DataAreaId = "DEV1", Name = "Ofertowanie", Sequence = 2, IsActive = true },
            new CrmOpportunityStageTable { DataAreaId = "DEV1", Name = "Wycofany", Sequence = 3, IsActive = false },
            new CrmOpportunityStageTable { DataAreaId = "DEV2", Name = "Kwalifikacja", Sequence = 1, IsDefault = true, IsActive = true },
            new CrmOpportunityStageTable { DataAreaId = "DEV2", Name = "Negocjacje", Sequence = 2, IsActive = true }
        };
        await using (var app = db.NewApp())
        {
            app.CrmOpportunityStageTables.AddRange(stages);
            await app.SaveChangesAsync();
        }
        var contact = await db.AddContactAsync("DEV1", f.Cust1, "Kowalski");
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        return new World(db, f, employee, stages[0].RecId, stages[1].RecId, stages[2].RecId, stages[3].RecId, stages[4].RecId, contact, user);
    }

    private static CrmOpportunityTable Row(World w, string company = "DEV1", long? cust = null, long? responsible = null) => new()
    {
        DataAreaId = company, Title = "Szansa", CustId = cust ?? w.F.Cust1, ResponsibleId = responsible ?? w.Employee,
        StageId = company == "DEV2" ? w.Dev2Stage1 : w.Stage1,
        Outcome = OpportunityOutcome.Open, CreatedDateTime = DateTime.UtcNow
    };

    private static OpportunityInput Input(World w, string title = "Nowa linia", long? cust = null, long? contact = null) => new()
    {
        Title = title, CustId = cust ?? w.F.Cust1, ContactPersonRecId = contact, ResponsibleId = w.Employee, StageId = w.Stage1
    };

    private static CrmOpportunityService Service(World w, AppDbContext app, string company)
        => new(app, new FixedCompanyContext(company), w.User);

    private static async Task<string?> ConstraintOfAsync(World w, CrmOpportunityTable row)
    {
        await using var app = w.Db.NewApp();
        app.CrmOpportunityTables.Add(row);
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        return ((PostgresException)ex.InnerException!).ConstraintName;
    }

    private static async Task<uint> VersionAsync(World w, long id)
    {
        await using var read = w.Db.NewApp();
        return (await read.CrmOpportunityTables.AsNoTracking().SingleAsync(o => o.RecId == id)).Version;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_rejects_foreign_customer_foreign_contact_and_incomplete_closure(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        var secondCustomer = await w.Db.AddCustomerAsync("DEV1", "C1B");

        // Klient innej spółki, kontakt innego klienta tej samej spółki.
        Assert.Equal("FK_CrmOpportunity_CustTable", await ConstraintOfAsync(w, Row(w, "DEV2", w.F.Cust1)));
        var foreignContact = Row(w, cust: secondCustomer);
        foreignContact.ContactPersonRecId = w.Contact1;
        Assert.Equal("FK_CrmOpportunity_ContactPerson", await ConstraintOfAsync(w, foreignContact));

        // Przegrana i anulowanie wymagają powodu, daty i autora; kwota wymaga waluty; prawdopodobieństwo 0-100.
        var lost = Row(w); lost.Outcome = OpportunityOutcome.Lost; lost.ClosedDate = new DateOnly(2026, 12, 1); lost.ClosedBy = w.Employee;
        Assert.Equal("CK_CrmOpportunity_Closure", await ConstraintOfAsync(w, lost));
        lost.CloseReason = "   ";
        Assert.Equal("CK_CrmOpportunity_Closure", await ConstraintOfAsync(w, lost));
        var openWithClosure = Row(w); openWithClosure.ClosedDate = new DateOnly(2026, 12, 1);
        Assert.Equal("CK_CrmOpportunity_Closure", await ConstraintOfAsync(w, openWithClosure));
        var amount = Row(w); amount.EstRevenue = 10m;
        Assert.Equal("CK_CrmOpportunity_AmountCurrency", await ConstraintOfAsync(w, amount));
        var probability = Row(w); probability.Probability = 101;
        Assert.Equal("CK_CrmOpportunity_Probability", await ConstraintOfAsync(w, probability));
        var unknown = Row(w); unknown.Outcome = "Unknown";
        // Nieznany kod łamie jednocześnie dwa ograniczenia; PostgreSQL zgłasza pierwsze sprawdzone.
        Assert.Contains(await ConstraintOfAsync(w, unknown), new[] { "CK_CrmOpportunity_Outcome", "CK_CrmOpportunity_Closure" });

        // Poprawna szansa z kontaktem właściwego klienta zapisuje się, także bez projektu.
        await using (var app = w.Db.NewApp())
        {
            var ok = Row(w); ok.ContactPersonRecId = w.Contact1;
            app.CrmOpportunityTables.Add(ok);
            await app.SaveChangesAsync();
        }
        await using var verify = w.Db.NewApp();
        Assert.Equal(1, await verify.CrmOpportunityTables.CountAsync());
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Opportunity_without_project_moves_through_stages_and_closes_with_reason(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        var otherCustomer = await w.Db.AddCustomerAsync("DEV1", "C1B");
        using var scope = w.User.BeginScope(new Actor("sales-account", "sales"), w.Employee);

        // Walidacja przed zapisem: obcy klient, kontakt obcego klienta, nieaktywny etap, kwota bez waluty, zły procent.
        await using (var app = w.Db.NewApp(w.User))
        {
            var service = Service(w, app, "DEV1");
            var bad = Input(w, cust: w.F.Cust2);
            Assert.Contains(nameof(OpportunityInput.CustId), (await service.CreateAsync(bad)).Errors.Keys);
            var wrongContact = (await service.CreateAsync(Input(w, cust: otherCustomer, contact: w.Contact1))).Errors;
            Assert.Contains(nameof(OpportunityInput.ContactPersonRecId), wrongContact.Keys);
            var inactive = Input(w); inactive.StageId = w.InactiveStage;
            Assert.Contains(nameof(OpportunityInput.StageId), (await service.CreateAsync(inactive)).Errors.Keys);
            var amount = Input(w); amount.EstRevenue = 100m;
            Assert.Contains(nameof(OpportunityInput.CurrencyId), (await service.CreateAsync(amount)).Errors.Keys);
            var probability = Input(w); probability.Probability = 150;
            Assert.Contains(nameof(OpportunityInput.Probability), (await service.CreateAsync(probability)).Errors.Keys);
            Assert.Contains(nameof(OpportunityInput.Title), (await service.CreateAsync(Input(w, title: "  "))).Errors.Keys);
        }
        await using (var check = w.Db.NewApp())
            Assert.Empty(await check.CrmOpportunityTables.ToListAsync());

        long id;
        await using (var app = w.Db.NewApp(w.User))
        {
            var input = Input(w, contact: w.Contact1);
            input.EstRevenue = 1500.50m; input.CurrencyId = w.Db.Currency; input.Probability = 40;
            var created = await Service(w, app, "DEV1").CreateAsync(input);
            Assert.True(created.Succeeded);
            id = created.RecId;
        }
        await using (var read = w.Db.NewApp())
        {
            var o = await read.CrmOpportunityTables.Include(x => x.StageHistory).SingleAsync(x => x.RecId == id);
            Assert.Equal("DEV1", o.DataAreaId);
            Assert.Equal(OpportunityOutcome.Open, o.Outcome);
            Assert.Equal(w.Employee, o.CreatedBy);
            var first = Assert.Single(o.StageHistory);
            Assert.Null(first.FromStageId);
            Assert.Equal(w.Stage1, first.ToStageId);
        }

        // Zmiana etapu zapisuje wiersz historii; ten sam etap i nieaktywny etap są odrzucone.
        var version = await VersionAsync(w, id);
        await using (var app = w.Db.NewApp(w.User))
        {
            var service = Service(w, app, "DEV1");
            Assert.Equal(OpportunityFailure.Invalid, (await service.ChangeStageAsync(id, version, w.Stage1)).Failure);
            Assert.Equal(OpportunityFailure.Invalid, (await service.ChangeStageAsync(id, version, w.InactiveStage)).Failure);
            Assert.True((await service.ChangeStageAsync(id, version, w.Stage2)).Succeeded);
        }
        // Stara wersja: konflikt, bez cichego nadpisania i bez osieroconego wiersza historii.
        await using (var app = w.Db.NewApp(w.User))
        {
            var stale = await Service(w, app, "DEV1").ChangeStageAsync(id, version, w.Stage1);
            Assert.Equal(OpportunityFailure.Conflict, stale.Failure);
        }
        await using (var read = w.Db.NewApp())
        {
            var o = await read.CrmOpportunityTables.Include(x => x.StageHistory).SingleAsync(x => x.RecId == id);
            Assert.Equal(w.Stage2, o.StageId);
            Assert.Equal(2, o.StageHistory.Count);
        }

        // Spółka DEV2 nie widzi szansy DEV1.
        await using (var app = w.Db.NewApp(w.User))
        {
            var foreign = Service(w, app, "DEV2");
            var current = await VersionAsync(w, id);
            Assert.Equal(OpportunityFailure.NotFound, (await foreign.ChangeStageAsync(id, current, w.Stage1)).Failure);
            Assert.Equal(OpportunityFailure.NotFound, (await foreign.CloseAsync(id, current, OpportunityOutcome.Lost, "x", new DateOnly(2026, 12, 1))).Failure);
        }

        // Kontrolowane zamknięcie: wymagany powód i nieprzyszła data; wygraną ustawia potwierdzenie zamówienia, nie użytkownik.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var version2 = await VersionAsync(w, id);
        await using (var app = w.Db.NewApp(w.User))
        {
            var service = Service(w, app, "DEV1");
            Assert.Contains("reason", (await service.CloseAsync(id, version2, OpportunityOutcome.Lost, "  ", today)).Errors.Keys);
            Assert.Contains("closedDate", (await service.CloseAsync(id, version2, OpportunityOutcome.Lost, "Brak budżetu", today.AddDays(30))).Errors.Keys);
            Assert.Equal(OpportunityFailure.Invalid, (await service.CloseAsync(id, version2, OpportunityOutcome.Won, "Wygrana", today)).Failure);
            Assert.Equal(OpportunityFailure.Invalid, (await service.CloseAsync(id, version2, OpportunityOutcome.Open, "Otwarta", today)).Failure);
        }
        await using (var read = w.Db.NewApp())
            Assert.Equal(OpportunityOutcome.Open, (await read.CrmOpportunityTables.SingleAsync(x => x.RecId == id)).Outcome);
        await using (var app = w.Db.NewApp(w.User))
            Assert.True((await Service(w, app, "DEV1").CloseAsync(id, version2, OpportunityOutcome.Lost, " Brak budżetu ", today)).Succeeded);

        await using (var read = w.Db.NewApp())
        {
            var o = await read.CrmOpportunityTables.Include(x => x.StageHistory).SingleAsync(x => x.RecId == id);
            Assert.Equal(OpportunityOutcome.Lost, o.Outcome);
            Assert.Equal("Brak budżetu", o.CloseReason);
            Assert.Equal(today, o.ClosedDate);
            Assert.Equal(w.Employee, o.ClosedBy);
            Assert.Equal(2, o.StageHistory.Count);
        }

        // Zamknięta szansa nie zmienia etapu, danych ani wyniku.
        var closedVersion = await VersionAsync(w, id);
        await using (var app = w.Db.NewApp(w.User))
        {
            var service = Service(w, app, "DEV1");
            Assert.Equal(OpportunityFailure.Closed, (await service.ChangeStageAsync(id, closedVersion, w.Stage1)).Failure);
            Assert.Equal(OpportunityFailure.Closed, (await service.UpdateAsync(id, closedVersion, Input(w, title: "Zmiana"))).Failure);
            Assert.Equal(OpportunityFailure.Closed, (await service.CloseAsync(id, closedVersion, OpportunityOutcome.Cancelled, "Inny", today)).Failure);
        }
        await using var final = w.Db.NewApp();
        Assert.Equal("Nowa linia", (await final.CrmOpportunityTables.SingleAsync(x => x.RecId == id)).Title);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task One_lost_opportunity_does_not_close_the_other_opportunities_of_the_customer(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        using var scope = w.User.BeginScope(new Actor("sales-account", "sales"), w.Employee);
        long first, second;
        await using (var app = w.Db.NewApp(w.User))
        {
            var service = Service(w, app, "DEV1");
            first = (await service.CreateAsync(Input(w, "Wariant A"))).RecId;
            second = (await service.CreateAsync(Input(w, "Wariant B"))).RecId;
        }
        await using (var app = w.Db.NewApp(w.User))
            Assert.True((await Service(w, app, "DEV1").CloseAsync(first, await VersionAsync(w, first), OpportunityOutcome.Lost, "Wybrano konkurencję", new DateOnly(2026, 12, 1))).Succeeded);
        await using var read = w.Db.NewApp();
        Assert.Equal(OpportunityOutcome.Lost, (await read.CrmOpportunityTables.SingleAsync(o => o.RecId == first)).Outcome);
        Assert.Equal(OpportunityOutcome.Open, (await read.CrmOpportunityTables.SingleAsync(o => o.RecId == second)).Outcome);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Controller_lists_views_scopes_by_company_and_ignores_server_owned_fields(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;
        var other = await w.Db.AddEmployeeAsync();
        using var scope = w.User.BeginScope(new Actor("sales-account", "sales"), w.Employee);
        long mine, closed, dev2;
        await using (var app = w.Db.NewApp())
        {
            var rows = new[]
            {
                Row(w), Row(w, responsible: other), Row(w),
                Row(w, "DEV2", w.F.Cust2)
            };
            rows[0].Title = "Moja"; rows[1].Title = "Cudza"; rows[2].Title = "Zamknięta"; rows[3].Title = "Spolka2";
            rows[2].Outcome = OpportunityOutcome.Cancelled; rows[2].ClosedDate = new DateOnly(2026, 12, 1);
            rows[2].ClosedBy = w.Employee; rows[2].CloseReason = "Rezygnacja";
            app.CrmOpportunityTables.AddRange(rows);
            await app.SaveChangesAsync();
            (mine, closed, dev2) = (rows[0].RecId, rows[2].RecId, rows[3].RecId);
        }

        CrmOpportunityTablesController In(AppDbContext app, string company)
            => new(app, new FixedCompanyContext(company), w.User, Service(w, app, company));
        async Task<string[]> TitlesAsync(string company, string? view)
        {
            await using var app = w.Db.NewApp(w.User);
            var model = Assert.IsAssignableFrom<IEnumerable<CrmOpportunityTable>>(Assert.IsType<ViewResult>(await In(app, company).Index(view)).Model);
            return model.Select(o => o.Title).OrderBy(t => t, StringComparer.Ordinal).ToArray();
        }

        Assert.Equal(new[] { "Cudza", "Moja" }, await TitlesAsync("DEV1", null));
        Assert.Equal(new[] { "Moja" }, await TitlesAsync("DEV1", "mine"));
        Assert.Equal(new[] { "Zamknięta" }, await TitlesAsync("DEV1", "closed"));
        Assert.Equal(new[] { "Cudza", "Moja", "Zamknięta" }, await TitlesAsync("DEV1", "all"));
        Assert.Equal(new[] { "Spolka2" }, await TitlesAsync("DEV2", "all"));

        await using (var app = w.Db.NewApp(w.User))
        {
            var dev1 = In(app, "DEV1");
            Assert.IsType<NotFoundResult>(await dev1.Details(dev2));
            Assert.IsType<NotFoundResult>(await dev1.Edit(dev2));
            Assert.IsType<NotFoundResult>(await dev1.Close(dev2));
            Assert.IsType<NotFoundResult>(await dev1.ChangeStage(dev2, 0, w.Stage2));
            // Zamknięta szansa wraca do karty zamiast formularza edycji.
            Assert.IsType<RedirectToActionResult>(await dev1.Edit(closed));
            Assert.IsType<RedirectToActionResult>(await dev1.Close(closed));
        }

        // Formularz: listy pokazują nazwy bieżącej spółki, bez klienta innej spółki i bez RecId.
        await using (var app = w.Db.NewApp(w.User))
        {
            var controller = In(app, "DEV2");
            Assert.IsType<ViewResult>(await controller.Create());
            Assert.Equal(new[] { "C2 - C2" }, ((Microsoft.AspNetCore.Mvc.Rendering.SelectList)controller.ViewBag.Customers).Select(i => i.Text).ToArray());
        }

        // Błąd wiązania (np. kwota, której nie da się sparsować) zatrzymuje zapis, zamiast zapisać szansę bez kwoty.
        await using (var app = w.Db.NewApp(w.User))
        {
            var controller = In(app, "DEV1");
            controller.ModelState.AddModelError(nameof(OpportunityFormVM.EstRevenue), "The value '1500.50' is not valid.");
            var before = await app.CrmOpportunityTables.CountAsync();
            Assert.IsType<ViewResult>(await controller.Create(new OpportunityFormVM { Title = "Z błędem wiązania", CustId = w.F.Cust1, ResponsibleId = w.Employee, StageId = w.Stage1 }));
            Assert.Equal(before, await app.CrmOpportunityTables.CountAsync());
        }

        // Zapis: spółka, autor i wynik pochodzą z serwera; klient obcej spółki jest odrzucony przed zapisem.
        await using (var app = w.Db.NewApp(w.User))
        {
            var controller = In(app, "DEV1");
            var rejected = await controller.Create(new OpportunityFormVM { Title = "Obcy klient", CustId = w.F.Cust2, ResponsibleId = w.Employee, StageId = w.Stage1 });
            Assert.IsType<ViewResult>(rejected);
            Assert.Contains(nameof(OpportunityFormVM.CustId), controller.ModelState.Keys);
        }
        long created;
        await using (var app = w.Db.NewApp(w.User))
        {
            var result = await In(app, "DEV1").Create(new OpportunityFormVM { Title = "Z formularza", CustId = w.F.Cust1, ContactPersonRecId = w.Contact1, ResponsibleId = other, StageId = w.Stage2 });
            created = (long)Assert.IsType<RedirectToActionResult>(result).RouteValues!["id"]!;
        }
        await using (var read = w.Db.NewApp())
        {
            var o = await read.CrmOpportunityTables.SingleAsync(x => x.RecId == created);
            Assert.Equal(("DEV1", OpportunityOutcome.Open, w.Employee, other, w.Stage2), (o.DataAreaId, o.Outcome, o.CreatedBy, o.ResponsibleId, o.StageId));
        }

        // Edycja po zmianie przez kogoś innego: kontrolowany konflikt z aktualnym stanem, bez nadpisania.
        var stale = await VersionAsync(w, created);
        await using (var app = w.Db.NewApp(w.User))
            Assert.IsType<RedirectToActionResult>(await In(app, "DEV1").Edit(created, new OpportunityFormVM { RecId = created, Title = "Nowy temat", CustId = w.F.Cust1, ResponsibleId = other, Version = stale }));
        await using (var app = w.Db.NewApp(w.User))
        {
            var controller = In(app, "DEV1");
            var view = Assert.IsType<ViewResult>(await controller.Edit(created, new OpportunityFormVM { RecId = created, Title = "Nadpisanie", CustId = w.F.Cust1, ResponsibleId = other, Version = stale }));
            Assert.False(controller.ModelState.IsValid);
            Assert.Equal("Nowy temat", Assert.IsType<OpportunityFormVM>(view.Model).Title);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Stages_are_a_separate_dictionary_of_each_company(string variable)
    {
        var w = await CreateWorldAsync(variable);
        await using var _ = w.Db;

        // Baza: szansa i historia wskazują wyłącznie etap własnej spółki; nazwa etapu jest unikalna w spółce, nie globalnie.
        var foreignStage = Row(w, "DEV2", w.F.Cust2);
        foreignStage.StageId = w.Stage1;
        Assert.Equal("FK_CrmOpportunity_Stage", await ConstraintOfAsync(w, foreignStage));
        await using (var app = w.Db.NewApp())
        {
            app.CrmOpportunityStageTables.Add(new CrmOpportunityStageTable { DataAreaId = "DEV2", Name = "Negocjacje", Sequence = 9, IsActive = true });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            Assert.Equal("UQ_CrmOpportunityStage_Company_Name", ((PostgresException)ex.InnerException!).ConstraintName);
        }

        using var scope = w.User.BeginScope(new Actor("sales-account", "sales"), w.Employee);
        long id;
        // Serwis: etap obcej spółki przy tworzeniu i zmianie etapu jest odrzucony jak nieistniejący.
        await using (var app = w.Db.NewApp(w.User))
        {
            var dev2 = Service(w, app, "DEV2");
            var foreign = new OpportunityInput { Title = "Obcy etap", CustId = w.F.Cust2, ResponsibleId = w.Employee, StageId = w.Stage1 };
            Assert.Contains(nameof(OpportunityInput.StageId), (await dev2.CreateAsync(foreign)).Errors.Keys);
            foreign.StageId = w.Dev2Stage1;
            var created = await dev2.CreateAsync(foreign);
            Assert.True(created.Succeeded);
            id = created.RecId;
        }
        var version = await VersionAsync(w, id);
        await using (var app = w.Db.NewApp(w.User))
        {
            var dev2 = Service(w, app, "DEV2");
            Assert.Equal(OpportunityFailure.Invalid, (await dev2.ChangeStageAsync(id, version, w.Stage2)).Failure);
            Assert.True((await dev2.ChangeStageAsync(id, version, w.Dev2Stage2)).Succeeded);
        }
        await using (var app = w.Db.NewApp())
        {
            app.CrmOpportunityStageHistories.Add(new CrmOpportunityStageHistory
            {
                DataAreaId = "DEV2", OpportunityId = id, FromStageId = w.Dev2Stage2, ToStageId = w.Stage1, ChangedDateTime = DateTime.UtcNow, ChangedBy = w.Employee
            });
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            Assert.Equal("FK_CrmOpportunityStageHistory_ToStage", ((PostgresException)ex.InnerException!).ConstraintName);
        }

        // Niezależna konfiguracja: wyłączenie etapu w DEV1 nie zmienia słownika DEV2, a formularz pokazuje etapy bieżącej spółki.
        await using (var app = w.Db.NewApp())
        {
            var dev1Qualification = await app.CrmOpportunityStageTables.SingleAsync(s => s.RecId == w.Stage1);
            dev1Qualification.IsActive = false;
            await app.SaveChangesAsync();
        }
        await using (var app = w.Db.NewApp(w.User))
        {
            var controller = new CrmOpportunityTablesController(app, new FixedCompanyContext("DEV2"), w.User, Service(w, app, "DEV2"));
            var model = Assert.IsType<OpportunityFormVM>(Assert.IsType<ViewResult>(await controller.Create()).Model);
            Assert.Equal(w.Dev2Stage1, model.StageId);
            var values = ((Microsoft.AspNetCore.Mvc.Rendering.SelectList)controller.ViewBag.StageList).Select(i => i.Value).ToArray();
            Assert.Equal(new[] { w.Dev2Stage1.ToString(), w.Dev2Stage2.ToString() }, values);
        }
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Form_reports_missing_dictionaries_instead_of_default_record_ids(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable); // nowa baza bez słowników i klientów
        var user = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        await using var app = db.NewApp(user);
        var controller = new CrmOpportunityTablesController(app, new FixedCompanyContext("DEV1"), user, new CrmOpportunityService(app, new FixedCompanyContext("DEV1"), user));
        var view = Assert.IsType<ViewResult>(await controller.Create());
        var model = Assert.IsType<OpportunityFormVM>(view.Model);
        Assert.Equal(0, model.StageId);
        Assert.Equal(0, model.CustId);
        Assert.Equal(3, ((List<string>)controller.ViewBag.Warnings).Count);
    }
}
