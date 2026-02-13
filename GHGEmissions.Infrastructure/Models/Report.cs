using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Report
{
    public int ReportId { get; set; }

    public string Title { get; set; } = null!;

    public string Period { get; set; } = null!;

    public string? Scope { get; set; }

    public int GeneratedBy { get; set; }

    public string FilePath { get; set; } = null!;

    public string Format { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual User GeneratedByNavigation { get; set; } = null!;
}
