using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Emission entity
/// </summary>
public class EmissionRepository : Repository<Emission>, IEmissionRepository
{
    public EmissionRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get emissions by scope
    /// </summary>
    public async Task<IEnumerable<Emission>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(e => e.Activity)
            .Where(e => e.Scope == scope)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get emissions by activity
    /// </summary>
    public async Task<IEnumerable<Emission>> GetByActivityAsync(int activityId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(e => e.Activity)
            .Where(e => e.ActivityId == activityId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get total CO2eq by scope
    /// </summary>
    public async Task<decimal> GetTotalCO2eqByScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(e => e.Scope == scope)
            .SumAsync(e => e.CO2eq, cancellationToken);
    }

    /// <summary>
    /// Get verified emissions
    /// </summary>
    public async Task<IEnumerable<Emission>> GetVerifiedEmissionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(e => e.Activity)
            .Include(e => e.Verifier)
            .Where(e => e.VerifiedBy != null)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
