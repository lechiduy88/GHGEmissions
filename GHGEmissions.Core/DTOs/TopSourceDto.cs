using System.Text.Json.Serialization;

namespace GHGEmissions.Core.DTOs;

public class TopSourceDto
{
    [JsonPropertyName("sourceName")]
    public string SourceName { get; set; } = string.Empty;
    
    [JsonPropertyName("co2eq")]
    public decimal CO2eq { get; set; }
    
    [JsonPropertyName("percentage")]
    public decimal Percentage { get; set; }
    
    [JsonPropertyName("scope")]
    public string? Scope { get; set; }
    
    [JsonPropertyName("category")]
    public string? Category { get; set; }
}
