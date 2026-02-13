using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Verification
{
    public int VerificationId { get; set; }

    public int ActivityId { get; set; }

    public int VerifiedBy { get; set; }

    public DateTime VerificationDate { get; set; }

    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Activity Activity { get; set; } = null!;

    public virtual User VerifiedByNavigation { get; set; } = null!;
}
