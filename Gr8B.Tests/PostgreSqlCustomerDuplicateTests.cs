using Npgsql;
using Gr8B.Controllers;
using Gr8B.Engine;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Tests;

/// <summary>TSK-015 / US-008, proces 5.1: podobny NIP lub nazwa dają ostrzeżenie i wybór istniejącej kartoteki zamiast cichego duplikatu.</summary>
public class PostgreSqlCustomerDuplicateTests
{
    [Theory]
    [InlineData("PL 123-456-78-90", "1234567890")]
    [InlineData("pl1234567890", "1234567890")]
    [InlineData("DE 811 907 980", "DE811907980")]
    [InlineData(" - ", null)]
    [InlineData(null, null)]
    public void Nip_is_compared_without_country_prefix_and_separators(string? nip, string? expected) =>
        Assert.Equal(expected, CustomerDuplicateFinder.NormalizeNip(nip));

    [Theory]
    [InlineData("Łódzka Stal Sp. z o.o.", "lodzka stal")]
    [InlineData("  ŁÓDZKA   STAL, spółka akcyjna ", "lodzka stal")]
    [InlineData("Lodzka-Stal S.A.", "lodzka stal")]
    [InlineData("Kowalski i Syn s.c.", "kowalski i syn")]
    [InlineData("SA", "sa")]
    public void Name_is_compared_without_case_diacritics_punctuation_and_legal_form(string name, string expected) =>
        Assert.Equal(expected, CustomerDuplicateFinder.NormalizeName(name));

    private static AutoMapper.IMapper Mapper() => new AutoMapper.MapperConfiguration(
        cfg => cfg.AddProfile<Gr8B.Mapping.MappingProfile>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();

    private static async Task<long> CustomerAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string company, string alias, string name, string? nip, bool active = true)
    {
        await using var app = db.NewApp();
        var type = await app.CustomerTypeTables.Select(t => t.RecId).FirstAsync();
        var c = new CustTable { DataAreaId = company, CustAlias = alias, CustName = name, Nip = nip, IsActive = active, CustomerTypeId = type };
        app.CustTables.Add(c);
        await app.SaveChangesAsync();
        return c.RecId;
    }

