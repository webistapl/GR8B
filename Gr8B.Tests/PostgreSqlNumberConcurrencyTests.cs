using Gr8B.Engine;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>TSK-014 na PostgreSQL: równoległe nadawanie numerów bez kolizji, reset, ponowienia i jawnie dopuszczone luki.</summary>
public class PostgreSqlNumberConcurrencyTests
{
    private static NumberSequence Sequence(string company, string code, string format = "PRJ-{####}", bool reset = false, DateTime? lastReset = null)
        => new() { DataAreaId = company, Code = code, Format = format, NextNumber = 1, ResetAnnually = reset,
                   LastReset = lastReset ?? DateTime.UtcNow, CreatedDateTime = DateTime.UtcNow };

    private static async Task<string> NextAsync(PostgreSqlCompanyKeysTests.TemporaryDb db, string code, string company, FailingReservationService? flaky = null)
    {
        await using var app = db.NewApp();
        return await (flaky?.Bind(app) ?? new NumberSequenceService(app)).GetNextNumberAsync(code, company, 1);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Parallel_callers_get_unique_gapless_numbers_per_company(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        await using (var seed = db.NewApp())
        {
            seed.NumberSequences.AddRange(Sequence("DEV1", "PRJ"), Sequence("DEV2", "PRJ"));
            await seed.SaveChangesAsync();
        }

        const int perCompany = 20;
        var calls = Enumerable.Range(0, perCompany).SelectMany(_ => new[] { "DEV1", "DEV2" })
            .Select(company => Task.Run(async () => (company, number: await NextAsync(db, "PRJ", company)))).ToArray();
        var results = await Task.WhenAll(calls);

        foreach (var company in new[] { "DEV1", "DEV2" })
        {
            var numbers = results.Where(r => r.company == company).Select(r => r.number).OrderBy(n => n).ToArray();
            Assert.Equal(Enumerable.Range(1, perCompany).Select(i => $"PRJ-{i:D4}").ToArray(), numbers);
        }
        await using var verify = db.NewApp();
        Assert.All(await verify.NumberSequences.ToListAsync(), s => Assert.Equal(perCompany + 1, s.NextNumber));
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Annual_reset_under_parallel_load_happens_once(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        await using (var seed = db.NewApp())
        {
            var s = Sequence("DEV1", "OLD", "OLD-{yyyy}-{###}", true, new DateTime(2020, 5, 1, 0, 0, 0, DateTimeKind.Utc));
            s.NextNumber = 777;
            seed.NumberSequences.Add(s);
            await seed.SaveChangesAsync();
        }

        var numbers = (await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(() => NextAsync(db, "OLD", "DEV1"))))).OrderBy(n => n).ToArray();
        var year = DateTime.UtcNow.Year;
        Assert.Equal(Enumerable.Range(1, 12).Select(i => $"OLD-{year}-{i:D3}").ToArray(), numbers); // jeden reset, bez duplikatów 001
        await using var verify = db.NewApp();
        Assert.Equal(13, (await verify.NumberSequences.SingleAsync()).NextNumber);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Transient_serialization_failure_is_retried_and_a_lost_response_leaves_an_allowed_gap(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        await using (var seed = db.NewApp())
        {
            seed.NumberSequences.Add(Sequence("DEV1", "PRJ"));
            await seed.SaveChangesAsync();
        }

        // Dwie chwilowe awarie 40001 / 40P01 przed zapisem: ponowienie kończy się numerem 1 i brakiem luki.
        var flaky = new FailingReservationService(PostgresErrorCodes.SerializationFailure, PostgresErrorCodes.DeadlockDetected);
        Assert.Equal("PRJ-0001", await NextAsync(db, "PRJ", "DEV1", flaky));
        Assert.Equal(3, flaky.Calls);

        // Trwała awaria: błąd wraca do wywołującego po ograniczonej liczbie prób, licznik się nie zmienia.
        var broken = new FailingReservationService(Enumerable.Repeat(PostgresErrorCodes.SerializationFailure, 100).ToArray());
        var ex = await Assert.ThrowsAnyAsync<Exception>(() => NextAsync(db, "PRJ", "DEV1", broken));
        Assert.True(NumberSequenceService.IsTransient(ex));
        Assert.Equal(NumberSequenceService.MaxAttempts, broken.Calls);
        await using (var read = db.NewApp())
            Assert.Equal(2, (await read.NumberSequences.SingleAsync()).NextNumber);

        // Utracona odpowiedź: numer został zużyty (zatwierdzony), a ponowienie żądania dostaje kolejny: luka jest dopuszczona.
        var lost = await NextAsync(db, "PRJ", "DEV1");
        Assert.Equal("PRJ-0002", lost);
        Assert.Equal("PRJ-0003", await NextAsync(db, "PRJ", "DEV1"));

        // Błąd inny niż chwilowy nie jest ponawiany.
        var fatal = new FailingReservationService("23514");
        await Assert.ThrowsAnyAsync<Exception>(() => NextAsync(db, "PRJ", "DEV1", fatal));
        Assert.Equal(1, fatal.Calls);
    }

    /// <summary>Wstrzykuje błędy PostgreSQL po UPDATE, przed zatwierdzeniem: kolejne kody z listy, po jej wyczerpaniu rezerwacja przechodzi.</summary>
    internal sealed class FailingReservationService
    {
        private readonly Queue<string> _codes;
        public int Calls;
        public FailingReservationService(params string[] codes) => _codes = new Queue<string>(codes);
        public NumberSequenceService Bind(AppDbContext app) => new Service(app, this);

        private sealed class Service : NumberSequenceService
        {
            private readonly FailingReservationService _owner;
            public Service(AppDbContext app, FailingReservationService owner) : base(app) => _owner = owner;
            protected override Task BeforeCommitAsync(int attempt, CancellationToken ct)
            {
                Interlocked.Increment(ref _owner.Calls);
                if (_owner._codes.Count > 0)
                    throw new PostgresException("injected", "ERROR", "ERROR", _owner._codes.Dequeue());
                return Task.CompletedTask;
            }
        }
    }
}