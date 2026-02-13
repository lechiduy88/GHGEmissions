namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for time series emissions data
/// </summary>
public class TimeSeriesDataDto
{
    /// <summary>
    /// Period identifier (e.g., "2024-01" for month, "2024-Q1" for quarter, "2024" for year)
    /// </summary>
    public string Period { get; set; } = string.Empty;

    /// <summary>
    /// Scope 1 emissions for this period
    /// </summary>
    public decimal Scope1 { get; set; }

    /// <summary>
    /// Scope 2 emissions for this period
    /// </summary>
    public decimal Scope2 { get; set; }

    /// <summary>
    /// Scope 3 emissions for this period
    /// </summary>
    public decimal Scope3 { get; set; }

    /// <summary>
    /// Total emissions for this period (sum of all scopes)
    /// </summary>
    public decimal Total { get; set; }
}
