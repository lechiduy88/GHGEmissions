using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Report entity
/// </summary>
public class ReportRepository : Repository<Report>, IReportRepository
{
    public ReportRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get reports by period
    /// </summary>
    public async Task<IEnumerable<Report>> GetByPeriodAsync(string period, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(r => r.GeneratedByNavigation)
            .Where(r => r.Period == period)
            .OrderByDescending(r => r.ReportId)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get reports by scope
    /// </summary>
    public async Task<IEnumerable<Report>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(r => r.GeneratedByNavigation)
            .Where(r => r.Scope == scope)
            .OrderByDescending(r => r.ReportId)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get reports by user
    /// </summary>
    public async Task<IEnumerable<Report>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(r => r.GeneratedBy == userId)
            .OrderByDescending(r => r.ReportId)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get reports by format
    /// </summary>
    public async Task<IEnumerable<Report>> GetByFormatAsync(string format, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(r => r.GeneratedByNavigation)
            .Where(r => r.Format == format)
            .OrderByDescending(r => r.ReportId)
            .ToListAsync(cancellationToken);
    }
}
