using Microsoft.AspNetCore.Identity;

namespace Gr8B.Models.Identity;

public class ApplicationUser : IdentityUser
{
    // Przykładowe dodatkowe pola
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    //public string? Department { get; set; }
    //public DateTime? HiredAt { get; set; }

    // Powiązanie z encją Employee, jeśli używasz
    public long? EmployeeId { get; set; }
    public virtual Employee? Employee { get; set; }


        public bool IsActive => LockoutEnd == null || LockoutEnd <= DateTime.UtcNow;

        public string DisplayName => string.IsNullOrEmpty(FirstName) ? UserName : $"{FirstName} {LastName}";
  
}
