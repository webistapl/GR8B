using Gr8B.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Gr8B.Services
{
    public class DropdownProvider : IDropdownProvider
    {
        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;

        public DropdownProvider(AppDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<SelectList> GetCurrencyListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("currencies", () =>
                _context.CurrencyTables.OrderBy(x => x.CurrencyName).ToListAsync()), "RecId", "CurrencyName", selected);

        public async Task<SelectList> GetCustomerListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("customers", () =>
                _context.CustTables.OrderBy(x => x.CustAlias).ToListAsync()), "RecId", "CustAlias", selected);

        public async Task<SelectList> GetPaymentTermsListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("paymentTerms", () =>
                _context.PaymentTermsTables.OrderBy(x => x.Name).ToListAsync()), "RecId", "Name", selected);

        public async Task<SelectList> GetDeliveryTermsListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("deliveryTerms", () =>
                _context.DeliveryTerms.OrderBy(x => x.Name).ToListAsync()), "RecId", "Name", selected);

        public async Task<SelectList> GetProjectListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("projects", () =>
                _context.ProjTables.OrderBy(x => x.ProjName).ToListAsync()), "RecId", "ProjName", selected);

        public async Task<SelectList> GetSalesOrderListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("salesOrders", () =>
                _context.SalesOrders.OrderBy(x => x.SalesOrderId).ToListAsync()), "RecId", "SalesOrderId", selected);

        public async Task<SelectList> GetQuotationStatusListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("quotationStatuses", () =>
                _context.SalesQuotationStatuses.OrderBy(x => x.StatusCode).ToListAsync()), "RecId", "StatusCode", selected);

        private async Task<List<T>> GetCachedAsync<T>(string cacheKey, Func<Task<List<T>>> factory)
        {
            if (_cache.TryGetValue(cacheKey, out List<T> cached))
                return cached;

            var data = await factory();
            _cache.Set(cacheKey, data, TimeSpan.FromMinutes(60));
            return data;
        }
    }

}
