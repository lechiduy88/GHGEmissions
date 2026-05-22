using System.Text.Json.Serialization;

namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for emissions grouped by scope
/// </summary>
public class ScopeEmissionDto
{
    public int ScopeId { get; set; }
    public string ScopeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    [JsonPropertyName("totalCO2e")]
    public decimal TotalCO2eq { get; set; }
    
    public decimal Percentage { get; set; }
    public int ActivityCount { get; set; }
}
