using System.Collections.Generic;

namespace GHGEmissions.Core.Entities;

/// <summary>
/// DataSource entity - represents data sources
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class DataSource
{
    public int DataSourceId { get; set; }

    public string SourceName { get; set; } = null!;

    public string? Description { get; set; }

    public string ReliabilityLevel { get; set; } = null!;

    // Navigation properties
    public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
