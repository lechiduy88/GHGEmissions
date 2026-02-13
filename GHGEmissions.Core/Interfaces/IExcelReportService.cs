namespace GHGEmissions.Core.Interfaces;

public interface IExcelReportService
{
    /// <summary>
    /// Generate Excel report for the specified period and scope
    /// </summary>
    Task<string> GenerateReportAsync(string period, string? scope, CancellationToken cancellationToken = default);
}
