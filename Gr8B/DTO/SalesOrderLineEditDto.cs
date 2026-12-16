using System.ComponentModel.DataAnnotations;

namespace Gr8B.DTO
{
    public class SalesOrderLineEditDto
    {
        public long RecId { get; set; }

        /// <summary>Wersja pozycji widziana w formularzu (xmin).</summary>
        public uint Version { get; set; }

        [Required(ErrorMessage = "Podaj ilość.")]
        [Range(0.01, 999999, ErrorMessage = "Ilość musi być większa od zera.")]
        public decimal Qty { get; set; }

        [Required(ErrorMessage = "Podaj cenę.")]
        [Range(0, 999999, ErrorMessage = "Cena nie może być ujemna.")]
        public decimal SalesPrice { get; set; }

        /// <summary>Cena zero wymaga jawnego potwierdzenia po stronie serwera.</summary>
        public bool ConfirmZeroPrice { get; set; }

        [Range(0, 100, ErrorMessage = "Rabat musi być z przedziału 0–100.")]
        public decimal DiscountPercentage { get; set; }

        [Range(0, 100000, ErrorMessage = "Rabat musi być z przedziału 0–100.")]
        public decimal DiscountAmount { get; set; }

        public string? Description { get; set; }

        public string? ItemName { get; set; } // Wymagane przy dodawaniu
    }
}
