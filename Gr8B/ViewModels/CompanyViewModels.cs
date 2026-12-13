using System.ComponentModel.DataAnnotations;
using Gr8B.Models;

namespace Gr8B.ViewModels;

public class CompanyCreateVM
{
    [Required(ErrorMessage = "Kod spółki jest wymagany.")]
    [Display(Name = "Kod spółki (DataAreaId)")]
    public string DataAreaId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nazwa spółki jest wymagana.")]
    [StringLength(200)]
    [Display(Name = "Nazwa")]
    public string CompanyName { get; set; } = string.Empty;
}

public class CompanySelectVM
{
    public IReadOnlyList<Company> Companies { get; set; } = Array.Empty<Company>();
    public string? CurrentCode { get; set; }
    public string? ReturnUrl { get; set; }
    public string? Error { get; set; }
}

public class CompanyListItemVM
{
    public Company Company { get; set; } = null!;
    public int ActiveMembers { get; set; }
}

public class CompanyMemberRowVM
{
    public string UserId { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string? Email { get; set; }
    public bool IsMember { get; set; }
    /// <summary>Token wersji wiersza członkostwa (xmin); null, gdy konto nigdy nie miało członkostwa w tej spółce.</summary>
    public uint? Version { get; set; }
}

public class CompanyMembersVM
{
    public Company Company { get; set; } = null!;
    public IReadOnlyList<CompanyMemberRowVM> Users { get; set; } = Array.Empty<CompanyMemberRowVM>();
}