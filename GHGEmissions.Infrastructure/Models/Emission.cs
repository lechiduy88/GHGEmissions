using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Emission
{
    public int EmissionId { get; set; }

    public int ActivityId { get; set; }

    public decimal Co2eq { get; set; }

    public string Scope { get; set; } = null!;

    public string? CalculationMethod { get; set; }

    public int? VerifiedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Activity Activity { get; set; } = null!;

    public virtual User? VerifiedByNavigation { get; set; }
}
