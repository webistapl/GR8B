using Gr8B.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Gr8B.Tests;

/// <summary>
/// TSK-059: gotowość nie może zgłosić sukcesu na bazie, której historia migracji różni się
/// od migracji obrazu. Kontrola działa na roli z uprawnieniami jak gr8b_runtime (bez DDL).
/// </summary>
public class PostgreSqlReadinessTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Readiness_requires_the_exact_migration_history_of_the_image_without_ddl(string variable)
    {
        var server = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(variable)!);
        Assert.Contains(server.Host, new[] { "localhost", "127.0.0.1" });
        Assert.StartsWith("gr8b_", server.Database!);
        var suffix = Guid.NewGuid().ToString("N");
        var database = "gr8b_ready_" + suffix;
        var role = "gr8b_ready_runtime_" + suffix;
        var owner = new NpgsqlConnectionStringBuilder(server.ConnectionString) { Database = database }.ConnectionString;
        var runtime = new NpgsqlConnectionStringBuilder(owner) { Username = role }.ConnectionString;

        await using var admin = new NpgsqlConnection(server.ConnectionString);
        await admin.OpenAsync();
        await Exec(admin, $"CREATE DATABASE \"{database}\"");
        await Exec(admin, $"CREATE ROLE \"{role}\" LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE");
        try
        {
            await using (var db = new NpgsqlConnection(owner))
            {
                await db.OpenAsync();
                // Jak deploy/staging/init-db.sh: schematy należą do właściciela migracji,
                // rola aplikacji ma tylko dostęp do danych.
                await Exec(db, $"""
                    REVOKE CREATE ON SCHEMA public FROM PUBLIC;
                    CREATE SCHEMA auth; CREATE SCHEMA erp;
                    GRANT USAGE ON SCHEMA auth, erp TO "{role}";
                    ALTER DEFAULT PRIVILEGES IN SCHEMA auth, erp GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO "{role}";
                    ALTER DEFAULT PRIVILEGES IN SCHEMA auth, erp GRANT USAGE, SELECT ON SEQUENCES TO "{role}";
                    """);
            }

            // Pusta baza: niegotowa, a kontrola (nawet z prawami właściciela) niczego nie tworzy.
            var empty = await EvaluateAsync(owner);
            Assert.Equal(HealthStatus.Unhealthy, empty.Status);
            Assert.Contains("Schemat auth: brak", empty.Description);
            Assert.Contains("Schemat erp: brak", empty.Description);
            Assert.Equal(0L, await Scalar(owner, """SELECT count(*) FROM pg_tables WHERE schemaname IN ('auth','erp')"""));

            // Stara baza: auth aktualne, erp bez ostatniej migracji obrazu.
            string lastErp;
            await using (var auth = PostgreSqlModelTests.Auth(owner))
                await auth.Database.MigrateAsync();
            await using (var app = PostgreSqlModelTests.App(owner))
            {
                var all = app.Database.GetMigrations().ToList();
                lastErp = all[^1];
                await app.GetService<IMigrator>().MigrateAsync(all[^2]);
            }
            var stale = await EvaluateAsync(runtime);
            Assert.Equal(HealthStatus.Unhealthy, stale.Status);
            Assert.Equal($"Schemat erp: brak 1 migracji obrazu (pierwsza: {lastErp}).", stale.Description);

            // Po aktualizacji przez właściciela gotowość przechodzi na roli bez DDL.
            await using (var app = PostgreSqlModelTests.App(owner))
                await app.Database.MigrateAsync();
            var current = await EvaluateAsync(runtime);
            Assert.Equal(HealthStatus.Healthy, current.Status);

            // Baza nowsza niż obraz (np. powrót do starszego obrazu bez zgodności schematu): niegotowa.
            await Exec(owner, """INSERT INTO erp."__EFMigrationsHistory" ("MigrationId","ProductVersion") VALUES ('29991231000000_FromNewerImage','10.0.0')""");
            var newer = await EvaluateAsync(runtime);
            Assert.Equal(HealthStatus.Unhealthy, newer.Status);
            Assert.Equal("Schemat erp: 1 migracji nieznanych obrazowi (np. 29991231000000_FromNewerImage).", newer.Description);
            await Exec(owner, """DELETE FROM erp."__EFMigrationsHistory" WHERE "MigrationId" = '29991231000000_FromNewerImage'""");

            // Brak migracji auth jest wykrywany niezależnie od erp.
            var firstAuth = await Scalar<string>(owner, """SELECT min("MigrationId") FROM auth."__EFMigrationsHistory" """);
            await Exec(owner, $"""DELETE FROM auth."__EFMigrationsHistory" WHERE "MigrationId" = '{firstAuth}'""");
            var authStale = await EvaluateAsync(runtime);
            Assert.Equal(HealthStatus.Unhealthy, authStale.Status);
            Assert.Equal($"Schemat auth: brak 1 migracji obrazu (pierwsza: {firstAuth}).", authStale.Description);

            // Rola aplikacji nie może zmienić historii ani schematu, więc nie „naprawi” gotowości sama.
            await Assert.ThrowsAsync<PostgresException>(() => Exec(runtime, "CREATE TABLE erp.ready_probe (id int)"));
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await Exec(admin, $"DROP DATABASE IF EXISTS \"{database}\" WITH (FORCE)");
            await Exec(admin, $"DROP ROLE IF EXISTS \"{role}\"");
        }
    }

    private static async Task<HealthCheckResult> EvaluateAsync(string connection)
    {
        await using var auth = PostgreSqlModelTests.Auth(connection);
        await using var app = PostgreSqlModelTests.App(connection);
        return await DatabaseReadinessCheck.EvaluateAsync(auth, app);
    }

    private static async Task Exec(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task Exec(string connection, string sql)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await Exec(db, sql);
    }

    private static async Task<long> Scalar(string connection, string sql) => await Scalar<long>(connection, sql);

    private static async Task<T> Scalar<T>(string connection, string sql)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        return (T)(await command.ExecuteScalarAsync())!;
    }
}
