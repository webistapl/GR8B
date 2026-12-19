namespace Gr8B.Security;

public sealed record OperationRightInfo(string Code, string Name);

/// <summary>
/// Katalog praw operacji (spec. 05, sekcja 15). Kody są stabilne. To prawa do operacji w spółce, nie role Identity;
/// rola Admin nie jest obejściem (docelowa kontrola: <see cref="IOperationRightService"/>, domyślnie odmowa).
/// </summary>
public static class OperationRights
{
    public const string SalesQuotationRelease = "SalesQuotation.Release";
    public const string SalesOrderMaintain = "SalesOrder.Maintain";
    public const string SalesOrderConfirm = "SalesOrder.Confirm";
    public const string ProjectMaintain = "Project.Maintain";
    public const string ProjectCloseWithException = "Project.CloseWithException";
    public const string SalesFulfillmentConfirm = "SalesFulfillment.Confirm";
    public const string SalesFulfillmentReverse = "SalesFulfillment.Reverse";
    public const string SalesProposalPrepare = "SalesProposal.Prepare";
    public const string SalesProposalApprove = "SalesProposal.Approve";
    public const string SalesProposalCancel = "SalesProposal.Cancel";
    public const string PurchaseOrderMaintain = "PurchaseOrder.Maintain";
    public const string PurchaseOrderConfirm = "PurchaseOrder.Confirm";
    public const string PurchaseReceiptRegister = "PurchaseReceipt.Register";
    public const string PurchaseReceiptReverse = "PurchaseReceipt.Reverse";
    public const string ProductionPlan = "Production.Plan";
    public const string ProductionRelease = "Production.Release";
    public const string ProductionReport = "Production.Report";
    public const string ProductionApprove = "Production.Approve";
    public const string ProductionReverse = "Production.Reverse";
    public const string ProductionSurplus = "Production.Surplus";
    public const string AccountingExportCreate = "AccountingExport.Create";
    public const string AccountingExportDownload = "AccountingExport.Download";
    public const string AccountingExportReconcile = "AccountingExport.Reconcile";
    public const string WorkOrderRelease = "WorkOrder.Release";
    public const string WorkExecutionSubmit = "WorkExecution.Submit";
    public const string WorkExecutionApprove = "WorkExecution.Approve";
    public const string WorkExecutionSubmitForOthers = "WorkExecution.SubmitForOthers";

    public static readonly IReadOnlyList<OperationRightInfo> All = new OperationRightInfo[]
    {
        new(SalesQuotationRelease, "Wydanie wersji oferty i odnotowanie przekazania"),
        new(SalesOrderMaintain, "Prowadzenie zamówień sprzedaży"),
        new(SalesOrderConfirm, "Potwierdzenie zamówienia sprzedaży"),
        new(ProjectMaintain, "Prowadzenie projektów"),
        new(ProjectCloseWithException, "Zamknięcie projektu z wyjątkiem (otwarte części)"),
        new(SalesFulfillmentConfirm, "Potwierdzenie realizacji (dostawy/wykonania)"),
        new(SalesFulfillmentReverse, "Cofnięcie potwierdzenia realizacji"),
        new(SalesProposalPrepare, "Przygotowanie propozycji rozliczenia"),
        new(SalesProposalApprove, "Zatwierdzenie rozliczenia"),
        new(SalesProposalCancel, "Anulowanie propozycji rozliczenia"),
        new(PurchaseOrderMaintain, "Prowadzenie zamówień zakupu projektu"),
        new(PurchaseOrderConfirm, "Potwierdzenie i zmiana warunków zamówienia zakupu"),
        new(PurchaseReceiptRegister, "Rejestracja przyjęcia zakupu do projektu"),
        new(PurchaseReceiptReverse, "Odwrócenie przyjęcia zakupu"),
        new(ProductionPlan, "Planowanie produkcji (wzorce, zlecenia, anulowanie)"),
        new(ProductionRelease, "Zwolnienie zlecenia produkcyjnego do wykonania"),
        new(ProductionReport, "Zgłaszanie wykonania operacji i wyniku produkcji"),
        new(ProductionApprove, "Zatwierdzanie wyniku, zakończenie i zamknięcie zlecenia produkcyjnego"),
        new(ProductionReverse, "Odwracanie zgłoszeń wykonania produkcji"),
        new(ProductionSurplus, "Akceptacja nadwyżki produkcji ponad zlecenie"),
        new(AccountingExportCreate, "Utworzenie eksportu księgowego"),
        new(AccountingExportDownload, "Pobranie pliku eksportu"),
        new(AccountingExportReconcile, "Uzgodnienie eksportu"),
        new(WorkOrderRelease, "Zwolnienie zlecenia pracy"),
        new(WorkExecutionSubmit, "Zgłoszenie wykonania pracy"),
        new(WorkExecutionApprove, "Zatwierdzenie wykonania pracy"),
        new(WorkExecutionSubmitForOthers, "Zgłaszanie i zmiana wykonania pracy za innego pracownika"),
    };

    public static bool IsKnown(string? code) => code != null && All.Any(r => r.Code == code);

    public static string NameOf(string code) => All.FirstOrDefault(r => r.Code == code)?.Name ?? code;
}
