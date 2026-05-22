using System.Text.Json.Serialization;

namespace GHGEmissions.Core.DTOs;

public class ActivityDto
{
    public int ActivityId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string ScopeName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int FuelId { get; set; }
    public string FuelName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public int DataSourceId { get; set; }
    public string DataSourceName { get; set; } = string.Empty;
    public int CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    
    [JsonPropertyName("CO2e")]
    public decimal? CO2eq { get; set; }
    
    public string? CalculationMethod { get; set; }
    public int? LocationId { get; set; }
    public string? LocationName { get; set; }
    
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
    public string? UpdatedByName { get; set; }
    
    // Attachments as array (deserialized from JSON)
    public List<AttachmentInfo>? Attachments { get; set; }
}

public class AttachmentInfo
{
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }
}
