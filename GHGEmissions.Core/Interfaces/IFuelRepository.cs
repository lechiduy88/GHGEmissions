using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for Fuel entity
/// </summary>
public interface IFuelRepository : IRepository<Fuel>
{
    /// <summary>
    /// Get active fuels
    /// </summary>
    Task<IEnumerable<Fuel>> GetActiveFuelsAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get fuel by name
    /// </summary>
    Task<Fuel?> GetByNameAsync(string fuelName, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get emission factor history for a fuel
    /// </summary>
    Task<IEnumerable<Fuel>> GetEmissionFactorHistoryAsync(string fuelName, CancellationToken cancellationToken = default);
}
