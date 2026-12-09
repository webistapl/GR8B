using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels
{
    public class CreateUserVM
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        [DataType(DataType.Password)]
        [MinLength(6)]
        public string Password { get; set; } = null!;

        public string? FirstName { get; set; }
        public string? LastName { get; set; }
    }

}
