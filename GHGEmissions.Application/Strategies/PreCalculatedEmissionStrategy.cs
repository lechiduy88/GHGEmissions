namespace GHGEmissions.Application.Strategies;

/// <summary>
/// Strategy for handling pre-calculated CO2eq values
/// Used when emissions are calculated externally (e.g., from ERP system)
/// </summary>
public class PreCalculatedEmissionStrategy : IEmissionCalculationStrategy
{
    public bool CanHandle(int fuelId, int categoryId, string? categoryName = null)
    {
        // This strategy is checked explicitly in the factory based on PreCalculatedCO2eq presence
        return false;
    }

    public (decimal co2eq, string calculationMethod) Calculate(EmissionCalculationContext context)
    {
        if (!context.PreCalculatedCO2eq.HasValue || context.PreCalculatedCO2eq.Value <= 0)
        {
            return (0, "pre_calculated_invalid");
        }

        return (context.PreCalculatedCO2eq.Value, "pre_calculated");
    }
}
