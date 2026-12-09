namespace Gr8B.ViewModels
{
    public class AjaxCreateUserVM
    {
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string? FirstName { get; set; }
        public string Role { get; set; } = "User";
    }

}
