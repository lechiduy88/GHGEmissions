using GHGEmissions.Application.Constants;
using GHGEmissions.Application.Services;

namespace GHGEmissions.Application.Strategies;

/// <summary>
/// Strategy for calculating fire extinguisher emissions (GHG-1-12)
/// Handles MT3, NCF24, and 45kg bottles with leakage + usage calculations
/// </summary>
public class FireExtinguisherCalculationStrategy : IEmissionCalculationStrategy
{
    private readonly IEmissionCalculationService _emissionCalculationService;

    public FireExtinguisherCalculationStrategy(IEmissionCalculationService emissionCalculationService)
    {
        _emissionCalculationService = emissionCalculationService;
    }

    public bool CanHandle(int fuelId, int categoryId, string? categoryName = null)
    {
        return fuelId == EmissionConstants.FuelIds.BinhCC_MT3 ||
               fuelId == EmissionConstants.FuelIds.BinhCC_NCF24 ||
               fuelId == EmissionConstants.FuelIds.BinhCC_45kg;
    }

    public (decimal co2eq, string calculationMethod) Calculate(EmissionCalculationContext context)
    {
        // Fallback: If TotalBottles not provided, use Quantity field
        int totalBottles = context.TotalBottles ?? (int)context.Quantity;
        int usedBottles = context.UsedBottles ?? 0;

        decimal bottleMass = context.FuelId switch
        {
            EmissionConstants.FuelIds.BinhCC_MT3 => EmissionConstants.EmissionFactors.FireExtinguisher.Mass_3kg,
            EmissionConstants.FuelIds.BinhCC_NCF24 => EmissionConstants.EmissionFactors.FireExtinguisher.Mass_24kg,
            EmissionConstants.FuelIds.BinhCC_45kg => EmissionConstants.EmissionFactors.FireExtinguisher.Mass_45kg,
            _ => 0
        };

        decimal leakageRate = context.FuelId switch
        {
            EmissionConstants.FuelIds.BinhCC_MT3 => EmissionConstants.EmissionFactors.FireExtinguisher.LeakageRate_3kg,
            EmissionConstants.FuelIds.BinhCC_NCF24 => EmissionConstants.EmissionFactors.FireExtinguisher.LeakageRate_24kg,
            EmissionConstants.FuelIds.BinhCC_45kg => EmissionConstants.EmissionFactors.FireExtinguisher.LeakageRate_45kg,
            _ => 0
        };

        return _emissionCalculationService.CalculateFireExtinguisherEmissions(
            totalBottles,
            usedBottles,
            bottleMass,
            leakageRate
        );
    }
}
