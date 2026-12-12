using Gr8B.Data;
using Gr8B.Models;
using Gr8B.Models.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Gr8B.Tests;

public class PostgreSqlModelTests
{
    // Metadata only: port 1 must never be contacted by these tests.
    internal const string MetadataConnection = "Host=127.0.0.1;Port=1;Database=gr8b_schema_generation;Timeout=1";
    internal static AppDbContext App(string connection = MetadataConnection) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection,
            p => p.MigrationsHistoryTable("__EFMigrationsHistory", "erp")).Options);
    internal static AuthDbContext Auth(string connection = MetadataConnection) => new(
        new DbContextOptionsBuilder<AuthDbContext>().UseNpgsql(connection,
            p => p.MigrationsHistoryTable("__EFMigrationsHistory", "auth")).Options);

    [Fact]
    public void Identity_owns_only_its_seven_tables_and_does_not_discover_business_graph()
    {
        using var db = Auth();
        var tables = db.Model.GetEntityTypes().Select(e => (e.GetSchema(), e.GetTableName())).Distinct().ToArray();
        Assert.Equal(7, tables.Length);
        Assert.All(tables, t => Assert.Equal("auth", t.Item1));
        Assert.Null(db.Model.FindEntityType(typeof(Employee)));
        Assert.Null(db.Model.FindEntityType(typeof(ApplicationUser))!.FindNavigation(nameof(ApplicationUser.Employee)));
    }

    [Fact]
    public void Business_model_has_one_owner_and_retires_legacy_duplicates()
    {
        using var db = App();
        Assert.All(db.Model.GetEntityTypes(), e => Assert.Equal("erp", e.GetSchema()));
        foreach (var type in new[] { typeof(AspNetUser), typeof(AspNetRole), typeof(NumberSequnce),
                     typeof(SalesOpportunity), typeof(CustInvoiceTableDel), typeof(ProdOrderView), typeof(VActiveTaxGroup) })
            Assert.Null(db.Model.FindEntityType(type));
        Assert.NotNull(db.Model.FindEntityType(typeof(CrmOpportunityTable)));
        Assert.NotNull(db.Model.FindEntityType(typeof(NumberSequence)));
        Assert.NotNull(db.Model.FindEntityType(typeof(SalesInvoiceTable)));
    }

    [Fact]
    public void PostgreSql_script_has_native_types_and_no_sql_server_functions()
    {
        using var db = App();
        var sql = db.Database.GenerateCreateScript();
        Assert.Contains("CREATE SCHEMA", sql);
        Assert.Contains("numeric(19,4)", sql.Replace(" ", ""));
        Assert.DoesNotContain("getdate", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sysutcdatetime", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("newid()", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("[", sql);
        Assert.DoesNotContain("AspNetUsers", sql);
    }

    [Fact]
    public void Exact_document_and_pack_quantities_use_decimal_with_explicit_precision()
    {
        using var db = App();
        foreach (var (type, name) in new[] {
            (typeof(PurchOrderLine), "QtyOrdered"), (typeof(PurchOrderLine), "QtyRecieved"),
            (typeof(InventTable), "PackQty"), (typeof(InventTable), "PalletQty") })
        {
            var property = db.Model.FindEntityType(type)!.FindProperty(name)!;
            Assert.Equal(typeof(decimal?), property.ClrType);
            Assert.Equal(18, property.GetPrecision());
            Assert.Equal(4, property.GetScale());
        }
    }

    [Fact]
    public void Event_instants_are_utc_timestamps_and_business_dates_stay_dates()
    {
        using var db = App();
        string Column(Type type, string name) => db.Model.FindEntityType(type)!.FindProperty(name)!.GetColumnType();
        foreach (var (type, name) in new[] {
            (typeof(AuditLog), "ChangeDate"), (typeof(InvoiceAttachment), "UploadedOn"),
            (typeof(ProjectAttachment), "UploadedDate"), (typeof(WorkCard), "LastUpdated"),
            (typeof(WorkCardStatusHistory), "ChangeDate") })
            Assert.Equal("timestamp with time zone", Column(type, name));
        Assert.Equal("CURRENT_TIMESTAMP", db.Model.FindEntityType(typeof(AuditLog))!.FindProperty("ChangeDate")!.GetDefaultValueSql());
        foreach (var (type, name) in new[] {
            (typeof(SalesQuotationTable), "QuotationDate"), (typeof(ProjTable), "StartDate"), (typeof(PurchOrder), "DeliveryDate") })
            Assert.Equal("date", Column(type, name));
    }

    [Fact]
    public void Every_datetime_property_maps_to_exactly_date_or_utc_timestamp()
    {
        using var db = App();
        foreach (var entity in db.Model.GetEntityTypes())
        foreach (var property in entity.GetProperties().Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(DateTime)))
        {
            var column = property.GetColumnType();
            Assert.True(column is "date" or "timestamp with time zone", $"{entity.ClrType.Name}.{property.Name}: {column}");
        }
    }
    [Fact]
    public void Dates_and_utc_timestamps_have_distinct_storage_contracts()
    {
        using var db = App();
        Assert.Equal("date", db.Model.FindEntityType(typeof(Employee))!.FindProperty(nameof(Employee.HireDate))!.GetColumnType());
        Assert.Equal("timestamp with time zone", db.Model.FindEntityType(typeof(Employee))!.FindProperty(nameof(Employee.CreatedDate))!.GetColumnType());
    }
}
