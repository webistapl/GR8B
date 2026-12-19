using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// TSK-015 / US-008: kolumny wskazujące słownik nie mają w bazie domyślnego RecId. Brak wyboru kończy się jawnym
/// błędem (NOT NULL / FK) albo pustą wartością, zamiast cichego przypisania pierwszego wiersza słownika.
/// </summary>
public class PostgreSqlDictionaryDefaultsTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Dictionary_columns_have_no_default_record_id(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        await db.EnsureOrderFixturesAsync();

        await using (var app = db.NewApp())
        {
            var defaults = await app.Database.SqlQueryRaw<string>("""
                SELECT table_name || '.' || column_name AS "Value" FROM information_schema.columns
                WHERE table_schema = 'erp' AND column_default IS NOT NULL
                  AND (table_name, column_name) IN (('CustTable','CustomerTypeId'), ('SalesOrder','OrderTypeId'),
                                                    ('SalesQuotationTable','SalesQuotationStatus'), ('ProjTable','ProjPriority'))
                """).ToListAsync();
            Assert.Empty(defaults);
        }

        // Klient i zamówienie bez wskazanego słownika: baza odrzuca zapis (dawniej dostawały RecId=1).
        await using (var app = db.NewApp())
        {
            var ex = await Assert.ThrowsAsync<PostgresException>(() => app.Database.ExecuteSqlRawAsync(
                "INSERT INTO erp.\"CustTable\" (\"DataAreaId\", \"CustAlias\", \"CustName\") VALUES ('DEV1', 'NOTYPE', 'Bez rodzaju')"));
            Assert.Equal(PostgresErrorCodes.NotNullViolation, ex.SqlState);
            ex = await Assert.ThrowsAsync<PostgresException>(() => app.Database.ExecuteSqlRawAsync(
                "INSERT INTO erp.\"SalesOrder\" (\"DataAreaId\", \"SalesOrderId\", \"SalesOrderStatus\", \"CustId\") VALUES ('DEV1', 'SO-NT', {0}, {1})",
                db.OrderStatus, f.Cust1));
            Assert.Equal(PostgresErrorCodes.NotNullViolation, ex.SqlState);
        }

        // Projekt bez priorytetu zapisuje się z pustym priorytetem (dawniej 0 łamało FK).
        await using (var app = db.NewApp())
        {
            var project = new ProjTable { DataAreaId = "DEV1", ProjId = "NOPRIO", ProjName = "Bez priorytetu", CreatedDate = DateTime.UtcNow, CustId = f.Cust1 };
            app.ProjTables.Add(project);
            await app.SaveChangesAsync();
            Assert.Null((await app.ProjTables.AsNoTracking().SingleAsync(p => p.RecId == project.RecId)).ProjPriority);
        }
    }
}
