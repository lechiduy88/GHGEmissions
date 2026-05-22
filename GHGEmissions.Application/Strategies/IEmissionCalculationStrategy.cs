namespace GHGEmissions.Application.Strategies;

/// <summary>
/// Strategy interface for calculating emissions based on fuel type and category
/// Implements Strategy Pattern to replace massive if-else chains in controllers
/// </summary>
public interface IEmissionCalculationStrategy
{
    /// <summary>
    /// Determines if this strategy can handle the given fuel and category combination
    /// </summary>
    bool CanHandle(int fuelId, int categoryId, string? categoryName = null);

    /// <summary>
    /// Calculates CO2 equivalent emissions
    /// </summary>
    /// <param name="context">Calculation context containing all necessary data</param>
    /// <returns>Tuple of (CO2eq value, calculation method description)</returns>
    (decimal co2eq, string calculationMethod) Calculate(EmissionCalculationContext context);
}

/// <summary>
/// Context object containing all data needed for emission calculations
/// </summary>
public class EmissionCalculationContext
{
    public int FuelId { get; set; }
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public decimal Quantity { get; set; }
    public decimal EmissionFactor { get; set; }
    
    // Fire extinguisher specific
    public int? TotalBottles { get; set; }
    public int? UsedBottles { get; set; }
    
    // Wastewater specific
    public int? NvKhongKTX { get; set; }
    public int? NvOKTX { get; set; }
    public int? NgayLamViec { get; set; }
    public int? NgayOKTX { get; set; }
    
    // Pre-calculated value (if provided)
    public decimal? PreCalculatedCO2eq { get; set; }
}
