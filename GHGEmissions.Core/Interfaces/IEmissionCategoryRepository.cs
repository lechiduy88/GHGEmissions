using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for EmissionCategory entity
/// </summary>
public interface IEmissionCategoryRepository : IRepository<EmissionCategory>
{
    /// <summary>
    /// Get emission categories by scope
    /// </summary>
    Task<IEnumerable<EmissionCategory>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get all active emission categories
    /// </summary>
    Task<IEnumerable<EmissionCategory>> GetActiveAsync(CancellationToken cancellationToken = default);
}