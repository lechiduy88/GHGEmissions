using System.Text.Json.Serialization;

namespace GHGEmissions.Core.DTOs;

public class ActivitySummaryDto
{
    public string Scope { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    
    [JsonPropertyName("totalCO2e")]
    public decimal TotalCO2eq { get; set; }
    
    public int ActivityCount { get; set; }
}

public class ActivitySummaryResponseDto
{
    [JsonPropertyName("totalCO2e")]
    public decimal TotalCO2eq { get; set; }
    public IEnumerable<ActivitySummaryDto> ByScope { get; set; } = new List<ActivitySummaryDto>();
    public IEnumerable<ActivitySummaryDto> ByCategory { get; set; } = new List<ActivitySummaryDto>();
}
