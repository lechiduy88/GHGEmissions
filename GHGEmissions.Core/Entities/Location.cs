using System.Collections.Generic;

namespace GHGEmissions.Core.Entities;

/// <summary>
/// Location entity - represents locations
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class Location
{
    public int LocationId { get; set; }

    public string LocationCode { get; set; } = null!;

    public string LocationName { get; set; } = null!;

    public string? Description { get; set; }

    public string? Address { get; set; }

    public int DisplayOrder { get; set; }

    // Navigation properties
    public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
