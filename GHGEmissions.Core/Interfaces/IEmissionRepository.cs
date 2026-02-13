using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for Emission entity
/// </summary>
public interface IEmissionRepository : IRepository<Emission>
{
    /// <summary>
    /// Get emissions by scope
    /// </summary>
    Task<IEnumerable<Emission>> GetByScopeAsync(string scope, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get emissions by activity
    /// </summary>
    Task<IEnumerable<Emission>> GetByActivityAsync(int activityId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get total CO2eq by scope
    /// </summary>
    Task<decimal> GetTotalCO2eqByScopeAsync(string scope, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get verified emissions
    /// </summary>
    Task<IEnumerable<Emission>> GetVerifiedEmissionsAsync(CancellationToken cancellationToken = default);
}
