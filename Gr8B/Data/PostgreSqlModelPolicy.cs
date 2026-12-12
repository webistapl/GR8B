using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Data;

internal static class PostgreSqlModelPolicy
{
    public static void ConfigureBusinessModel(ModelBuilder model)
    {
        // Explicit retirement: conventions must not reintroduce a second Identity store or dead documents.
        foreach (var type in new[] {
            typeof(AspNetRole), typeof(AspNetRoleClaim), typeof(AspNetUser), typeof(AspNetUserClaim),
            typeof(AspNetUserLogin), typeof(AspNetUserToken), typeof(NumberSequnce), typeof(NumberSequnces),
            typeof(SalesOpportunity), typeof(SalesOpportunities), typeof(CustInvoiceTable), typeof(CustInvoiceLine),
            typeof(CustInvoiceTableDel), typeof(CustInvoiceLineDel), typeof(ProdOrderView), typeof(VActiveTaxGroup) })
            model.Ignore(type);

        foreach (var entity in model.Model.GetEntityTypes().ToList())
        foreach (var property in entity.GetProperties().ToList())
        {
            var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            if (type == typeof(decimal) && property.GetPrecision() is null && property.GetColumnType() is null)
                model.Entity(entity.ClrType).Property(property.Name).HasPrecision(18, 4);
            if (type == typeof(DateOnly))
                property.SetColumnType("date");
            else if (type == typeof(DateTime) || type == typeof(DateTimeOffset))
            {
                var utc = type == typeof(DateTimeOffset) || IsUtcTimestamp(property.Name);
                property.SetColumnType(utc ? "timestamp with time zone" : "date");
                if (property.GetDefaultValueSql() == "CURRENT_TIMESTAMP" && !utc)
                    property.SetDefaultValueSql("CURRENT_DATE");
            }
        }
    }

    private static bool IsUtcTimestamp(string name) =>
        name.StartsWith("Created", StringComparison.Ordinal) || name.StartsWith("Modified", StringComparison.Ordinal)
        || name.StartsWith("Logged", StringComparison.Ordinal) || name.EndsWith("DateTime", StringComparison.Ordinal)
        || name is "LastReset" or "StartTime" or "EndTime" or "ClockIn" or "ClockOut";
}
