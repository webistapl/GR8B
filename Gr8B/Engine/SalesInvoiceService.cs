using Gr8B.Engine;
using Gr8B.Models;
using System.Transactions;
using Microsoft.EntityFrameworkCore;


namespace Gr8B.Engine
{
    public interface ISalesInvoiceService
    {
        Task<ServiceResult<SalesInvoiceTable>> CreateInvoiceFromSalesOrderAsync(long salesOrderId, long userId, string dataAreaId);


    }



    
    public class SalesInvoiceService : ISalesInvoiceService
    {
        /// <summary>
        /// Kod numeratora faktur w spółce (FUN-10). Faktury mają własny licznik i format, odrębny od zamówień ("SO"),
        /// aby numer faktury nie zużywał numeracji zamówień i odwrotnie.
        /// </summary>
        public const string NumberSequenceCode = "SI";

        private readonly AppDbContext _context;
        private readonly ILogger<SalesInvoiceService> _logger;
        private readonly INumberSequenceService _numberSequenceService;
        
        public SalesInvoiceService(
            AppDbContext context,
            ILogger<SalesInvoiceService> logger,
            INumberSequenceService numberSequenceService)
        {
            _context = context;
            _logger = logger;
            _numberSequenceService = numberSequenceService;
        }
        
        /// <summary>
        /// Kwoty pozycji faktury z pozycji zamówienia: wspólna kalkulacja (US-011, D15) na profilu zamówienia — rabat procentowy,
        /// potem kwotowy; VAT od zaokrąglonego netto. Stawka zamówienia jest ułamkiem (0,23), silnik przyjmuje procent (23).
        /// </summary>
        public static Gr8B.Engine.Pricing.LineResult LineAmounts(SalesOrderLine orderLine)
            => Gr8B.Engine.Pricing.DocumentLineAmounts.Calculate(Gr8B.Engine.Pricing.DocumentLineAmounts.Order(),
                orderLine.Qty, orderLine.SalesPrice, orderLine.DiscountPercentage, orderLine.DiscountAmount,
                Gr8B.Engine.Pricing.TaxRate.Rate("ZAMOWIENIE", (orderLine.TaxRate ?? 0m) * 100m));

        public async Task<ServiceResult<SalesInvoiceTable>> CreateInvoiceFromSalesOrderAsync(long salesOrderId, long userId, string dataAreaId)
        {
            using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);

