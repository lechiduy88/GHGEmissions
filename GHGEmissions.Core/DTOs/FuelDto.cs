namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for Fuel entity
/// </summary>
public class FuelDto
{
    public int FuelId { get; set; }
    public string FuelName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal EmissionFactor { get; set; }
    public string? SourceReference { get; set; }
    public int Version { get; set; }
    public DateTime EffectiveDate { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
