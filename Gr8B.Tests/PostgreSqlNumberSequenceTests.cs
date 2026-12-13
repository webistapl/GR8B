using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>TSK-013 na PostgreSQL: numerator jest parą (spółka, kod), bez numeratora zastępczego, z ograniczeniami bazy.</summary>
public class PostgreSqlNumberSequenceTests
{
    private static NumberSequence Sequence(string company, string code, string format = "PRJ-{####}", int next = 1, bool reset = false, DateTime? lastReset = null)
        => new() { DataAreaId = company, Code = code, Format = format, NextNumber = next, ResetAnnually = reset,
                   LastReset = lastReset ?? DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow };

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Numbers_are_independent_per_company_and_never_fall_back(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        await using (var seed = db.NewApp())
        {
            seed.NumberSequences.AddRange(Sequence("DEV1", "PRJ"), Sequence("DEV2", "PRJ", "PRJ-{####}", 50), Sequence("DEV1", "SQ", "SQ/{yyyy}/{###}"));
            await seed.SaveChangesAsync();
        }

        async Task<string> Next(string code, string company)
        {
            await using var app = db.NewApp();
            return await new NumberSequenceService(app).GetNextNumberAsync(code, company, 1);
        }

        Assert.Equal("PRJ-0001", await Next("PRJ", "DEV1"));
        Assert.Equal("PRJ-0002", await Next("PRJ", "DEV1"));
        Assert.Equal("PRJ-0050", await Next("PRJ", "DEV2"));
        Assert.Equal($"SQ/{DateTime.UtcNow.Year}/001", await Next("SQ", "DEV1"));

        // Brak numeratora spółki to błąd konfiguracji, nie numerator innej spółki ani stała "ESL".
        await Assert.ThrowsAsync<NumberSequenceException>(() => Next("SQ", "DEV2"));
        await Assert.ThrowsAsync<NumberSequenceException>(() => Next("PRJ", "ESL"));
        await Assert.ThrowsAsync<NumberSequenceException>(() => Next("PRJ", ""));
        await using var verify = db.NewApp();
        Assert.Equal(3, (await verify.NumberSequences.SingleAsync(n => n.DataAreaId == "DEV1" && n.Code == "PRJ")).NextNumber);
        Assert.Equal(51, (await verify.NumberSequences.SingleAsync(n => n.DataAreaId == "DEV2" && n.Code == "PRJ")).NextNumber);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Annual_reset_restarts_the_counter_and_requires_a_year_in_the_format(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        await using (var seed = db.NewApp())
        {
            seed.NumberSequences.AddRange(
                Sequence("DEV1", "OLD", "OLD-{yyyy}-{####}", 41, true, new DateTime(2020, 5, 1, 0, 0, 0, DateTimeKind.Utc)),
                Sequence("DEV1", "FLAT", "FLAT-{####}", 9, true, new DateTime(2020, 5, 1, 0, 0, 0, DateTimeKind.Utc)));
            await seed.SaveChangesAsync();
        }

        await using (var app = db.NewApp())
            Assert.Equal($"OLD-{DateTime.UtcNow.Year}-0001", await new NumberSequenceService(app).GetNextNumberAsync("OLD", "DEV1", 1));
        // Reset roczny bez roku w formacie dałby duplikaty po resecie: odrzucone, licznik bez zmian.
        await using (var app = db.NewApp())
            await Assert.ThrowsAsync<NumberSequenceException>(() => new NumberSequenceService(app).GetNextNumberAsync("FLAT", "DEV1", 1));
        await using var verify = db.NewApp();
        Assert.Equal(9, (await verify.NumberSequences.SingleAsync(n => n.Code == "FLAT")).NextNumber);
        Assert.Equal(2, (await verify.NumberSequences.SingleAsync(n => n.Code == "OLD")).NextNumber);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Database_enforces_unique_company_code_known_company_and_valid_values(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();

        async Task<PostgresException> Insert(NumberSequence s)
        {
            await using var app = db.NewApp();
            app.NumberSequences.Add(s);
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
            return (PostgresException)ex.InnerException!;
        }

        await using (var ok = db.NewApp())
        {
            ok.NumberSequences.Add(Sequence("DEV1", "PRJ"));
            ok.NumberSequences.Add(Sequence("DEV2", "PRJ")); // ten sam kod w innej spółce jest dozwolony
            await ok.SaveChangesAsync();
        }
        Assert.Equal("UQ_NumberSequence_Company_Code", (await Insert(Sequence("DEV1", "PRJ"))).ConstraintName);
        Assert.Equal("FK_NumberSequence_Company", (await Insert(Sequence("ESL", "SQ"))).ConstraintName);
        Assert.Equal("CK_NumberSequence_NextNumber", (await Insert(Sequence("DEV1", "ZERO", next: 0))).ConstraintName);
        Assert.Equal("CK_NumberSequence_Format", (await Insert(Sequence("DEV1", "NOCNT", "NOCOUNTER"))).ConstraintName);
    }
}