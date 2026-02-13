namespace GHGEmissions.Core.Entities;

public class Fuel
{
    public int FuelId { get; set; }
    public string FuelName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal EmissionFactor { get; set; }
    public string? SourceReference { get; set; }
    public int Version { get; set; } = 1;
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
