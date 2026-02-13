using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Fuel entity
/// </summary>
public class FuelRepository : Repository<Fuel>, IFuelRepository
{
    public FuelRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get active fuels
    /// </summary>
    public async Task<IEnumerable<Fuel>> GetActiveFuelsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(f => f.IsActive)
            .OrderBy(f => f.FuelName)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get fuel by name
    /// </summary>
    public async Task<Fuel?> GetByNameAsync(string fuelName, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(f => f.FuelName == fuelName, cancellationToken);
    }

    /// <summary>
    /// Get emission factor history for a fuel
    /// </summary>
    public async Task<IEnumerable<Fuel>> GetEmissionFactorHistoryAsync(string fuelName, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(f => f.FuelName == fuelName)
            .OrderByDescending(f => f.Version)
            .ToListAsync(cancellationToken);
    }
}
