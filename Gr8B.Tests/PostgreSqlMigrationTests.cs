using Gr8B.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Gr8B.Tests;

public sealed class PostgreSqlTheoryAttribute : TheoryAttribute
{
    public PostgreSqlTheoryAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GR8B_POSTGRES_TEST_A"))
            || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GR8B_POSTGRES_TEST_B")))
            Skip = "Two disposable PostgreSQL instances are required; see the PostgreSQL CI job.";
    }
}

public class PostgreSqlMigrationTests
{
    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [InlineData("GR8B_POSTGRES_TEST_B")]
    [Trait("Category", "PostgreSQL")]
    public async Task Empty_database_can_be_recreated_with_disjoint_contexts_and_exact_roundtrips(string variable)
    {
        var connection = Environment.GetEnvironmentVariable(variable)!;
        var cs = new NpgsqlConnectionStringBuilder(connection);
        Assert.Contains(cs.Host, new[] { "localhost", "127.0.0.1" });
        Assert.StartsWith("gr8b_", cs.Database!);
        await using var app = PostgreSqlModelTests.App(connection);
        await using var auth = PostgreSqlModelTests.Auth(connection);
        // Never delete an operator database. Refuse an instance with any applied migrations.
        Assert.Empty(await app.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await auth.Database.GetAppliedMigrationsAsync());
        await auth.Database.MigrateAsync();
        await app.Database.MigrateAsync();
        await auth.Database.MigrateAsync();
        await app.Database.MigrateAsync();
        Assert.Single(await auth.Database.GetAppliedMigrationsAsync());
        Assert.Single(await app.Database.GetAppliedMigrationsAsync());
        Assert.False(auth.Database.HasPendingModelChanges());
        Assert.False(app.Database.HasPendingModelChanges());

        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        async Task<long> Count(string sql) => (long)(await new NpgsqlCommand(sql, db).ExecuteScalarAsync())!;
        Assert.Equal(7, await Count("SELECT count(*) FROM information_schema.tables WHERE table_schema='auth' AND table_name <> '__EFMigrationsHistory'"));
        Assert.True(await Count("SELECT count(*) FROM information_schema.table_constraints WHERE constraint_schema='erp' AND constraint_type='FOREIGN KEY'") > 0);
        Assert.True(await Count("SELECT count(*) FROM pg_indexes WHERE schemaname='erp'") > 0);
        Assert.Equal(0, await Count("SELECT count(*) FROM information_schema.tables WHERE table_schema='erp' AND table_name IN ('AspNetUsers','NumberSequnces','SalesOpportunities','CustInvoiceTable_DEL')"));

        Assert.Equal(4, await Count("SELECT count(*) FROM information_schema.columns WHERE table_schema='erp' AND (table_name, column_name) IN (('PurchOrderLine','QtyOrdered'),('PurchOrderLine','QtyRecieved'),('InventTable','PackQty'),('InventTable','PalletQty')) AND data_type='numeric' AND numeric_precision=18 AND numeric_scale=4"));

        auth.Roles.Add(new IdentityRole("MigrationRoundTrip"));
        await auth.SaveChangesAsync();
        // Rolling back erp must not touch auth, even though both use the same physical database.
        await app.GetService<IMigrator>().MigrateAsync("0");
        Assert.Single(await auth.Roles.ToListAsync());
        await app.Database.MigrateAsync();

        var utc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var employee = new Employee { EmployeeCode = "MIGRATION-TEST", FirstName = "Schema", LastName = "Probe",
            HireDate = new DateOnly(2026, 1, 2), CreatedDate = utc, IsActive = true };
        var tax = new TaxGroup { TaxGroupCode = "TEST", TaxGroupName = "Round trip fixture", TaxType = "TEST",
            TaxRate = 17.25m, CreatedDateTime = utc };
        app.Employees.Add(employee);
        app.TaxGroups.Add(tax);
        await app.SaveChangesAsync();
        app.ChangeTracker.Clear();
        var stored = await app.Employees.SingleAsync();
        Assert.Equal(employee.HireDate, stored.HireDate);
        Assert.Equal(utc, stored.CreatedDate);
        Assert.Equal(DateTimeKind.Utc, stored.CreatedDate.Kind);
        Assert.Equal("Probe, Schema", stored.FullName);
        Assert.Equal(17.25m, (await app.TaxGroups.SingleAsync()).TaxRate);
        // A real FK must reject a missing parent; successful SQL generation alone cannot prove this.
        app.Employees.Add(new Employee { EmployeeCode = "INVALID-FK", FirstName = "Schema", LastName = "Probe",
            HireDate = employee.HireDate, CreatedDate = utc, LocationId = long.MaxValue });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
        app.ChangeTracker.Clear();
        _ = await app.SalesOrders.Include(x => x.Cust).Include(x => x.Proj).ToListAsync();
        _ = await app.SalesQuotationTables.Include(x => x.CreatedByNavigation).ToListAsync();
        // Rolling back auth must not remove or alter the business row.
        await auth.GetService<IMigrator>().MigrateAsync("0");
        Assert.Equal(1, await app.Employees.CountAsync());
        await auth.Database.MigrateAsync();
        Assert.Empty(await auth.Users.ToListAsync());
    }
}
