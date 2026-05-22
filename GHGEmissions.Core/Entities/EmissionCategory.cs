using System.Collections.Generic;

namespace GHGEmissions.Core.Entities;

/// <summary>
/// EmissionCategory entity - represents emission categories by scope
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class EmissionCategory
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = null!;

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public string ScopeName { get; set; } = null!;

    // Navigation properties
    public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
