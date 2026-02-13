using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class DataSource
{
    public int DataSourceId { get; set; }

    public string SourceName { get; set; } = null!;

    public string? Description { get; set; }

    public string ReliabilityLevel { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
