using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjectDocumentRelation
{
    [Key]
    public Guid RelationId { get; set; }

    public long ProjectId { get; set; }

    public string DocumentType { get; set; } = null!;

    public long DocumentId { get; set; }

    public string RelationRole { get; set; } = null!;

    public decimal? FinancialWeight { get; set; }

    public bool? IsCriticalPath { get; set; }

    public DateOnly? PlannedDate { get; set; }

    public DateOnly? ActualDate { get; set; }

    public string? Status { get; set; }

    public string? CustomAttributes { get; set; }

    public long CreatedBy { get; set; }

    public DateTime? CreatedOn { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    public virtual DocumentType DocumentTypeNavigation { get; set; } = null!;

    public virtual ProjTable Project { get; set; } = null!;
}
