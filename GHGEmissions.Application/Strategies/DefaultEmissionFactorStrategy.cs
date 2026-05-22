namespace GHGEmissions.Application.Strategies;

/// <summary>
/// Default fallback strategy using simple emission factor calculation
/// Used when no specific strategy matches the fuel/category combination
/// Formula: CO2eq = (quantity × emissionFactor) / 1000 (To Tonnes)
/// </summary>
public class DefaultEmissionFactorStrategy : IEmissionCalculationStrategy
{
    public bool CanHandle(int fuelId, int categoryId, string? categoryName = null)
    {
        // This is the fallback strategy, always returns true
        return true;
    }

    public (decimal co2eq, string calculationMethod) Calculate(EmissionCalculationContext context)
    {
        // Calculate CO2eq = (quantity × emissionFactor) / 1000 -> Tonnes
        decimal co2eq = (context.Quantity * context.EmissionFactor) / 1000m;
        return (co2eq, "emission_factor");
    }
}
