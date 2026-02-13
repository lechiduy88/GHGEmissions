using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Fuel
{
    public int FuelId { get; set; }

    public string FuelName { get; set; } = null!;

    public string Unit { get; set; } = null!;

    public decimal EmissionFactor { get; set; }

    public string? SourceReference { get; set; }

    public int Version { get; set; }

    public DateTime EffectiveDate { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
