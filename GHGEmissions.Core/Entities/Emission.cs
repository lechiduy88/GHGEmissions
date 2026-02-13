namespace GHGEmissions.Core.Entities;

public class Emission
{
    public int EmissionId { get; set; }
    public int ActivityId { get; set; }
    public decimal CO2eq { get; set; }
    public string Scope { get; set; } = string.Empty;
    public string? CalculationMethod { get; set; }
    public int? VerifiedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Activity Activity { get; set; } = null!;
    public User? Verifier { get; set; }
}
