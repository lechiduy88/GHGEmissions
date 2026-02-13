using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for EmissionSource entity
/// </summary>
public class EmissionSourceRepository : Repository<EmissionSource>, IEmissionSourceRepository
{
    public EmissionSourceRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get emission sources by scope
    /// </summary>
    public async Task<IEnumerable<EmissionSource>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(e => e.Category)
            .Where(e => e.Scope == scope)
            .OrderBy(e => e.SourceName)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get emission sources by category
    /// </summary>
    public async Task<IEnumerable<EmissionSource>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(e => e.Category)
            .Where(e => e.CategoryId == categoryId)
            .OrderBy(e => e.SourceName)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get active emission sources
    /// </summary>
    public async Task<IEnumerable<EmissionSource>> GetActiveSourcesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(e => e.Category)
            .Where(e => e.IsActive)
            .OrderBy(e => e.SourceName)
            .ToListAsync(cancellationToken);
    }
}
