using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Services
{
    /// <summary>
    /// Listy wyboru. Dane spółkowe są trzymane w pamięci podręcznej wyłącznie przez <see cref="ICompanyCache"/>
    /// (klucz z spółką, dostęp po weryfikacji członkostwa); jawnie wspólne są tylko słowniki z <see cref="Scopes"/>.
    /// Nowa lista jest spółkowa, dopóki ktoś nie uzasadni inaczej. Filtrowanie wierszy po DataAreaId dojdzie z TSK-011.
    /// </summary>
    public class DropdownProvider : IDropdownProvider
    {
        /// <summary>Jawna klasyfikacja list: tylko słowniki wspólne dla spółek są Shared.</summary>
        public static readonly IReadOnlyDictionary<string, CompanyCacheScope> Scopes = new Dictionary<string, CompanyCacheScope>
        {
            ["currencies"] = CompanyCacheScope.Shared,
            ["quotationStatuses"] = CompanyCacheScope.Shared,
            ["customers"] = CompanyCacheScope.Company,
            ["paymentTerms"] = CompanyCacheScope.Company,
            ["deliveryTerms"] = CompanyCacheScope.Company,
            ["projects"] = CompanyCacheScope.Company,
            ["salesOrders"] = CompanyCacheScope.Company,
        };

        private readonly AppDbContext _context;
        private readonly ICompanyCache _cache;
        private readonly ICompanyContext _company;

        public DropdownProvider(AppDbContext context, ICompanyCache cache, ICompanyContext company)
        {
            _context = context;
            _cache = cache;
            _company = company;
        }

        public async Task<SelectList> GetCurrencyListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("currencies", () =>
                _context.CurrencyTables.AsNoTracking().OrderBy(x => x.CurrencyName).ToListAsync()), "RecId", "CurrencyName", selected);

        /// <summary>Wycofany klient nie trafia do nowych wyborów; zostaje wyłącznie jako aktualnie wskazany w dokumencie.</summary>
        public async Task<SelectList> GetCustomerListAsync(long? selected = null)
        {
            var all = await GetCachedAsync("customers", async () =>
                await _context.CustTables.AsNoTracking().InCompany(await _company.CodeAsync()).OrderBy(x => x.CustAlias).ToListAsync());
            return new SelectList(all.Where(x => x.IsActive || x.RecId == selected).ToList(), "RecId", "CustAlias", selected);
        }

        public async Task<SelectList> GetPaymentTermsListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("paymentTerms", () =>
                _context.PaymentTermsTables.AsNoTracking().OrderBy(x => x.Name).ToListAsync()), "RecId", "Name", selected);

        public async Task<SelectList> GetDeliveryTermsListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("deliveryTerms", () =>
                _context.DeliveryTerms.AsNoTracking().OrderBy(x => x.Name).ToListAsync()), "RecId", "Name", selected);

        public async Task<SelectList> GetProjectListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("projects", async () =>
                await _context.ProjTables.AsNoTracking().InCompany(await _company.CodeAsync()).OrderBy(x => x.ProjName).ToListAsync()), "RecId", "ProjName", selected);

        public async Task<SelectList> GetSalesOrderListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("salesOrders", () =>
                _context.SalesOrders.AsNoTracking().OrderBy(x => x.SalesOrderId).ToListAsync()), "RecId", "SalesOrderId", selected);

        public async Task<SelectList> GetQuotationStatusListAsync(long? selected = null) =>
            new SelectList(await GetCachedAsync("quotationStatuses", () =>
                _context.SalesQuotationStatuses.AsNoTracking().OrderBy(x => x.StatusCode).ToListAsync()), "RecId", "StatusCode", selected);

        private Task<List<T>> GetCachedAsync<T>(string name, Func<Task<List<T>>> factory)
            => _cache.GetOrCreateAsync(name, Scopes[name], factory);
    }

}