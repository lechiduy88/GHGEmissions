using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for Report entity
/// </summary>
public interface IReportRepository : IRepository<Report>
{
    /// <summary>
    /// Get reports by period
    /// </summary>
    Task<IEnumerable<Report>> GetByPeriodAsync(string period, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get reports by scope
    /// </summary>
    Task<IEnumerable<Report>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get reports by user
    /// </summary>
    Task<IEnumerable<Report>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get reports by format
    /// </summary>
    Task<IEnumerable<Report>> GetByFormatAsync(string format, CancellationToken cancellationToken = default);
}
