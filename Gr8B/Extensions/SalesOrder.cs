using Gr8B.Models;

namespace Gr8B.Extensions
{
    public partial class SalesOrder : BaseEntity
    {
        /// <summary>
        /// Autonumer
        /// </summary>
        public long RecId { get; set; }

        /// <summary>
        /// Identyfikator
        /// </summary>
        public string SalesOrderId { get; set; } = null!;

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

        public int SalesOrderStatus { get; set; }

        public string? ExtSalesOrderId { get; set; }

        public long? ProjId { get; set; }

        public DateTime? ExpectedShipDate { get; set; }

        public long? PaymentTermsId { get; set; }

        public long? ShippingMethodId { get; set; }

        public decimal? TotalAmount { get; set; }

        public DateTime? ModifiedDateTime { get; set; }

        public long? ModifiedBy { get; set; }

        public long? CurrencyCode { get; set; }

        public long SalesRepId { get; set; }

        public long OrderTypeId { get; set; }

        public virtual Employee? CreatedUserNavigation { get; set; }

        public virtual CurrencyTable? CurrencyCodeNavigation { get; set; }

        public virtual CustTable? Cust { get; set; }

        public virtual Employee? ModifiedByNavigation { get; set; }

        public virtual OrderTypeTable OrderType { get; set; } = null!;

        public virtual ProjTable? Proj { get; set; }

        public virtual Employee SalesRep { get; set; } = null!;
    }
}
