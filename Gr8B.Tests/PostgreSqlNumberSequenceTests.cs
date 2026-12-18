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

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Reservation_is_independent_of_the_callers_tracker_unsaved_changes_and_ambient_transaction(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        await db.SeedAsync();
        await using (var seed = db.NewApp())
        {
            seed.NumberSequences.Add(Sequence("DEV1", "PRJ"));
            await seed.SaveChangesAsync();
        }

        // Ten sam serwis i kontekst A, między wywołaniami zapis przez B: A nie widzi starego, śledzonego licznika (1,2,3, nie 1,2,2).
        await using var a = db.NewApp();
        var serviceA = new NumberSequenceService(a);
        Assert.Equal("PRJ-0001", await serviceA.GetNextNumberAsync("PRJ", "DEV1", 1));
        await using (var b = db.NewApp())
            Assert.Equal("PRJ-0002", await new NumberSequenceService(b).GetNextNumberAsync("PRJ", "DEV1", 1));
        _ = await a.NumberSequences.AsNoTracking().ToListAsync(); // dowolny odczyt w kontekście wywołującego
        Assert.Equal("PRJ-0003", await serviceA.GetNextNumberAsync("PRJ", "DEV1", 1));

        // Niezapisana zmiana dokumentu w kontekście wywołującego nie jest zatwierdzana ani gubiona przez nadanie numeru.
        var project = new ProjTable { DataAreaId = "DEV1", ProjId = "UNSAVED", ProjName = "Niezapisany", CreatedDate = DateTime.UtcNow };
        a.ProjTables.Add(project);
        Assert.Equal("PRJ-0004", await serviceA.GetNextNumberAsync("PRJ", "DEV1", 1));
        Assert.Equal(Microsoft.EntityFrameworkCore.EntityState.Added, a.Entry(project).State);
        await using (var verify = db.NewApp())
            Assert.False(await verify.ProjTables.AnyAsync(p => p.ProjId == "UNSAVED"));

        // Ambient TransactionScope (jak w serwisie faktury): numer jest zatwierdzony niezależnie, wycofanie dokumentu zostawia lukę.
        await using (var c = db.NewApp())
        {
            using (var scope = new System.Transactions.TransactionScope(System.Transactions.TransactionScopeAsyncFlowOption.Enabled))
            {
                _ = await c.Companies.AsNoTracking().CountAsync(); // połączenie kontekstu dołącza do ambient transakcji
                Assert.Equal("PRJ-0005", await new NumberSequenceService(c).GetNextNumberAsync("PRJ", "DEV1", 1));
                // brak scope.Complete(): dokument jest wycofywany
            }
        }
        await using var after = db.NewApp();
        Assert.Equal(6, (await after.NumberSequences.SingleAsync()).NextNumber);
    }

    [PostgreSqlTheory]
    [InlineData("GR8B_POSTGRES_TEST_A")]
    [Trait("Category", "PostgreSQL")]
    public async Task Sales_invoice_service_gets_its_number_inside_its_transaction_scope_and_rollback_leaves_a_gap(string variable)
    {
        await using var db = await PostgreSqlCompanyKeysTests.TemporaryDb.CreateAsync(variable);
        var f = await db.SeedAsync();
        long employee = await db.AddEmployeeAsync();
        long order1, order2, order3;
        await using (var seed = db.NewApp())
        {
            // Faktura ma własny numerator SI (FUN-10); numerator zamówień SO nie może być przez nią zużywany.
            seed.NumberSequences.AddRange(Sequence("DEV1", "SI", "SI-{####}"), Sequence("DEV1", "SO", "SO-{####}"));
            var status = new SalesOrderStatus { StatusId = 1, StatusCode = "NEW", StatusName = "New", IsActive = true, IsDefault = true };
            var type = new OrderTypeTable { TypeCode = "STD", TypeName = "Standard", IsActive = true };
            // Serwis faktury używa stałych identyfikatorów enumów (Draft/Unpaid/NotProcessed = 1): słowniki muszą mieć RecId 1.
            var invoiceStatus = new Gr8B.Models.InvoiceStatus { StatusCode = "DRAFT", StatusName = "Draft", IsActive = true, CreatedDateTime = DateTime.UtcNow };
            var paymentStatus = new Gr8B.Models.PaymentStatus { StatusCode = "UNPAID", StatusName = "Unpaid", IsActive = true, IsDefault = true, CreatedDateTime = DateTime.UtcNow };
            var compliance = new TaxCompliance { ComplianceCode = "NONE", ComplianceName = "Not processed", IsActive = true, CreatedDateTime = DateTime.UtcNow };
            seed.AddRange(status, type, invoiceStatus, paymentStatus, compliance);
            await seed.SaveChangesAsync();
            Assert.Equal(new long[] { 1, 1, 1 }, new[] { invoiceStatus.RecId, paymentStatus.RecId, compliance.RecId });
            SalesOrder Order(string id, long? currency) => new()
            {
                DataAreaId = "DEV1", SalesOrderId = id, CustId = f.Cust1, ProjId = f.Proj1, CurrencyCode = currency, SalesOrderStatus = status.RecId, OrderTypeId = type.RecId,
                SalesRepId = employee, CreatedDate = DateTime.UtcNow
            };
            var o1 = Order("ORD-1", db.Currency); var o2 = Order("ORD-2", null); var o3 = Order("ORD-3", db.Currency);
            seed.SalesOrders.AddRange(o1, o2, o3);
            await seed.SaveChangesAsync();
            (order1, order2, order3) = (o1.RecId, o2.RecId, o3.RecId);
        }

        var errors = new List<string>();
        async Task<Gr8B.Engine.ServiceResult<SalesInvoiceTable>> Create(long orderId)
        {
            await using var app = db.NewApp();
            var service = new Gr8B.Engine.SalesInvoiceService(app, new CapturingLogger<Gr8B.Engine.SalesInvoiceService>(errors), new NumberSequenceService(app));
            return await service.CreateInvoiceFromSalesOrderAsync(orderId, employee, "DEV1");
        }

        var first = await Create(order1);
        Assert.True(first.IsSuccess, string.Join(" | ", errors));
        Assert.Equal("SI-0001", first.Data.InvoiceId);

        // Dokument nie powstaje (błąd po nadaniu numeru, zapis w scope wycofany), numer 2 pozostaje zużyty.
        var failed = await Create(order2);
        Assert.False(failed.IsSuccess);
        await using (var read = db.NewApp())
            Assert.False(await read.SalesInvoiceTables.AnyAsync(i => i.SalesOrderId == order2));

        var third = await Create(order3);
        Assert.True(third.IsSuccess, string.Join(" | ", errors));
        Assert.Equal("SI-0003", third.Data.InvoiceId);
        await using (var read = db.NewApp())
        {
            Assert.Equal(4, (await read.NumberSequences.SingleAsync(n => n.DataAreaId == "DEV1" && n.Code == "SI")).NextNumber);
            Assert.Equal(1, (await read.NumberSequences.SingleAsync(n => n.DataAreaId == "DEV1" && n.Code == "SO")).NextNumber);
        }
    }

    private sealed class CapturingLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
    {
        private readonly List<string> _sink;
        public CapturingLogger(List<string> sink) => _sink = sink;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;
        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (exception != null) _sink.Add(exception.GetType().Name + ": " + exception.Message + " -> " + exception.InnerException?.Message);
        }
    }
}