    private static async Task<CustTableVM> FormAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string alias, string name, string? nip, bool confirm = false)
    {
        await using var app = db.NewApp();
        return new CustTableVM { CustAlias = alias, CustName = name, Nip = nip, IsActive = true, ConfirmDuplicate = confirm,
            CustomerTypeId = await app.CustomerTypeTables.Select(t => t.RecId).FirstAsync() };
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Finder_matches_nip_or_name_only_within_the_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var steel = await CustomerAsync(db, "DEV1", "LS", "Łódzka Stal Sp. z o.o.", "PL 123-456-78-90");
        var retired = await CustomerAsync(db, "DEV1", "LS-OLD", "Lodzka Stal S.A.", null, active: false);
        await CustomerAsync(db, "DEV1", "INNA", "Stal Inna", "9999999999");
        await CustomerAsync(db, "DEV2", "LS2", "Łódzka Stal Sp. z o.o.", "1234567890");

        await using var app = db.NewApp();
        // Ten sam NIP w innym zapisie: kartoteka DEV1, bez kartoteki DEV2.
        var byNip = await CustomerDuplicateFinder.FindAsync(app, "DEV1", "Zupełnie inna", "1234567890");
        Assert.Equal((steel, "ten sam NIP"), (Assert.Single(byNip).RecId, byNip[0].Reason));

        // Ta sama nazwa po normalizacji: także wycofana kartoteka (wycofanie nie zwalnia tożsamości), bez „Stal Inna”.
        var byName = await CustomerDuplicateFinder.FindAsync(app, "DEV1", "ŁÓDZKA STAL spółka akcyjna", null);
        Assert.Equal(new[] { retired, steel }.Order(), byName.Select(d => d.RecId).Order());
        Assert.Contains(byName, d => d.RecId == retired && !d.IsActive);

        var both = await CustomerDuplicateFinder.FindAsync(app, "DEV1", "Łódzka Stal", "pl1234567890");
        Assert.Equal("ten sam NIP i nazwa", both.Single(d => d.RecId == steel).Reason);

        // Edytowana kartoteka nie jest swoim duplikatem; brak podobieństw daje pustą listę.
        Assert.DoesNotContain(await CustomerDuplicateFinder.FindAsync(app, "DEV1", "Łódzka Stal", "1234567890", steel), d => d.RecId == steel);
        Assert.Empty(await CustomerDuplicateFinder.FindAsync(app, "DEV1", "Nowy Klient", "5555555555"));
        Assert.Empty(await CustomerDuplicateFinder.FindAsync(app, "DEV1", " ", " "));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Finder_reads_every_candidate_and_keeps_nip_matches_ahead_of_name_candidates(string variable)
    {
        // Review P1: zawężenie po nazwie celowo zwraca nadmiar. Więcej niż strona kandydatów z tym samym długim słowem,
        // ale inną pełną nazwą, poprzedza (mniejszym RecId) rzeczywisty duplikat; dawniej Take(200) ucinał go bez śladu.
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var first = await CustomerAsync(db, "DEV1", "SZUM-0", "Konstantynopolitanczykowianeczka Szum 0", null);
        var noise = CustomerDuplicateFinder.CandidatePage + 50;
        await using (var sql = new NpgsqlConnection(db.ConnectionString))
        {
            await sql.OpenAsync();
            await new NpgsqlCommand($"""
                INSERT INTO erp."CustTable" ("DataAreaId", "CustAlias", "CustName", "IsActive", "CustomerTypeId")
                SELECT 'DEV1', 'SZUM-' || g, 'Konstantynopolitanczykowianeczka Szum ' || g, true, c."CustomerTypeId"
                FROM generate_series(1, {noise}) g CROSS JOIN (SELECT "CustomerTypeId" FROM erp."CustTable" WHERE "RecId" = {first}) c
                """, sql).ExecuteNonQueryAsync();
        }
        var twin = await CustomerAsync(db, "DEV1", "BLIZ", "Konstantynopolitanczykowianeczka Trading Sp. z o.o.", null);
        var sameNip = await CustomerAsync(db, "DEV1", "NIP", "Konstantynopolitanczykowianeczka Szum NIP", "PL 777-000-11-22");

        await using var app = db.NewApp();
        var byName = await CustomerDuplicateFinder.FindAsync(app, "DEV1", "KONSTANTYNOPOLITANCZYKOWIANECZKA TRADING S.A.", null);
        Assert.Equal(twin, Assert.Single(byName).RecId);
        var byNip = await CustomerDuplicateFinder.FindAsync(app, "DEV1", "Konstantynopolitanczykowianeczka Zupelnie Inna", "7770001122");
        Assert.Equal((sameNip, "ten sam NIP"), (Assert.Single(byNip).RecId, byNip[0].Reason));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Finder_matches_names_with_punctuation_inside_words_and_polish_letters(string variable)
    {
        // Review P2: kropki wewnątrz słowa są usuwane bez odstępu, więc „A.B.C.D.E.F” i „ABCDEF” mają ten sam klucz; zawężenie
        // w bazie nie może ich wykluczyć. To samo dla polskich znaków w obie strony i znaków łączących (zapis rozłożony).
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var dotted = await CustomerAsync(db, "DEV1", "DOT", "A.B.C.D.E.F Serwis", null);
        var polish = await CustomerAsync(db, "DEV1", "PL", "Żółćkowski Łącznik S.A.", null);
        var decomposed = await CustomerAsync(db, "DEV1", "NFD", "Zo\u0301ltkowa Spo\u0301ldzielnia", null);
        var extendedMark = await CustomerAsync(db, "DEV1", "NFD-EXT", "ABC\u1AB0DEF Serwis", null);
        await using var app = db.NewApp();

        Assert.Equal(new[] { dotted, extendedMark }.Order(), (await CustomerDuplicateFinder.FindAsync(app, "DEV1", "ABCDEF Serwis", null)).Select(d => d.RecId).Order());
        Assert.Equal(new[] { dotted, extendedMark }.Order(), (await CustomerDuplicateFinder.FindAsync(app, "DEV1", "abc.def serwis sp. z o.o.", null)).Select(d => d.RecId).Order());
        Assert.Equal(polish, Assert.Single(await CustomerDuplicateFinder.FindAsync(app, "DEV1", "zolckowski lacznik", null)).RecId);
        Assert.Equal(polish, Assert.Single(await CustomerDuplicateFinder.FindAsync(app, "DEV1", "ŻÓŁĆKOWSKI ŁĄCZNIK", null)).RecId);
        Assert.Equal(decomposed, Assert.Single(await CustomerDuplicateFinder.FindAsync(app, "DEV1", "Zółtkowa Spółdzielnia", null)).RecId);
        // Inne słowo z tymi samymi literami w innym układzie nie jest duplikatem.
        Assert.Empty(await CustomerDuplicateFinder.FindAsync(app, "DEV1", "FEDCBA Serwis", null));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Create_and_edit_warn_before_a_duplicate_and_save_only_after_confirmation(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        var steel = await CustomerAsync(db, "DEV1", "LS", "Łódzka Stal Sp. z o.o.", "1234567890");
        var other = await CustomerAsync(db, "DEV1", "INNY", "Inny Klient", null);

        // Nowa kartoteka z tym samym NIP-em: formularz wraca z listą do wyboru, nic nie jest zapisane.
        await using (var app = db.NewApp())
        {
            var controller = new CustTablesController(app, Mapper(), new FixedCompanyContext("DEV1"));
            var view = Assert.IsType<ViewResult>(await controller.Create(await FormAsync(db, "NEW", "Nowa nazwa", "PL1234567890")));
            var model = Assert.IsType<CustTableVM>(view.Model);
            Assert.Equal(steel, Assert.Single(model.Duplicates).RecId);
            Assert.NotEmpty(model.CustTypeOptions);
        }
        await using (var verify = db.NewApp())
            Assert.False(await verify.CustTables.AnyAsync(c => c.CustAlias == "NEW"));

        // Jawne potwierdzenie zapisuje kartotekę; brak podobieństw nie wymaga potwierdzenia.
        await using (var app = db.NewApp())
        {
            var controller = new CustTablesController(app, Mapper(), new FixedCompanyContext("DEV1"));
            Assert.IsType<RedirectToActionResult>(await controller.Create(await FormAsync(db, "NEW", "Nowa nazwa", "PL1234567890", confirm: true)));
            Assert.IsType<RedirectToActionResult>(await controller.Create(await FormAsync(db, "UNQ", "Unikalny Klient", "7777777777")));
        }

        // Edycja: zmiana nazwy na nazwę innej kartoteki ostrzega i nie zapisuje; zmiana innych pól nie ostrzega.
        await using (var app = db.NewApp())
        {
            var controller = new CustTablesController(app, Mapper(), new FixedCompanyContext("DEV1"));
            var form = await FormAsync(db, "INNY", "LODZKA STAL", null);
            form.RecId = other;
            var view = Assert.IsType<ViewResult>(await controller.Edit(other, form));
            Assert.Contains(Assert.IsType<CustTableVM>(view.Model).Duplicates, d => d.RecId == steel);
        }
        await using (var app = db.NewApp())
        {
            Assert.Equal("Inny Klient", (await app.CustTables.AsNoTracking().SingleAsync(c => c.RecId == other)).CustName);
            var controller = new CustTablesController(app, Mapper(), new FixedCompanyContext("DEV1"));
            // Kartoteka „LS” ma dziś duplikat NIP-u („NEW”), ale edycja bez zmiany nazwy i NIP-u zapisuje się bez pytania.
            var form = await FormAsync(db, "LS", "Łódzka Stal Sp. z o.o.", "1234567890");
            (form.RecId, form.City) = (steel, "Łódź");
            Assert.IsType<RedirectToActionResult>(await controller.Edit(steel, form));
        }
        await using var read = db.NewApp();
        var aliases = new[] { "INNY", "LS", "NEW", "UNQ" };
        Assert.Equal(aliases, (await read.CustTables.Where(c => c.DataAreaId == "DEV1" && aliases.Contains(c.CustAlias)).Select(c => c.CustAlias).ToListAsync()).Order());
        Assert.Equal("Łódź", (await read.CustTables.AsNoTracking().SingleAsync(c => c.RecId == steel)).City);
    }
}
