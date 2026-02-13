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
    /// Get activities by source
    /// </summary>
    public async Task<IEnumerable<Activity>> GetBySourceAsync(int sourceId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Source)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Where(a => a.SourceId == sourceId)
            .OrderByDescending(a => a.Period)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get activities by period
    /// </summary>
    public async Task<IEnumerable<Activity>> GetByPeriodAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Source)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Where(a => a.Period >= from && a.Period <= to)
            .OrderByDescending(a => a.Period)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get activities by user
    /// </summary>
    public async Task<IEnumerable<Activity>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Source)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Where(a => a.CreatedBy == userId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get activities with all related data
    /// </summary>
    public async Task<Activity?> GetWithDetailsAsync(int activityId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Source)
            .Include(a => a.Fuel)
            .Include(a => a.DataSource)
            .Include(a => a.Creator)
            .Include(a => a.Emissions)
            .Include(a => a.Attachments)
            .Include(a => a.Verifications)
            .FirstOrDefaultAsync(a => a.ActivityId == activityId, cancellationToken);
    }
}
