using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class EmissionSource
{
    public int SourceId { get; set; }

    public string SourceName { get; set; } = null!;

    public string Scope { get; set; } = null!;

    public int CategoryId { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();

    public virtual Category Category { get; set; } = null!;
}
