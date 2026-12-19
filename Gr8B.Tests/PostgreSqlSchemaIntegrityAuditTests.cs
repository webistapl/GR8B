using Gr8B.Companies;
using Gr8B.Controllers;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// US-006 / TSK-011: audyt całego zmigrowanego schematu na rzeczywistym PostgreSQL, a nie tylko kolejnych wycinków.
/// (1) każdy FK między tabelami spółkowymi zawiera DataAreaId, (2) kolumny FK nie mają zastępczych wartości
/// domyślnych (id=0/1), (3) encje spółkowe edytowane formularzem mają token współbieżności.
/// </summary>
public class PostgreSqlSchemaIntegrityAuditTests
{
    /// <summary>
    /// Encje spółkowe bez edycji w aplikacji: dzienniki, migawki i operacje tylko do dopisywania oraz słownik etapów szansy
    /// (aplikacja go tylko czyta). Wydana wersja oferty jest niezmienną migawką; jedyny zapis po wydaniu (odnotowanie
    /// przekazania) to jednorazowa aktualizacja warunkowa WHERE "HandoverDate" IS NULL, więc nie nadpisuje równoległej zmiany.
    /// Nie potrzebują tokenu; nowy ekran edycji wymaga usunięcia wpisu i dodania wersji.
    /// </summary>
    private static readonly HashSet<string> AppendOnly =
    [
        nameof(CrmOpportunityStageHistory), nameof(NumberSequence), nameof(SalesFulfillmentReversal), nameof(SalesOrderStatusChange),
        nameof(SalesOrderRemainderCancellation), nameof(SalesOrderConfirmation), nameof(SalesOrderConfirmationLine),
        nameof(SalesFulfillmentLine), nameof(SettlementDraftLine), nameof(SalesInvoiceLine), nameof(SalesQuotationLine),
        nameof(DocumentCreateOperation), nameof(CrmOpportunityStageTable),
        nameof(SalesQuotationStatusChange), nameof(SalesQuotationVersion), nameof(SalesQuotationVersionLine),
        nameof(ProductionOperationReport), nameof(ProductionReportReversal), nameof(ProjectPhaseChange)
    ];

    // Wzorce są wersjonowane, unikalny klucz wersji i transakcja chronią wyłączenie poprzedniego wzorca.
    // Decyzja o zgłoszeniu wyniku jest jednorazowa i serializowana blokadą zlecenia.
    private static readonly HashSet<string> SerializedTransitions = [nameof(ProductionTemplate), nameof(ProductionOutputReport)];

