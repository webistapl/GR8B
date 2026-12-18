using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Gr8B.Data;

internal static class PostgreSqlModelPolicy
{
    // Business calendar dates (no time of day, no time zone). DateTime properties are stored as `date`.
    // The set is explicit: a new DateTime property that is in neither set fails model creation, so each
    // field must be classified deliberately instead of being guessed from its name.
    internal static readonly HashSet<string> BusinessDates = new(StringComparer.Ordinal)
    {
        "CrmActivityTable.ActivityDate",
        "CrmActivityTable.ClosedDate",
        "InvoiceAttachment.SignatureDate",
        "ProdIssue.IssueDate",
        "ProdOrder.EndDate",
        "ProdOrder.StartDate",
        "ProdOrderLine.EndDate",
        "ProdOrderLine.StartDate",
        "ProjActivity.EndDate",
        "ProjActivity.StartDate",
        "ProjTable.EndDate",
        "ProjTable.StartDate",
        "PurchOrder.ConfirmedDeliveryDate",
        "PurchOrder.DeliveryDate",
        "PurchOrderLine.ConfirmDate",
        "PurchOrderLine.DeliveryDate",
        "SalesAgreementLine.EndDate",
        "SalesAgreementLine.StartDate",
        "SalesAgreementTable.AgreementDate",
        "SalesAgreementTable.ValidFromDate",
        "SalesAgreementTable.ValidToDate",
        "SalesOrder.ExpectedShipDate",
        "SalesOrderLine.ClosedDate",
        "SalesOrderLine.CompletionDate",
        "SalesOrderLine.OrderedDate",
        "SalesQuotationLine.RequestedDate",
        "SalesQuotationTable.QuotationDate",
        "SalesQuotationTable.ValidUntilDate",
        "WorkCard.ActualEnd",
        "WorkCard.ActualStart",
        "WorkCard.PlannedEnd",
        "WorkCard.PlannedStart",
        "WorkCardOperation.CompletionDate",
        "WorkCardQualityCheck.CheckDate",
    };

    // Event instants that are not covered by the technical naming convention below. They keep the time
    // of day and are stored as `timestamp with time zone` (UTC; Npgsql rejects Local/Unspecified values).
    internal static readonly HashSet<string> UtcEventInstants = new(StringComparer.Ordinal)
    {
        "AuditLog.ChangeDate",
        "InvoiceAttachment.UploadedOn",
        "ProjectAttachment.UploadedDate",
        "WorkCard.LastUpdated",
        "WorkCardStatusHistory.ChangeDate",
    };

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
                ConfigureTemporal(entity, property, type);
        }
    }

    private static void ConfigureTemporal(IMutableEntityType entity, IMutableProperty property, Type type)
    {
        // The classification below is authoritative: scaffolded configurations (e.g. timestamp with time zone on
        // a calendar date such as PurchOrder.DeliveryDate) are corrected, instants keep their time of day.
        var key = $"{entity.ClrType.Name}.{property.Name}";
        bool utc;
        if (type == typeof(DateTimeOffset)) utc = true;
        else if (UtcEventInstants.Contains(key) || IsUtcTimestamp(property.Name)) utc = true;
        else if (BusinessDates.Contains(key)) utc = false;
        else throw new InvalidOperationException(
            $"DateTime property {key} is not classified in PostgreSqlModelPolicy: add it to BusinessDates (calendar date) " +
            "or UtcEventInstants (instant stored as timestamp with time zone).");

        property.SetColumnType(utc ? "timestamp with time zone" : "date");
        if (property.GetDefaultValueSql() == "CURRENT_TIMESTAMP" && !utc)
            property.SetDefaultValueSql("CURRENT_DATE");
    }

    private static bool IsUtcTimestamp(string name) =>
        name.StartsWith("Created", StringComparison.Ordinal) || name.StartsWith("Modified", StringComparison.Ordinal)
        || name.StartsWith("Logged", StringComparison.Ordinal) || name.EndsWith("DateTime", StringComparison.Ordinal)
        || name is "LastReset" or "StartTime" or "EndTime" or "ClockIn" or "ClockOut";
}