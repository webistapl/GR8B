using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels
{
    public class CreateUserViewModel
    {
        [Required]
        [Display(Name = "Login")]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
