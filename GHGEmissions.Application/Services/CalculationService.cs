using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Application.Services;

/// <summary>
/// Service for calculating CO2 equivalent emissions according to GHG Protocol standards
/// </summary>
public class CalculationService : ICalculationService
{
    /// <summary>
    /// Calculates CO2 equivalent emissions based on quantity and emission factor
    /// Formula: CO2eq = quantity × emissionFactor
    /// Result is rounded to 2 decimal places
    /// </summary>
    /// <param name="quantity">The quantity of fuel/energy consumed</param>
    /// <param name="emissionFactor">The emission factor (kgCO2eq per unit)</param>
    /// <returns>CO2eq value rounded to 2 decimal places</returns>
    public decimal CalculateCO2eq(decimal quantity, decimal emissionFactor)
    {
        // Calculate CO2eq = quantity × emissionFactor
        var co2eq = quantity * emissionFactor;
        
        // Round to 2 decimal places
        return Math.Round(co2eq, 2);
    }
}
