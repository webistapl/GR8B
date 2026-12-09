using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCenterCalendar
{
    public long RecId { get; set; }

    public long WorkCenterId { get; set; }

    public int DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool IsWorkingDay { get; set; }

    public virtual WorkCenter WorkCenter { get; set; } = null!;
}
