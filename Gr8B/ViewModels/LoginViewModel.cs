using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels;

public class LoginViewModel
{
    [Required]
    [Display(Name = "Login lub e-mail")]
    public string Username { get; set; }

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Hasło")]
    public string Password { get; set; }

    [Display(Name = "Zapamiętaj mnie")]
    public bool RememberMe { get; set; }
    // 👇 DODAJ TĘ WŁAŚCIWOŚĆ
    public string? ReturnUrl { get; set; }
}
