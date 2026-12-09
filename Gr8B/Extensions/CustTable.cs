using Gr8B.Models;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;

namespace Gr8B.Extensions
{
    public partial class CustTable
    {
       
        [Key]
        [Display(Name = "ID Rekordu")]
        public long RecId { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Alias klienta")]
        public string CustAlias { get; set; } = null!;

        [Required]
        [StringLength(100)]
        [Display(Name = "Nazwa klienta")]
        public string CustName { get; set; } = null!;

        [StringLength(15)]
        [Display(Name = "NIP")]
        public string? Nip { get; set; }

        [StringLength(10)]
        [Display(Name = "Kod pocztowy")]
        public string? Zip { get; set; }

        [StringLength(150)]
        [Display(Name = "Ulica")]
        public string? Street { get; set; }

        [StringLength(100)]
        [Display(Name = "Miasto")]
        public string? City { get; set; }

        [Display(Name = "Kraj")]
        public long? Country { get; set; }

        [ForeignKey("CreatedByUser")]
        [Display(Name = "Utworzony przez")]
        public long? CreatedBy { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Data utworzenia")]
        public DateTime? CreatedDateTime { get; set; }

        [ForeignKey("ModifiedByUser")]
        [Display(Name = "Zmodyfikowany przez")]
        public long? ModifiedBy { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Data modyfikacji")]
        public DateTime? ModifiedDateTime { get; set; }

        [Display(Name = "Aktywny")]
        public bool IsActive { get; set; }

        [EmailAddress]
        [StringLength(100)]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [Phone]
        [StringLength(20)]
        [Display(Name = "Numer telefonu")]
        public string? PhoneNumber { get; set; }

        [Required]
        [Display(Name = "Typ klienta")]
        public long CustomerTypeId { get; set; }

        public virtual CustomerTypeTable CustomerType { get; set; } = null!;

   
}




}