    private static async Task<List<string>> QueryAsync(string connection, string sql)
    {
        await using var c = new NpgsqlConnection(connection);
        await c.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, c);
        await using var r = await cmd.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await r.ReadAsync()) rows.Add(r.GetString(0));
        return rows;
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Migrated_schema_has_company_scoped_foreign_keys_and_no_placeholder_defaults(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);

        var crossCompany = await QueryAsync(db.ConnectionString, """
            WITH owned AS (SELECT table_name FROM information_schema.columns WHERE table_schema = 'erp' AND column_name = 'DataAreaId'),
                 fk AS (SELECT c.conname, cl.relname AS child, pcl.relname AS parent,
                               array(SELECT a.attname::text FROM unnest(c.conkey) k JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = k) AS cols
                        FROM pg_constraint c JOIN pg_class cl ON cl.oid = c.conrelid JOIN pg_class pcl ON pcl.oid = c.confrelid
                        JOIN pg_namespace n ON n.oid = cl.relnamespace WHERE c.contype = 'f' AND n.nspname = 'erp')
            SELECT child || ' -> ' || parent || ' (' || conname || ')' FROM fk
            WHERE child IN (SELECT table_name FROM owned) AND parent IN (SELECT table_name FROM owned) AND parent <> 'Company'
              AND NOT ('DataAreaId' = ANY (cols))
            ORDER BY 1
            """);
        Assert.True(crossCompany.Count == 0, "FK między tabelami spółkowymi bez DataAreaId: " + string.Join("; ", crossCompany));

        var defaults = await QueryAsync(db.ConnectionString, """
            SELECT DISTINCT cl.relname || '.' || a.attname
            FROM pg_constraint c JOIN pg_class cl ON cl.oid = c.conrelid JOIN pg_namespace n ON n.oid = cl.relnamespace
            JOIN unnest(c.conkey) k ON true JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = k
            JOIN pg_attrdef d ON d.adrelid = c.conrelid AND d.adnum = k
            WHERE c.contype = 'f' AND n.nspname = 'erp' AND a.attname <> 'DataAreaId'
            ORDER BY 1
            """);
        Assert.True(defaults.Count == 0, "Kolumny FK z zastępczą wartością domyślną: " + string.Join("; ", defaults));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Company_owned_editable_entities_have_a_concurrency_token(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await using var app = db.NewApp();
        var missing = app.Model.GetEntityTypes()
            .Where(t => typeof(ICompanyOwned).IsAssignableFrom(t.ClrType) && !AppendOnly.Contains(t.ClrType.Name) && !SerializedTransitions.Contains(t.ClrType.Name))
            .Where(t => !t.GetProperties().Any(p => p.IsConcurrencyToken))
            .Select(t => t.ClrType.Name).Order().ToList();
        Assert.True(missing.Count == 0, "Encje spółkowe bez tokenu współbieżności: " + string.Join(", ", missing));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parent_project_and_quotation_order_must_belong_to_the_same_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var foreignProject = await db.AddProjectAsync("DEV2", "P-DEV2", f.Cust2);
        var ownChild = await db.AddProjectAsync("DEV1", "P-CHILD", f.Cust1);
        var foreignOrder = await db.AddOrderAsync("DEV2", "SO-DEV2", f.Cust2, null, await db.AddEmployeeAsync());
        var quotation = await db.AddQuotationAsync("DEV1", "SQ-1", f.Cust1, null);

        // Baza: obce powiązania odrzucone złożonym FK (23503), także przy bezpośrednim zapisie z pominięciem aplikacji.
        await using (var sql = new NpgsqlConnection(db.ConnectionString))
        {
            await sql.OpenAsync();
            async Task<PostgresException> Rejected(string text) =>
                await Assert.ThrowsAsync<PostgresException>(() => new NpgsqlCommand(text, sql).ExecuteNonQueryAsync());
            var parent = await Rejected($"""UPDATE erp."ProjTable" SET "ParentProjId" = {foreignProject} WHERE "RecId" = {ownChild}""");
            Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_ProjTable_ParentProj"), (parent.SqlState, parent.ConstraintName));
            var order = await Rejected($"""UPDATE erp."SalesQuotationTable" SET "SalesOrderId" = {foreignOrder} WHERE "RecId" = {quotation}""");
            Assert.Equal((PostgresErrorCodes.ForeignKeyViolation, "FK_SalesQuotationTable_SalesOrder"), (order.SqlState, order.ConstraintName));
            // Nieistniejący rekord: brak sieroty.
            var missing = await Rejected($"""UPDATE erp."ProjTable" SET "ParentProjId" = 999999 WHERE "RecId" = {ownChild}""");
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, missing.SqlState);
        }

        // Aplikacja: formularz edycji projektu z projektem nadrzędnym innej spółki lub samym sobą wraca z błędem pola.
        var mapper = new AutoMapper.MapperConfiguration(cfg => cfg.AddProfile<Gr8B.Mapping.MappingProfile>(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        foreach (var parent in new[] { foreignProject, ownChild })
        {
            var userContext = new Gr8B.Engine.UserContextService(new Microsoft.AspNetCore.Http.HttpContextAccessor(), new NoEmployeeLinks());
            await using var app = db.NewApp(userContext);
            var entity = await app.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == ownChild);
            var model = mapper.Map<ProjTableVM>(entity);
            model.ParentProjId = parent;
            var controller = new ProjTablesController(app, new Gr8B.Engine.NumberSequenceService(app), mapper, userContext, new FixedCompanyContext("DEV1"));
            var result = await controller.Edit(ownChild, model);
            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey(nameof(ProjTableVM.ParentProjId)));
        }
        await using (var verify = db.NewApp())
            Assert.Null((await verify.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == ownChild)).ParentProjId);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Second_edit_of_the_same_project_version_is_a_controlled_conflict(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var project = await db.AddProjectAsync("DEV1", "P-EDIT", f.Cust1);
        var mapper = new AutoMapper.MapperConfiguration(cfg => cfg.AddProfile<Gr8B.Mapping.MappingProfile>(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var userContext = new Gr8B.Engine.UserContextService(new Microsoft.AspNetCore.Http.HttpContextAccessor(), new NoEmployeeLinks());

        // Dwa formularze otwarte na tej samej wersji.
        ProjTableVM first, second;
        await using (var app = db.NewApp())
        {
            var entity = await app.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == project);
            (first, second) = (mapper.Map<ProjTableVM>(entity), mapper.Map<ProjTableVM>(entity));
            Assert.Equal(entity.Version, first.Version);
        }
        first.Notes = "Pierwsza zmiana";
        second.Notes = "Druga zmiana";

        await using (var app = db.NewApp(userContext))
        {
            using var scope = userContext.BeginScope(new Gr8B.Engine.Actor("editor-one", "editor-one"), null);
            var controller = new ProjTablesController(app, new Gr8B.Engine.NumberSequenceService(app), mapper, userContext, new FixedCompanyContext("DEV1"));
            Assert.IsType<RedirectToActionResult>(await controller.Edit(project, first));
        }
        await using (var app = db.NewApp(userContext))
        {
            using var scope = userContext.BeginScope(new Gr8B.Engine.Actor("editor-two", "editor-two"), null);
            var controller = new ProjTablesController(app, new Gr8B.Engine.NumberSequenceService(app), mapper, userContext, new FixedCompanyContext("DEV1"));
            var conflict = Assert.IsType<ViewResult>(await controller.Edit(project, second));
            Assert.Equal(409, conflict.StatusCode);
        }
        await using var read = db.NewApp();
        Assert.Equal("Pierwsza zmiana", (await read.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == project)).Notes);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Upgrade_stops_on_cross_company_links_without_changing_data(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        var foreignProject = await db.AddProjectAsync("DEV2", "P-DEV2", f.Cust2);
        var ownChild = await db.AddProjectAsync("DEV1", "P-CHILD", f.Cust1);
        const string target = "CompanyScopedParentAndQuotationOrder";
        string previous;
        await using (var app = db.NewApp())
        {
            var all = app.Database.GetMigrations().ToList();
            previous = all[all.FindIndex(m => m.EndsWith("_" + target)) - 1];
            await app.GetService<IMigrator>().MigrateAsync(previous);
        }
        await using var sql = new NpgsqlConnection(db.ConnectionString);
        await sql.OpenAsync();
        await new NpgsqlCommand($"""UPDATE erp."ProjTable" SET "ParentProjId" = {foreignProject} WHERE "RecId" = {ownChild}""", sql).ExecuteNonQueryAsync();

        await using (var app = db.NewApp())
        {
            var pg = Assert.IsType<PostgresException>(await Assert.ThrowsAnyAsync<Exception>(() => app.Database.MigrateAsync()));
            Assert.Equal("P0001", pg.SqlState);
            Assert.Equal("Projekty z projektem nadrzednym innej spolki: 1; oferty z zamowieniem innej spolki: 0. "
                         + "Popraw te dane przed migracja CompanyScopedParentAndQuotationOrder.", pg.MessageText);
        }
        await using (var app = db.NewApp())
        {
            var applied = (await app.Database.GetAppliedMigrationsAsync()).ToList();
            Assert.DoesNotContain(applied, m => m.EndsWith("_" + target));
            Assert.Equal(foreignProject, (await app.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == ownChild)).ParentProjId);
        }

        await new NpgsqlCommand($"""UPDATE erp."ProjTable" SET "ParentProjId" = NULL WHERE "RecId" = {ownChild}""", sql).ExecuteNonQueryAsync();
        await using (var app = db.NewApp())
        {
            await app.Database.MigrateAsync();
            Assert.Empty(await app.Database.GetPendingMigrationsAsync());
        }
    }
}
