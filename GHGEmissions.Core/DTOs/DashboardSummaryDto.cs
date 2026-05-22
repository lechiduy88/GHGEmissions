using System.Text.Json.Serialization;

namespace GHGEmissions.Core.DTOs;

public class DashboardSummaryDto
{
    [JsonPropertyName("totalCO2e")]
    public decimal TotalCO2eq { get; set; }
    
    [JsonPropertyName("scope1")]
    public decimal Scope1 { get; set; }
    
    [JsonPropertyName("scope2")]
    public decimal Scope2 { get; set; }
    
    [JsonPropertyName("scope3")]
    public decimal Scope3 { get; set; }
    
    [JsonPropertyName("scope1Percentage")]
    public decimal Scope1Percentage { get; set; }
    
    [JsonPropertyName("scope2Percentage")]
    public decimal Scope2Percentage { get; set; }
    
    [JsonPropertyName("scope3Percentage")]
    public decimal Scope3Percentage { get; set; }
    
    [JsonPropertyName("period")]
    public PeriodDto Period { get; set; } = new();
}

public class PeriodDto
{
    [JsonPropertyName("from")]
    public DateTime? From { get; set; }
    
    [JsonPropertyName("to")]
    public DateTime? To { get; set; }
}
