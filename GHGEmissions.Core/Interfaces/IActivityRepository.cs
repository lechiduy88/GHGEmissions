using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for Activity entity
/// </summary>
public interface IActivityRepository : IRepository<Activity>
{
    /// <summary>
    /// Get activities by source
    /// </summary>
    Task<IEnumerable<Activity>> GetBySourceAsync(int sourceId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get activities by period
    /// </summary>
    Task<IEnumerable<Activity>> GetByPeriodAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get activities by user
    /// </summary>
    Task<IEnumerable<Activity>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get activities with all related data
    /// </summary>
    Task<Activity?> GetWithDetailsAsync(int activityId, CancellationToken cancellationToken = default);
}
