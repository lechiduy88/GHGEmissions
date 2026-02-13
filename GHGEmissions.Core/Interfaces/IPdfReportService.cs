namespace GHGEmissions.Core.Interfaces;

public interface IPdfReportService
{
    /// <summary>
    /// Generate PDF report for the specified period and scope
    /// </summary>
    Task<string> GenerateReportAsync(string period, string? scope, CancellationToken cancellationToken = default);
}
