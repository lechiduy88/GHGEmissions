namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Service for generating charts as base64 images
/// </summary>
public interface IChartService
{
    /// <summary>
    /// Generate a pie chart showing emissions by scope
    /// </summary>
    /// <param name="scopeData">Dictionary with scope names as keys and CO2eq values</param>
    /// <returns>Base64 encoded PNG image</returns>
    string GenerateScopeChart(Dictionary<string, decimal> scopeData);

    /// <summary>
    /// Generate a bar chart showing emissions over time
    /// </summary>
    /// <param name="timeData">Dictionary with time periods as keys and CO2eq values</param>
    /// <returns>Base64 encoded PNG image</returns>
    string GenerateTimeSeriesChart(Dictionary<string, decimal> timeData);

    /// <summary>
    /// Generate a bar chart showing top emission sources
    /// </summary>
    /// <param name="sourceData">Dictionary with source names as keys and CO2eq values</param>
    /// <param name="topN">Number of top sources to display</param>
    /// <returns>Base64 encoded PNG image</returns>
    string GenerateTopSourcesChart(Dictionary<string, decimal> sourceData, int topN = 10);
}
