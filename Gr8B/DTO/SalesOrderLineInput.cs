using System.ComponentModel.DataAnnotations;

namespace Gr8B.DTO
{
    /// <summary>Dodanie pozycji do zamówienia roboczego. Rodzic, numer, jednostka, status i suma ustalane są po stronie serwera.</summary>
    public class SalesOrderLineInput
    {
        public long SalesOrderId { get; set; }

        [Required(ErrorMessage = "Wybierz towar.")]
        public long? ItemId { get; set; }

        [Required(ErrorMessage = "Podaj ilość.")]
        [Range(typeof(decimal), "0.0001", "999999", ErrorMessage = "Ilość musi być większa od zera.")]
        public decimal? Qty { get; set; }

        /// <summary>Brak ceny jest błędem; zero wymaga jawnego potwierdzenia.</summary>
        [Required(ErrorMessage = "Podaj cenę.")]
        [Range(typeof(decimal), "0", "999999999", ErrorMessage = "Cena nie może być ujemna.")]
        public decimal? SalesPrice { get; set; }

        public bool ConfirmZeroPrice { get; set; }

        [Range(typeof(decimal), "0", "100", ErrorMessage = "Rabat musi być z przedziału 0-100.")]
        public decimal DiscountPercentage { get; set; }

        /// <summary>Rabat kwotowy całej pozycji, stosowany po procentowym (D15, US-011).</summary>
        [Range(typeof(decimal), "0", "999999999", ErrorMessage = "Rabat kwotowy nie może być ujemny.")]
        public decimal DiscountAmount { get; set; }

        [StringLength(250)]
        public string? Description { get; set; }
    }
}
