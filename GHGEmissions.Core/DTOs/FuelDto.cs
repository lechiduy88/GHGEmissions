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
}
