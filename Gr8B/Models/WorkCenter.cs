using System;
using System.Collections.Generic;

namespace Gr8B.Models;

/// <summary>
/// Główne centra robocze
/// </summary>
public partial class WorkCenter
{
    public long RecId { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public int? WorkCenterGroupId { get; set; }

    public long? CalendarId { get; set; }

    public decimal? CapacityPerHour { get; set; }

    public bool IsActive { get; set; }

    public long? CostCategoryId { get; set; }

    public long? ResponsibleWorker { get; set; }

    public long? LocationId { get; set; }

    public virtual ICollection<WorkCard> WorkCards { get; set; } = new List<WorkCard>();

    public virtual ICollection<WorkCenterCalendar> WorkCenterCalendars { get; set; } = new List<WorkCenterCalendar>();

    public virtual ICollection<WorkCenterCapability> WorkCenterCapabilities { get; set; } = new List<WorkCenterCapability>();

    public virtual ICollection<WorkCenterResource> WorkCenterResources { get; set; } = new List<WorkCenterResource>();
}
