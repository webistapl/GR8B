using Gr8B.Controllers;
using Gr8B.Engine;
using Microsoft.AspNetCore.Http;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.AspNetCore.Mvc;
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
        Assert.Equal(45, (await app.Database.GetAppliedMigrationsAsync()).Count());
        // Nowa oferta wymaga jednego aktywnego domyślnego stanu ROB.
        var draft = await app.SalesQuotationStatuses.AsNoTracking().Where(s => s.StatusCode == "ROB").ToListAsync();
        Assert.Equal(("Robocza", true, true), (Assert.Single(draft).StatusName, draft[0].IsActive, draft[0].IsDefault));
        var confirmed = await app.SalesQuotationStatuses.AsNoTracking().Where(s => s.StatusCode == "POT").ToListAsync();
        Assert.Equal(("Potwierdzona", true, false), (Assert.Single(confirmed).StatusName, confirmed[0].IsActive, confirmed[0].IsDefault));
        var lost = await app.SalesQuotationStatuses.AsNoTracking().Where(s => s.StatusCode == "UTR").ToListAsync();
        Assert.Equal(("Utracona", true, false), (Assert.Single(lost).StatusName, lost[0].IsActive, lost[0].IsDefault));
        // TSK-020: wydanie wersji oferty wymaga stanu WYD; ponowna migracja nie dubluje wiersza.
        var released = await app.SalesQuotationStatuses.AsNoTracking().Where(s => s.StatusCode == "WYD").ToListAsync();
        Assert.Equal(("Wydana", true, false), (Assert.Single(released).StatusName, released[0].IsActive, released[0].IsDefault));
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
        // Event instants keep the time of day and Kind=Utc; two events on the same day must stay ordered.
        var first = new DateTime(2026, 3, 4, 8, 15, 0, DateTimeKind.Utc);
        var second = first.AddHours(9);
        app.AuditLogs.AddRange(
            new AuditLog { EntityId = 1, EntityType = "TimestampProbe", ChangeType = "A", ChangeDate = first, ChangedBy = 1 },
            new AuditLog { EntityId = 1, EntityType = "TimestampProbe", ChangeType = "B", ChangeDate = second, ChangedBy = 1 });
        await app.SaveChangesAsync();
        app.ChangeTracker.Clear();
        var events = await app.AuditLogs.Where(a => a.EntityType == "TimestampProbe").OrderBy(a => a.ChangeDate)
            .Select(a => a.ChangeDate).ToListAsync();
        Assert.Equal(new[] { first, second }, events);
        Assert.All(events, d => Assert.Equal(DateTimeKind.Utc, d.Kind));
        Assert.Equal(5, await Count("SELECT count(*) FROM information_schema.columns WHERE table_schema='erp' AND data_type='timestamp with time zone' AND (table_name, column_name) IN (('AuditLogs','ChangeDate'),('InvoiceAttachments','UploadedOn'),('ProjectAttachments','UploadedDate'),('WorkCard','LastUpdated'),('WorkCardStatusHistory','ChangeDate'))"));
        Assert.Equal(1, await Count("SELECT count(*) FROM information_schema.columns WHERE table_schema='erp' AND data_type='date' AND table_name='SalesQuotationTable' AND column_name='QuotationDate'"));

        // Existing product create/toggle paths write technical timestamps; Npgsql rejects Local DateTime.
        var currency = new CurrencyTable { CurrencyCode = "TST", CurrencyName = "Test", IsActive = true };
        var unit = new UnitTable { UnitId = "TST", UnitName = "Test", IsActive = true };
        var vendor = new VendTable { VendAlias = "TST", VendName = "Test vendor" };
        var group = new InventGroupTable { InventGroupAlias = "TST", InventGroupName = "Test group", IsActive = true };
        var type = new InventTypeTable { TypeCode = "TST", TypeName = "Test type", IsActive = true };
        app.AddRange(currency, unit, vendor, group, type);
        await app.SaveChangesAsync();
        // Wykonawca: konto Identity o nienumerycznym id (tekst) i odrębnie pracownik (RecId), bez HttpContext.
        var account = new Actor("9f1c2d3e-ab12-4c5d-8e9f-0a1b2c3d4e5f", "tester@example.test");
        var userContext = new UserContextService(new HttpContextAccessor(), new NoEmployeeLinks());
        using var actorScope = userContext.BeginScope(account, employee.RecId);
        await app.EnsureCompanyAsync("DEV1");
        var controller = new InventTablesController(app, null!, null!, userContext, new FixedCompanyContext("DEV1"));
        var created = await controller.Create(new InventCreateVM { Invent = new InventTableVM {
            ItemId = "TSK8-ITEM", ItemName = "Probe", IsActive = true, CurrencyId = currency.RecId, UnitId = unit.RecId,
            ItemKind = ItemKinds.Goods, FulfillmentMethod = FulfillmentMethods.Purchase,
            VendorId = vendor.RecId, InventGroupId = group.RecId, InventTypeId = type.RecId, PackQty = 1.2345m } });
        Assert.IsType<RedirectToActionResult>(created);
        app.ChangeTracker.Clear();
        var item = await app.InventTables.SingleAsync(i => i.ItemId == "TSK8-ITEM");
        Assert.Equal(DateTimeKind.Utc, item.CreatedDateTime!.Value.Kind);
        Assert.Equal(employee.RecId, item.CreatedBy);
        Assert.InRange(item.CreatedDateTime!.Value, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
        Assert.IsType<RedirectToActionResult>(await controller.ToggleStatus(item.RecId, item.Version));
        app.ChangeTracker.Clear();
        item = await app.InventTables.SingleAsync(i => i.ItemId == "TSK8-ITEM");
        Assert.False(item.IsActive);
        Assert.Equal(DateTimeKind.Utc, item.ModifiedDateTime!.Value.Kind);
        Assert.Equal(employee.RecId, item.ModifiedBy);
        var audit = await app.AuditLogs.SingleAsync(a => a.EntityType == "InventTable" && a.EntityId == item.RecId);
        Assert.Equal(DateTimeKind.Utc, audit.ChangeDate.Kind);
        Assert.Equal(employee.RecId, audit.ChangedBy);
        Assert.Equal(account.AccountId, audit.ChangedByAccountId);
        Assert.InRange(audit.ChangeDate, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
        // TSK-009: companies and memberships. DataAreaId is unique, a user has one membership row per company,
        // membership is a logical reference to auth (no FK across schemas) and revocation keeps the row.
        var company = new Company { DataAreaId = "TST1", CompanyName = "Test company", IsActive = true, CreatedDateTime = utc };
        app.Companies.Add(company);
        await app.SaveChangesAsync();
        app.CompanyMemberships.Add(new CompanyMembership { CompanyRecId = company.RecId, UserId = "not-an-existing-account", CreatedDateTime = utc });
        await app.SaveChangesAsync();
        // Duplikat kodu odrzuca baza (osobny kontekst: DataAreaId jest też kluczem alternatywnym śledzonym przez EF).
        await using (var duplicate = PostgreSqlModelTests.App(connection))
        {
            duplicate.Companies.Add(new Company { DataAreaId = "TST1", CompanyName = "Duplicate code", CreatedDateTime = utc });
            await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
        }
        app.ChangeTracker.Clear();
        app.CompanyMemberships.Add(new CompanyMembership { CompanyRecId = company.RecId, UserId = "not-an-existing-account", CreatedDateTime = utc });
        await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        app.ChangeTracker.Clear();
        app.CompanyMemberships.Add(new CompanyMembership { CompanyRecId = long.MaxValue, UserId = "orphan", CreatedDateTime = utc });
        await Assert.ThrowsAsync<DbUpdateException>(() => app.SaveChangesAsync());
        app.ChangeTracker.Clear();
        var revoked = await app.CompanyMemberships.SingleAsync();
        revoked.RevokedDateTime = DateTime.UtcNow;
        await app.SaveChangesAsync();
        app.ChangeTracker.Clear();
        Assert.Equal(DateTimeKind.Utc, (await app.CompanyMemberships.SingleAsync()).RevokedDateTime!.Value.Kind);
        Assert.Equal(0, await Count("SELECT count(*) FROM information_schema.table_constraints WHERE constraint_schema='erp' AND table_name='CompanyMembership' AND constraint_type='FOREIGN KEY' AND constraint_name <> 'FK_CompanyMembership_Company'"));
        // Rolling back auth must not remove or alter the business row.
        await auth.GetService<IMigrator>().MigrateAsync("0");
        Assert.Equal(1, await app.Employees.CountAsync());
        await auth.Database.MigrateAsync();
        Assert.Empty(await auth.Users.ToListAsync());
    }
}

/// <summary>Brak powiązań z pracownikami: wykonawca w testach jest podawany jawnie przez BeginScope.</summary>
internal sealed class NoEmployeeLinks : IEmployeeLinkStore
{
    public Task<IReadOnlyList<long>> FindActiveEmployeeIdsAsync(string accountId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<long>>(Array.Empty<long>());
}
