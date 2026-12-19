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
public class OperationRightMemberRowVM
{
    public string UserId { get; set; } = "";
    public string UserName { get; set; } = "";
    public int ActiveRights { get; set; }
}

public class OperationRightsIndexVM
{
    public Company Company { get; set; } = null!;
    public IReadOnlyList<OperationRightMemberRowVM> Members { get; set; } = Array.Empty<OperationRightMemberRowVM>();
}

public class OperationRightRowVM
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Active { get; set; }

    /// <summary>Token wiersza przydziału (xmin); null, gdy prawo nigdy nie było nadane.</summary>
    public uint? Version { get; set; }
}

public class OperationRightMemberVM
{
    public Company Company { get; set; } = null!;
    public string UserId { get; set; } = "";
    public string UserName { get; set; } = "";
    public IReadOnlyList<OperationRightRowVM> Rights { get; set; } = Array.Empty<OperationRightRowVM>();
    public IReadOnlyList<string> RoleTemplates { get; set; } = Array.Empty<string>();
}

public class OperationRightHistoryRowVM
{
    public DateTime ChangedDateTime { get; set; }
    public string Kind { get; set; } = "";
    public string Action { get; set; } = "";
    public string RightCode { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Actor { get; set; } = "";
    public string? Source { get; set; }
}

public class OperationRightHistoryVM
{
    public Company Company { get; set; } = null!;
    public IReadOnlyList<OperationRightHistoryRowVM> Rows { get; set; } = Array.Empty<OperationRightHistoryRowVM>();
}

public class OperationRightMatrixVM
{
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public IReadOnlySet<(string Role, string Right)> Cells { get; set; } = new HashSet<(string, string)>();
}
