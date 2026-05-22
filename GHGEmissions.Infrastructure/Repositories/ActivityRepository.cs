using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Activity entity
/// </summary>
public class ActivityRepository : Repository<Activity>, IActivityRepository
{
    public ActivityRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get activities by category
    /// </summary>
    public async Task<IEnumerable<Activity>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.EmissionCategory)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Where(a => a.CategoryId == categoryId)
            .OrderByDescending(a => a.Year).ThenByDescending(a => a.Month)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get activities by period (year/month range)
    /// </summary>
    public async Task<IEnumerable<Activity>> GetByPeriodAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.EmissionCategory)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Where(a => (a.Year > from.Year || (a.Year == from.Year && a.Month >= from.Month)) &&
                       (a.Year < to.Year || (a.Year == to.Year && a.Month <= to.Month)))
            .OrderByDescending(a => a.Year).ThenByDescending(a => a.Month)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get activities by user
    /// </summary>
    public async Task<IEnumerable<Activity>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.EmissionCategory)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Where(a => a.CreatedBy == userId)
            .OrderByDescending(a => a.Year).ThenByDescending(a => a.Month)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get activities with all related data
    /// </summary>
    public async Task<Activity?> GetWithDetailsAsync(int activityId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.EmissionCategory)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Include(a => a.Location)
            .Include(a => a.CreatedByNavigation)
            .Include(a => a.UpdatedByNavigation)
            .FirstOrDefaultAsync(a => a.ActivityId == activityId, cancellationToken);
    }

    /// <summary>
    /// Get activities by year and optional location
    /// </summary>
    public async Task<IEnumerable<Activity>> GetActivitiesByYearAsync(int year, int? locationId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(a => a.EmissionCategory)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Include(a => a.Location)
            .Where(a => a.Year == year);

        if (locationId.HasValue)
        {
            query = query.Where(a => a.LocationId == locationId.Value);
        }

        return await query
            .OrderBy(a => a.Month)
            .ThenBy(a => a.EmissionCategory.CategoryId)
            .ToListAsync(cancellationToken);
    }
}
