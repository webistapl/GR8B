using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.Services
{
    public interface IDropdownProvider
    {
        Task<SelectList> GetCurrencyListAsync(long? selected = null);
        Task<SelectList> GetCustomerListAsync(long? selected = null);
        Task<SelectList> GetPaymentTermsListAsync(long? selected = null);
        Task<SelectList> GetDeliveryTermsListAsync(long? selected = null);
        Task<SelectList> GetProjectListAsync(long? selected = null);
        Task<SelectList> GetSalesOrderListAsync(long? selected = null);
        Task<SelectList> GetQuotationStatusListAsync(long? selected = null);
    }

}
