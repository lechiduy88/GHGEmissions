using System;
using System.Collections.Generic;

namespace GHGEmissions.Core.Entities;

/// <summary>
/// Fuel entity - represents fuels and emission factors
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class Fuel
{
    public int FuelId { get; set; }

    public string FuelName { get; set; } = null!;

    public string Unit { get; set; } = null!;

    public decimal EmissionFactor { get; set; }

    public string? SourceReference { get; set; }

    // Navigation properties
    public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
