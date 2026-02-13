namespace GHGEmissions.Core.DTOs;

public class ActivityDto
{
    public int ActivityId { get; set; }
    public int SourceId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int FuelId { get; set; }
    public string FuelName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string EquipmentName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public int DataSourceId { get; set; }
    public string DataSourceName { get; set; } = string.Empty;
    public DateTime Period { get; set; }
    public string InputMode { get; set; } = string.Empty;
    public bool IsYearlyTotal { get; set; }
    public decimal CO2eq { get; set; }
    public string? VerificationStatus { get; set; }
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
