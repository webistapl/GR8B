namespace Gr8B.ViewModels
{
    public class UserWithRolesVM
    {
        public string Id { get; set; } = null!;
        public string Email { get; set; } = null!;
        public List<string> Roles { get; set; } = new();

        public DateTimeOffset? LockoutEnd { get; set; }

        public bool IsActive => LockoutEnd == null || LockoutEnd <= DateTimeOffset.UtcNow;
    }


}
