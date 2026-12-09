using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class CompanyConfiguration
{
    public long RecId { get; set; }

    public int ViewRecordNum { get; set; }

    public string? TempDir { get; set; }

    public string? ReportFontName { get; set; }

    public int? ReportFontSize { get; set; }

    public string? AdminEmail { get; set; }

    public string? ReportListFontName { get; set; }

    public int? ReportListFontSize { get; set; }

    public string? SelectedRecordColor { get; set; }
}
