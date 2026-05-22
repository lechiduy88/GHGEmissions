using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for EmissionCategory entity
/// </summary>
public class EmissionCategoryRepository : Repository<EmissionCategory>, IEmissionCategoryRepository
{
    public EmissionCategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get emission categories by scope
    /// </summary>
    public async Task<IEnumerable<EmissionCategory>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(ec => ec.ScopeName == scope)
            .OrderBy(ec => ec.CategoryName)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get all active emission categories
    /// </summary>
    public async Task<IEnumerable<EmissionCategory>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .OrderBy(ec => ec.ScopeName)
            .ThenBy(ec => ec.CategoryName)
            .ToListAsync(cancellationToken);
    }
}