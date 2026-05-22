using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for Activity entity
/// </summary>
public interface IActivityRepository : IRepository<Activity>
{
    /// <summary>
    /// Get activities by category
    /// </summary>
    Task<IEnumerable<Activity>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);
    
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
    
    /// <summary>
    /// Get activities by year and optional location
    /// </summary>
    Task<IEnumerable<Activity>> GetActivitiesByYearAsync(int year, int? locationId = null, CancellationToken cancellationToken = default);
}
