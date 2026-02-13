namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Service for calculating CO2 equivalent emissions
/// </summary>
public interface ICalculationService
{
    /// <summary>
    /// Calculates CO2 equivalent emissions based on quantity and emission factor
    /// </summary>
    /// <param name="quantity">The quantity of fuel/energy consumed</param>
    /// <param name="emissionFactor">The emission factor (kgCO2eq per unit)</param>
    /// <returns>CO2eq value rounded to 2 decimal places</returns>
    decimal CalculateCO2eq(decimal quantity, decimal emissionFactor);
}
