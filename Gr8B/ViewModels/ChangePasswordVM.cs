namespace Gr8B.ViewModels
{
    using System.ComponentModel.DataAnnotations;

    public class ChangePasswordVM
    {
        [Required]
        [DataType(DataType.Password)]
        public string OldPassword { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Nowe hasło musi się zgadzać.")]
        public string ConfirmPassword { get; set; }
    }

}
