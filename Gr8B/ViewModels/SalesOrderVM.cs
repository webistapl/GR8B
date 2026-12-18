using Gr8B.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.ViewModels
{
    public class SalesOrderVM
    {
        /// <summary>
        /// Autonumer
        /// </summary>
        public long RecId { get; set; }

        /// <summary>
        /// Numer zamówienia nadany przez serwer w numeracji spółki; tylko do wyświetlenia.
        /// </summary>
        public string? SalesOrderId { get; set; }

        /// <summary>Token operacji utworzenia (US-007) przekazywany ukrytym polem formularza nowego zamówienia.</summary>
        public Guid CreateToken { get; set; }

        /// <summary>
        /// Opis do zamówienia
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Id odbiorcy z optimy
        /// </summary>
        public long? CustId { get; set; }

        /// <summary>
        /// Data utworzenia
        /// </summary>
        public DateTime? CreatedDate { get; set; }

        public long? CreatedUser { get; set; }

        public long SalesOrderStatus { get; set; }

        public string? ExtSalesOrderId { get; set; }

        public long? ProjId { get; set; }

        public DateTime? ExpectedShipDate { get; set; }

        public long? PaymentTermsId { get; set; }

        public long? ShippingMethodId { get; set; }

        public decimal? TotalAmount { get; set; }

        public DateTime? ModifiedDateTime { get; set; }

        public long? ModifiedBy { get; set; }

        public long? CurrencyCode { get; set; }

        /// <summary>Token współbieżności zamówienia (xmin); wymagany przy edycji.</summary>
        public uint Version { get; set; }

        public long SalesRepId { get; set; }

        public long OrderTypeId { get; set; }

        public virtual Employee? CreatedUserNavigation { get; set; }

        public virtual CurrencyTable? CurrencyCodeNavigation { get; set; }

        public virtual CustTable? Cust { get; set; }

        public virtual Employee? ModifiedByNavigation { get; set; }

        public virtual OrderTypeTable? OrderType { get; set; }

        public virtual ProjTable? Proj { get; set; }

        public virtual Employee? SalesRep { get; set; }
      

        // Słowniki jako dropdowny
        public List<SelectListItem>? CustomerOptions { get; set; }
        public List<SelectListItem>? SalesRepOptions { get; set; }
        public List<SelectListItem>? CurrencyOptions { get; set; }
        public List<SelectListItem>? ProjectOptions { get; set; }
        public List<SelectListItem>? OrderTypeOptions { get; set; }
        public List<SelectListItem>? PaymentTermsOptions { get; set; }
        public List<SelectListItem>? ShippingMethodOptions { get; set; }
        public virtual SalesOrderStatus? SalesOrderStatusNavigation { get; set; }
        public List<SelectListItem>? SalesOrderStatuses { get; set; }

        public List<SalesOrderLineVM> SalesOrderLines { get; set; } = new();

    }

}