            try
            {
                // 1. Walidacja i pobranie zamówienia
                var salesOrder = await _context.SalesOrders
                    .Include(so => so.Cust)
                    .Include(so => so.SalesOrderLines)
                        .ThenInclude(line => line.Item)
                    .Include(so => so.SalesOrderLines)
                        .ThenInclude(line => line.Unit)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(so => so.RecId == salesOrderId && so.DataAreaId == dataAreaId);

                if (salesOrder == null)
                    return ServiceResult<SalesInvoiceTable>.FailureResult("Sales order not found");

                if (salesOrder.Cust == null)
                    return ServiceResult<SalesInvoiceTable>.FailureResult("Customer data is missing");

                if (salesOrder.ProjId == null)
                    return ServiceResult<SalesInvoiceTable>.FailureResult(InvoiceSourceIntegrity.OrderWithoutProjectMessage);

                // 2. Sprawdzenie czy faktura już istnieje
                var existingInvoice = await _context.SalesInvoiceTables
                    .FirstOrDefaultAsync(i => i.DataAreaId == dataAreaId && i.SalesOrderId == salesOrderId);

                if (existingInvoice != null)
                    return ServiceResult<SalesInvoiceTable>.FailureResult("Invoice already exists for this sales order");

                // 3. Tworzenie nagłówka faktury
                var invoice = new SalesInvoiceTable
                {
                    DataAreaId = dataAreaId,
                    InvoiceId = await _numberSequenceService.GetNextNumberAsync(NumberSequenceCode, dataAreaId, userId),
                    InvoiceDate = DateOnly.FromDateTime(DateTime.Today),
                    DueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
                    DocumentDate = DateOnly.FromDateTime(DateTime.Today),
                    CurrencyCode = (long)salesOrder.CurrencyCode,
                    ExchangeRate = 1,
                    SalesOrderId = salesOrder.RecId,
                    CustId = (long)salesOrder.CustId,
                    ProjectId = salesOrder.ProjId, // projekt faktury = projekt zamówienia (InvoiceSourceIntegrity)
                    NetAmount = 0,
                    TaxAmount = 0,
                    GrossAmount = 0,
                    InvoiceStatus = (long)InvoiceStatus.Draft,
                    PaymentStatus = (long)PaymentStatus.Unpaid,
                    CreatedBy = userId,
                    CreatedDateTime = DateTime.UtcNow,
                    IsPosted = false,
                    TaxCompliance = (long)TaxComplianceStatus.NotProcessed
                };

                // 4. Tworzenie linii faktury
                foreach (var orderLine in salesOrder.SalesOrderLines.Where(l => l.SalesLineStatus != (long)LineStatus.Cancelled))
                {
                    var amounts = LineAmounts(orderLine);
                    var lineNetAmount = amounts.Net;
                    var lineTaxAmount = amounts.Tax;
                    var lineGrossAmount = amounts.Gross;

                    var invoiceLine = new SalesInvoiceLine
                    {
                        DataAreaId = dataAreaId,
                        LineNumber = orderLine.LineNumber,
                        //LineTypeId = orderLine.Typ,
                        ItemId = orderLine.ItemId,
                        Description = orderLine.Description,
                        Quantity = orderLine.Qty,
                        UnitId = (long)orderLine.UnitId,
                        UnitPrice = orderLine.SalesPrice,
                        CurrencyId = (long)salesOrder.CurrencyCode,
                        ExchangeRate = 1,//orderLine.ExchangeRate,
                        DiscountPercent = orderLine.DiscountPercentage,
                        DiscountAmount = orderLine.DiscountAmount,
                        NetAmount = lineNetAmount,
                        TaxAmount = lineTaxAmount,
                        GrossAmount = lineGrossAmount,
                        TaxGroupId = 1,//orderLine.TaxGroupId,
                        LineStatusId = (long)LineStatus.Open,
                        SalesOrderId = salesOrder.RecId,
                        SalesOrderLineId = orderLine.RecId,
                        ProjectId = salesOrder.ProjId,
                        CreatedBy = userId,
                        CreatedDateTime = DateTime.UtcNow
                    };

                    invoice.SalesInvoiceLines.Add(invoiceLine);

                    // Aktualizacja sum faktury
                    invoice.NetAmount += lineNetAmount;
                    invoice.TaxAmount += lineTaxAmount;
                    invoice.GrossAmount += lineGrossAmount;
                }

                // 5. Zapisywanie faktury
                _context.SalesInvoiceTables.Add(invoice);
                await _context.SaveChangesAsync();

                transaction.Complete();

                return ServiceResult<SalesInvoiceTable>.SuccessResult(invoice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd tworzenia Faktury sprzedaży z Zamówienia sprzedaży: {SalesOrderId}", salesOrderId);
                return ServiceResult<SalesInvoiceTable>.FailureResult("Error creating invoice");
            }
        }
    }

    public class ServiceResult<T>
    {
        public bool IsSuccess { get; private set; }
        public T Data { get; private set; }
        public string ErrorMessage { get; private set; }

        private ServiceResult(bool isSuccess, T data, string errorMessage)
        {
            IsSuccess = isSuccess;
            Data = data;
            ErrorMessage = errorMessage;
        }

        public static ServiceResult<T> SuccessResult(T data)
            => new ServiceResult<T>(true, data, null);

        public static ServiceResult<T> FailureResult(string errorMessage)
            => new ServiceResult<T>(false, default, errorMessage);
    }

    public enum InvoiceStatus { Draft = 1, Confirmed, Posted, Cancelled }
    public enum PaymentStatus { Unpaid = 1, PartiallyPaid, Paid, Overdue }
    public enum TaxComplianceStatus { NotProcessed = 1, Processed, Failed }
    public enum LineStatus { Open = 1, Invoiced, Cancelled }
}