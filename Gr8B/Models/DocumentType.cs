using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class DocumentType
{
    [Key]
    public long RecId { get; set; }

    public string TypeCode { get; set; } = null!;

    public string TypeName { get; set; } = null!;

    public string Category { get; set; } = null!;

    public string Module { get; set; } = null!;

    public string? WorkflowType { get; set; }

    public string? FinancialImpact { get; set; }

    public bool? IsActive { get; set; }

    public string? IconName { get; set; }

    public string? ColorCode { get; set; }

    public virtual ICollection<ProjectDocumentRelation> ProjectDocumentRelations { get; set; } = new List<ProjectDocumentRelation>();
}
