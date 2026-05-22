using GHGEmissions.Application.Services;

namespace GHGEmissions.Application.Strategies;

/// <summary>
/// Factory for selecting the appropriate emission calculation strategy
/// Replaces massive if-else chains in controllers with Strategy Pattern
/// </summary>
public class EmissionCalculationStrategyFactory
{
    private readonly List<IEmissionCalculationStrategy> _strategies;
    private readonly IEmissionCalculationStrategy _defaultStrategy;
    private readonly PreCalculatedEmissionStrategy _preCalculatedStrategy;

    public EmissionCalculationStrategyFactory(IEmissionCalculationService emissionCalculationService)
    {
        _preCalculatedStrategy = new PreCalculatedEmissionStrategy();
        _defaultStrategy = new DefaultEmissionFactorStrategy();

        // Register strategies in priority order
        // IMPORTANT: Order matters! More specific strategies should come first
        _strategies = new List<IEmissionCalculationStrategy>
        {
            // Priority 1: Fire Extinguisher (ALWAYS calculate, never use pre-calculated)
            new FireExtinguisherCalculationStrategy(emissionCalculationService),
            
            // Priority 2: Wastewater
            new WastewaterCalculationStrategy(emissionCalculationService),
            
            // Priority 3: Category-based calculations
            CategoryBasedCalculationStrategy.ForGasoline(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForLPG(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForC2H2(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForCO2(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForDieselTruck(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForDieselForklift(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForThepNVL(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForThepKhac(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForNhom(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForNhuaPVC(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForNhuaPE(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForPhanBon(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForSonNuoc(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForSonBot(emissionCalculationService),
            CategoryBasedCalculationStrategy.ForAxitH2SO4(emissionCalculationService),
        };
    }

    /// <summary>
    /// Gets the appropriate calculation strategy for the given context
    /// </summary>
    public IEmissionCalculationStrategy GetStrategy(EmissionCalculationContext context)
    {
        // Priority 1: Fire Extinguisher - ALWAYS calculate, never use pre-calculated
        var fireExtinguisherStrategy = _strategies.FirstOrDefault(s => 
            s is FireExtinguisherCalculationStrategy && s.CanHandle(context.FuelId, context.CategoryId, context.CategoryName));
        
        if (fireExtinguisherStrategy != null)
        {
            return fireExtinguisherStrategy;
        }

        // Priority 2: Pre-calculated CO2eq (for other fuel types)
        if (context.PreCalculatedCO2eq.HasValue && context.PreCalculatedCO2eq.Value > 0)
        {
            return _preCalculatedStrategy;
        }

        // Priority 3: Find matching strategy
        var strategy = _strategies.FirstOrDefault(s => 
            s.CanHandle(context.FuelId, context.CategoryId, context.CategoryName));

        // Priority 4: Fallback to default emission factor calculation
        return strategy ?? _defaultStrategy;
    }

    /// <summary>
    /// Calculates emissions using the appropriate strategy
    /// </summary>
    public (decimal co2eq, string calculationMethod) Calculate(EmissionCalculationContext context)
    {
        var strategy = GetStrategy(context);
        return strategy.Calculate(context);
    }
}
