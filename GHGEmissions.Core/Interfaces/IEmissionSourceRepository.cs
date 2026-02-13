using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for EmissionSource entity
/// </summary>
public interface IEmissionSourceRepository : IRepository<EmissionSource>
{
    /// <summary>
    /// Get emission sources by scope
    /// </summary>
    Task<IEnumerable<EmissionSource>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get emission sources by category
    /// </summary>
    Task<IEnumerable<EmissionSource>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get active emission sources
    /// </summary>
    Task<IEnumerable<EmissionSource>> GetActiveSourcesAsync(CancellationToken cancellationToken = default);
}
